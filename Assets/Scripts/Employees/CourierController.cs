using System.Collections.Generic;
using UnityEngine;
using CourierEmpire.Audio;
using CourierEmpire.CarWash;
using CourierEmpire.Delivery;
using CourierEmpire.Economy;
using CourierEmpire.RepairShop;
using CourierEmpire.Simulation;
using CourierEmpire.UI;
using CourierEmpire.Vehicles;
using CourierEmpire.World;

namespace CourierEmpire.Employees
{
    public class CourierController : MonoBehaviour
    {
        [Header("Hareket ve Yol Takip Ayarlari")]
        [SerializeField] private float moveSpeed = 5.0f;
        [SerializeField] private float waypointThreshold = 0.22f;
        [SerializeField] private float pickupWaitTime = 0.45f;
        [SerializeField] private float addressWaitDuration = 1.5f;

        private DeliveryOrder _currentOrder;
        private readonly List<Vector3> _activeRoadPath = new List<Vector3>(64);
        private int _currentPathIndex;
        private int _addressStopPathIndex = -1;
        private bool _hasWaitedAtAddress;
        private float _waitTimer;
        private float _currentWaitTotal;
        private bool _isWaitingAtStop;
        private bool _isWaitingAtAddress;
        private CourierWaitRing _waitRing;
        private bool _hasAssignedDriver;
        private bool _isInCarWash;
        private bool _isOutOfService;
        private bool _isOutOfFuel;
        private Vector3 _depotParkPosition;
        private float _personalRewardBonus = 1.0f;
        private float _personalSpeedBonus = 1.0f;
        private float _dirtSpeedMultiplier = 1.0f;
        private float _dirtRewardMultiplier = 1.0f;
        private float _wearSpeedMultiplier = 1.0f;
        private string _boundVehicleUnitId = "";
        private int _boundDriverId = -1;
        private float _orderElapsedSeconds;

        private float _accumulatedDistanceMeters;
        private float _accumulatedActiveSeconds;

        // Sahne Izgara (Grid) ve A* Yeniden Kullanilabilir Bellek Havuzu
        private const float CELL_SIZE = 1.0f;
        private const float OBSTACLE_PADDING = 0.20f;
        private const float RIGHT_LANE_OFFSET = 0.55f;
        private static readonly HashSet<Vector2Int> _blockedCells = new HashSet<Vector2Int>();
        private static readonly List<Vector3> _openRoadCenters = new List<Vector3>();
        private static Bounds _cityBounds;
        private static bool _gridBuilt;
        private static bool _hasSimplePolyCity;

        private Renderer[] _cachedRenderers;
        private Collider[] _cachedColliders;
        private bool _isVisualVisible = true;
        private bool _allowedVisualOnRoad = true;
        private float _stuckTimer;
        private Vector3 _lastProgressPos;
        private float _trafficDelaySeconds;
        private bool _showedTrafficPopup;
        private bool _showedDirtyPopup;
        private const float TRAFFIC_PENALTY_THRESHOLD_SECONDS = 2.8f;

        private static readonly Vector2Int[] CardinalDirs =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1)
        };

        private static readonly List<AStarNode> _openHeap = new List<AStarNode>(512);
        private static readonly Dictionary<Vector2Int, Vector2Int> _cameFrom = new Dictionary<Vector2Int, Vector2Int>(1024);
        private static readonly Dictionary<Vector2Int, int> _gScore = new Dictionary<Vector2Int, int>(1024);
        private static readonly List<Vector3> _reconstructBuffer = new List<Vector3>(128);

        private struct AStarNode
        {
            public Vector2Int Cell;
            public int FCost;
            public int GCost;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticNavState()
        {
            _blockedCells.Clear();
            _openRoadCenters.Clear();
            _openHeap.Clear();
            _cameFrom.Clear();
            _gScore.Clear();
            _reconstructBuffer.Clear();
            _gridBuilt = false;
        }

        public bool HasAssignedDriver => _hasAssignedDriver;
        public bool IsInCarWash => _isInCarWash;
        public bool IsOutOfService => _isOutOfService;
        public float PersonalRewardBonus => _personalRewardBonus;

        private void Awake()
        {
            _cachedRenderers = GetComponentsInChildren<Renderer>(true);
            _cachedColliders = GetComponentsInChildren<Collider>(true);
            if (!_gridBuilt) BuildObstacleAndRoadGrid();
        }

        private void Start()
        {
            if (!_gridBuilt) BuildObstacleAndRoadGrid();
            _waitRing = CourierWaitRing.AttachTo(transform, 2.4f);

            // Simple Poly City aktifse cikis noktasi Ana Depo onundeki cadde (-12, -6) olsun
            Vector3 desiredDepot = _hasSimplePolyCity
                ? new Vector3(-12f, transform.position.y, -6f)
                : transform.position;
            _depotParkPosition = FindNearestWalkableWorldPos(desiredDepot);
            _depotParkPosition.y = transform.position.y;
            _lastProgressPos = transform.position;

            bool shouldShowOnRoad = _hasAssignedDriver && !_isInCarWash && !_isOutOfService && !_isOutOfFuel && _allowedVisualOnRoad;
            SetVisualVisible(shouldShowOnRoad);
            transform.position = new Vector3(_depotParkPosition.x, transform.position.y, _depotParkPosition.z);

            // Sehir tabelalari ve sivil trafik yoneticisi sahnede yoksa tek seferlik guvenli kurulum
            if (_hasSimplePolyCity && FindAnyObjectByType<CityWorldEnhancer>() == null)
            {
                GameObject spRoot = GameObject.Find("SimplePoly_City_Root");
                if (spRoot != null) spRoot.AddComponent<CityWorldEnhancer>();
            }
        }

        public void SetAllowedVisualOnRoad(bool allowed)
        {
            _allowedVisualOnRoad = allowed;
            SetVisualVisible(_hasAssignedDriver && !_isInCarWash && !_isOutOfService && !_isOutOfFuel && _allowedVisualOnRoad);
        }

        private void SetVisualVisible(bool visible)
        {
            _isVisualVisible = visible;
            if (_cachedRenderers == null) _cachedRenderers = GetComponentsInChildren<Renderer>(true);
            if (_cachedColliders == null) _cachedColliders = GetComponentsInChildren<Collider>(true);

            for (int i = 0; i < _cachedRenderers.Length; i++)
            {
                if (_cachedRenderers[i] != null) _cachedRenderers[i].enabled = visible;
            }
            for (int i = 0; i < _cachedColliders.Length; i++)
            {
                if (_cachedColliders[i] != null) _cachedColliders[i].enabled = visible;
            }
            if (!visible) _waitRing?.Hide();
        }

        public void BindVehicleUnit(string unitId)
        {
            _boundVehicleUnitId = unitId ?? "";
        }

        public void BindDriver(int driverId)
        {
            _boundDriverId = driverId;
        }

        public void SetOutOfFuel(bool outOfFuel)
        {
            _isOutOfFuel = outOfFuel;
            if (_isOutOfFuel)
            {
                _currentOrder = null;
                _activeRoadPath.Clear();
                _isWaitingAtStop = false;
                _isWaitingAtAddress = false;
                _waitRing?.Hide();
                transform.position = new Vector3(_depotParkPosition.x, transform.position.y, _depotParkPosition.z);
                SetVisualVisible(false);
            }
            else
            {
                SetVisualVisible(_hasAssignedDriver && !_isInCarWash && !_isOutOfService && _allowedVisualOnRoad);
            }
        }

        public void SetInCarWash(bool inCarWash)
        {
            _isInCarWash = inCarWash;
            if (_isInCarWash)
            {
                _currentOrder = null;
                _activeRoadPath.Clear();
                _isWaitingAtStop = false;
                _isWaitingAtAddress = false;
                _waitRing?.Hide();
                _accumulatedDistanceMeters = 0f;
                _accumulatedActiveSeconds = 0f;
                transform.position = new Vector3(_depotParkPosition.x, transform.position.y, _depotParkPosition.z);
                SetVisualVisible(false);
            }
            else
            {
                SetVisualVisible(_hasAssignedDriver && !_isOutOfService && !_isOutOfFuel && _allowedVisualOnRoad);
            }
        }

        public void SetOutOfService(bool outOfService)
        {
            _isOutOfService = outOfService;
            if (_isOutOfService)
            {
                _currentOrder = null;
                _activeRoadPath.Clear();
                _isWaitingAtStop = false;
                _isWaitingAtAddress = false;
                _waitRing?.Hide();
                transform.position = new Vector3(_depotParkPosition.x, transform.position.y, _depotParkPosition.z);
                SetVisualVisible(false);
            }
            else
            {
                SetVisualVisible(_hasAssignedDriver && !_isInCarWash && !_isOutOfFuel && _allowedVisualOnRoad);
            }
        }

        public void SetDirtinessMultipliers(float speedMult, float rewardMult)
        {
            _dirtSpeedMultiplier = Mathf.Clamp(speedMult, 0.5f, 1.0f);
            _dirtRewardMultiplier = Mathf.Clamp(rewardMult, 0.5f, 1.0f);
        }

        public void SetWearSpeedMultiplier(float speedMult)
        {
            _wearSpeedMultiplier = Mathf.Clamp(speedMult, 0.7f, 1.0f);
        }

        public static void RebuildNavigationGrid()
        {
            _gridBuilt = false;
            BuildObstacleAndRoadGrid();
        }

        private static void BuildObstacleAndRoadGrid()
        {
            _blockedCells.Clear();
            _openRoadCenters.Clear();
            _hasSimplePolyCity = GameObject.Find("SimplePoly_City_Root") != null;

            float minX = -36f, maxX = 36f, minZ = -36f, maxZ = 36f;
            List<Bounds> obstacleBounds = new List<Bounds>(64);

            Renderer[] allRenderers = FindObjectsByType<Renderer>();
            for (int i = 0; i < allRenderers.Length; i++)
            {
                Renderer r = allRenderers[i];
                if (r == null || !r.gameObject.activeInHierarchy) continue;
                if (r.GetComponentInParent<CourierController>() != null) continue;

                Bounds b = r.bounds;
                string n = r.gameObject.name.ToLowerInvariant();
                string rootName = r.transform.root.name.ToLowerInvariant();

                // Kucuk sokak aksesuarlari yolu tıkamasin
                if (n.Contains("light") || n.Contains("sign") || n.Contains("signal") ||
                    n.Contains("hydrant") || n.Contains("dustbin") || n.Contains("cone") ||
                    n.Contains("bench") || n.Contains("beacon") || n.Contains("crate"))
                {
                    continue;
                }

                bool isParkOrGrass = n.Contains("grass") || n.Contains("cim") || n.Contains("park") || n.Contains("green");
                if (isParkOrGrass && !n.Contains("ground") && !n.Contains("zemin"))
                {
                    obstacleBounds.Add(b);
                    continue;
                }

                bool isFlatGround = b.size.y < 0.35f && (b.size.x > 4f || b.size.z > 4f);
                if (isFlatGround || n.Contains("ground") || n.Contains("floor") || n.Contains("asphalt") || n.Contains("road") || n.Contains("yol") || n.Contains("zemin"))
                {
                    minX = Mathf.Min(minX, b.min.x);
                    maxX = Mathf.Max(maxX, b.max.x);
                    minZ = Mathf.Min(minZ, b.min.z);
                    maxZ = Mathf.Max(maxZ, b.max.z);
                    continue;
                }

                if ((b.max.y > 0.35f && (b.size.x >= 0.6f || b.size.z >= 0.6f)) ||
                    n.Contains("tree") || n.Contains("building") || n.Contains("house") || n.Contains("bina") || rootName.Contains("building"))
                {
                    obstacleBounds.Add(b);
                }
            }

            Collider[] allColliders = FindObjectsByType<Collider>();
            for (int i = 0; i < allColliders.Length; i++)
            {
                Collider c = allColliders[i];
                if (c == null || !c.enabled || c.isTrigger) continue;
                if (c.GetComponentInParent<CourierController>() != null) continue;
                Bounds b = c.bounds;
                if (b.max.y > 0.35f && b.size.y >= 0.35f)
                {
                    obstacleBounds.Add(b);
                }
            }

            _cityBounds = new Bounds();
            _cityBounds.SetMinMax(new Vector3(minX, 0f, minZ), new Vector3(maxX, 2f, maxZ));

            for (int i = 0; i < obstacleBounds.Count; i++)
            {
                Bounds ob = obstacleBounds[i];
                int gxMin = Mathf.FloorToInt((ob.min.x - OBSTACLE_PADDING) / CELL_SIZE);
                int gxMax = Mathf.CeilToInt((ob.max.x + OBSTACLE_PADDING) / CELL_SIZE);
                int gzMin = Mathf.FloorToInt((ob.min.z - OBSTACLE_PADDING) / CELL_SIZE);
                int gzMax = Mathf.CeilToInt((ob.max.z + OBSTACLE_PADDING) / CELL_SIZE);

                for (int x = gxMin; x <= gxMax; x++)
                {
                    for (int z = gzMin; z <= gzMax; z++)
                    {
                        _blockedCells.Add(new Vector2Int(x, z));
                    }
                }
            }

            int cityMinX = Mathf.FloorToInt(minX / CELL_SIZE);
            int cityMaxX = Mathf.CeilToInt(maxX / CELL_SIZE);
            int cityMinZ = Mathf.FloorToInt(minZ / CELL_SIZE);
            int cityMaxZ = Mathf.CeilToInt(maxZ / CELL_SIZE);

            for (int x = cityMinX; x <= cityMaxX; x++)
            {
                for (int z = cityMinZ; z <= cityMaxZ; z++)
                {
                    Vector2Int cell = new Vector2Int(x, z);
                    if (!_blockedCells.Contains(cell))
                    {
                        _openRoadCenters.Add(CellToWorld(cell, 0.1f));
                    }
                }
            }

            _gridBuilt = true;
        }

        private static Vector2Int WorldToCell(Vector3 pos)
        {
            return new Vector2Int(Mathf.RoundToInt(pos.x / CELL_SIZE), Mathf.RoundToInt(pos.z / CELL_SIZE));
        }

        private static Vector3 CellToWorld(Vector2Int cell, float y)
        {
            return new Vector3(cell.x * CELL_SIZE, y, cell.y * CELL_SIZE);
        }

        private static int ManhattanDistance(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        public static Vector3 FindNearestWalkableWorldPos(Vector3 pos)
        {
            if (!_gridBuilt) BuildObstacleAndRoadGrid();
            Vector2Int startCell = WorldToCell(pos);
            if (!_blockedCells.Contains(startCell))
                return CellToWorld(startCell, pos.y);

            for (int radius = 1; radius <= 18; radius++)
            {
                Vector2Int bestCell = startCell;
                float bestDist = float.MaxValue;
                bool found = false;

                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dz = -radius; dz <= radius; dz++)
                    {
                        if (Mathf.Abs(dx) != radius && Mathf.Abs(dz) != radius) continue;
                        Vector2Int candidate = new Vector2Int(startCell.x + dx, startCell.y + dz);
                        if (!_blockedCells.Contains(candidate))
                        {
                            float d = dx * dx + dz * dz;
                            if (d < bestDist)
                            {
                                bestDist = d;
                                bestCell = candidate;
                                found = true;
                            }
                        }
                    }
                }

                if (found) return CellToWorld(bestCell, pos.y);
            }

            return pos;
        }

        public void SetDepotParkPosition(Vector3 parkPos)
        {
            Vector3 desired = _hasSimplePolyCity
                ? new Vector3(-12f, transform.position.y, -6f)
                : parkPos;
            _depotParkPosition = FindNearestWalkableWorldPos(desired);
            _depotParkPosition.y = transform.position.y;
            if (!_hasAssignedDriver || _isInCarWash || _isOutOfService || _isOutOfFuel)
            {
                transform.position = _depotParkPosition;
                SetVisualVisible(false);
            }
        }

        public void SetDriverAssigned(bool assigned, float speedMult = 1f, float rewardMult = 1f)
        {
            _hasAssignedDriver = assigned;
            _personalSpeedBonus = Mathf.Max(0.5f, speedMult);
            _personalRewardBonus = Mathf.Max(0.5f, rewardMult);

            if (!_hasAssignedDriver)
            {
                _currentOrder = null;
                _activeRoadPath.Clear();
                _isWaitingAtStop = false;
                _isWaitingAtAddress = false;
                _waitRing?.Hide();
                transform.position = new Vector3(_depotParkPosition.x, transform.position.y, _depotParkPosition.z);
                SetVisualVisible(false);
            }
            else
            {
                SetVisualVisible(!_isInCarWash && !_isOutOfService && !_isOutOfFuel && _allowedVisualOnRoad);
            }
        }

        public void SetMoveSpeed(float newSpeed)
        {
            moveSpeed = Mathf.Max(1.0f, newSpeed);
        }

        private void Update()
        {
            if (!_hasAssignedDriver || _isInCarWash || _isOutOfService || _isOutOfFuel)
            {
                // Garajda, oto yikamada, arizali/bakimda veya yakiti bitti: yola cikamaz
                if (_isVisualVisible) SetVisualVisible(false);
                return;
            }

            bool wantVisible = _allowedVisualOnRoad;
            if (_isVisualVisible != wantVisible) SetVisualVisible(wantVisible);

            if (_currentOrder == null)
            {
                TryGetNextOrder();
                return;
            }

            _orderElapsedSeconds += Time.deltaTime;

            if (_isWaitingAtStop)
            {
                _waitTimer -= Time.deltaTime;
                if (_isWaitingAtAddress && _waitRing != null && _currentWaitTotal > 0.01f)
                {
                    float progress = 1f - Mathf.Clamp01(_waitTimer / _currentWaitTotal);
                    _waitRing.SetProgress(progress);
                }

                if (_waitTimer <= 0f)
                {
                    _isWaitingAtStop = false;
                    _isWaitingAtAddress = false;
                    _waitRing?.Hide();
                    _stuckTimer = 0f;
                    _lastProgressPos = transform.position;
                }
                return;
            }

            _accumulatedActiveSeconds += Time.deltaTime;
            if (_accumulatedActiveSeconds >= 5.0f)
            {
                FlushDirtAccumulation();
            }

            // Sıkışma koruyucusu: arac 5 saniye boyunca hic ilerlemezse (trafik haric) yeni rota uret
            if ((transform.position - _lastProgressPos).sqrMagnitude > 0.09f)
            {
                _lastProgressPos = transform.position;
                _stuckTimer = 0f;
            }
            else
            {
                _stuckTimer += Time.deltaTime;
                if (_stuckTimer > 5.0f)
                {
                    _stuckTimer = 0f;
                    CompleteCurrentOrder();
                    return;
                }
            }

            FollowComputedRoadPath();
        }

        private void FlushDirtAccumulation()
        {
            if (string.IsNullOrEmpty(_boundVehicleUnitId))
            {
                _accumulatedDistanceMeters = 0f;
                _accumulatedActiveSeconds = 0f;
                return;
            }

            if (_accumulatedDistanceMeters > 0.01f)
            {
                FleetManager.Instance?.ConsumeVehicleFuel(_boundVehicleUnitId, _accumulatedDistanceMeters);
                RepairShopManager.Instance?.AddVehicleWearFromDistance(_boundVehicleUnitId, _accumulatedDistanceMeters);
            }

            if (CarWashManager.Instance != null && (_accumulatedDistanceMeters > 0.01f || _accumulatedActiveSeconds > 0.01f))
            {
                CarWashManager.Instance.NotifyVehicleTravelAndTime(_boundVehicleUnitId, _accumulatedDistanceMeters, _accumulatedActiveSeconds);
            }

            _accumulatedDistanceMeters = 0f;
            _accumulatedActiveSeconds = 0f;
        }

        private void TryGetNextOrder()
        {
            if (DeliveryManager.Instance == null) return;

            DeliveryOrder next = DeliveryManager.Instance.RequestNextOrder();
            if (next != null && next.route != null && next.route.waypoints.Count > 0)
            {
                next.reward = System.Math.Max(45, System.Math.Round(next.reward * _personalRewardBonus * _dirtRewardMultiplier));
                _orderElapsedSeconds = 0f;

                if (CompanySimulationManager.Instance != null && CompanySimulationManager.Instance.UrgentOfferConsumer != null)
                {
                    PendingUrgentDispatch urgent = CompanySimulationManager.Instance.UrgentOfferConsumer.Invoke();
                    if (urgent.HasOffer)
                    {
                        next.isUrgent = true;
                        next.urgentOfferId = urgent.OfferId;
                        next.urgentTimeLimit = Mathf.Max(15f, urgent.TimeLimitSeconds);
                        if (!string.IsNullOrEmpty(urgent.RegionId)) next.regionId = urgent.RegionId;
                        HiredDriverUnit drv = _boundDriverId >= 0 && FleetManager.Instance != null ? FleetManager.Instance.GetDriverById(_boundDriverId) : null;
                        float urgentDrvMult = drv != null ? drv.UrgentRewardMultiplier : 1f;
                        next.reward = System.Math.Max(next.reward, System.Math.Round(urgent.Reward * urgentDrvMult));

                        if (_isVisualVisible)
                        {
                            FloatingTextManager.Instance?.SpawnInfoPopup(
                                transform.position + Vector3.up * 2.4f,
                                "ACİL TESLİMAT!",
                                new Color(0.95f, 0.25f, 0.20f, 1f));
                        }
                    }
                }

                _currentOrder = next;
                _currentOrder.status = OrderStatus.InProgress;

                BuildObstacleFreePathForOrder(next);

                _currentPathIndex = 0;
                _hasWaitedAtAddress = false;
                _isWaitingAtAddress = false;
                _isWaitingAtStop = true;
                _currentWaitTotal = pickupWaitTime + Random.Range(0.05f, 0.55f);
                _waitTimer = _currentWaitTotal;
                _trafficDelaySeconds = 0f;
                _showedTrafficPopup = false;
                _showedDirtyPopup = false;
                _waitRing?.Hide();

                // Cok kirli arac uyarisi (yolda gorsel farkindalik)
                if (_isVisualVisible && _dirtSpeedMultiplier < 0.99f && !_showedDirtyPopup)
                {
                    _showedDirtyPopup = true;
                    FloatingTextManager.Instance?.SpawnInfoPopup(
                        transform.position + Vector3.up * 2.2f,
                        "KİRLİ ARAÇ!",
                        new Color(0.96f, 0.56f, 0.08f, 1f));
                }
            }
        }

        private void BuildObstacleFreePathForOrder(DeliveryOrder order)
        {
            _activeRoadPath.Clear();
            _addressStopPathIndex = -1;
            Vector3 cursor = FindNearestWalkableWorldPos(transform.position);
            cursor.y = transform.position.y;
            transform.position = cursor;

            // Hedef cok yakinsa (<10m, ornegin eski merkez waypoint'i) sehir genelinde gercek bir adres sec
            Vector3 finalDest = cursor;
            for (int i = 0; i < order.route.waypoints.Count; i++)
            {
                Transform wp = order.route.waypoints[i];
                if (wp == null) continue;
                finalDest = FindNearestWalkableWorldPos(wp.position);
            }

            if ((finalDest - _depotParkPosition).sqrMagnitude < 100f && _openRoadCenters.Count > 12)
            {
                for (int tries = 0; tries < 15; tries++)
                {
                    Vector3 candidate = _openRoadCenters[Random.Range(0, _openRoadCenters.Count)];
                    if ((candidate - _depotParkPosition).sqrMagnitude >= 196f &&
                        Mathf.Abs(candidate.x) <= 36f && Mathf.Abs(candidate.z) <= 36f)
                    {
                        finalDest = candidate;
                        break;
                    }
                }
                AppendAStarGridPath(cursor, finalDest);
                cursor = finalDest;
            }
            else
            {
                for (int i = 0; i < order.route.waypoints.Count; i++)
                {
                    Transform wp = order.route.waypoints[i];
                    if (wp == null) continue;
                    Vector3 goal = FindNearestWalkableWorldPos(wp.position);
                    AppendAStarGridPath(cursor, goal);
                    cursor = goal;
                }
            }

            // Rota sonundaki teslimat adresi noktasini isaretle (burada 1.5sn beklenir ve dairesel animasyon doner)
            if (_activeRoadPath.Count > 0)
            {
                _addressStopPathIndex = _activeRoadPath.Count - 1;
            }

            AppendAStarGridPath(cursor, _depotParkPosition);

            // Sag serit offset'i uygula: karsidan gelen kuryeler birbirinin icinden gecmeden ayri seritten gider
            ApplyRightHandLaneOffset(_activeRoadPath);

            if (_activeRoadPath.Count < 2)
            {
                _activeRoadPath.Clear();
                _activeRoadPath.Add(new Vector3(finalDest.x, transform.position.y, finalDest.z));
                _addressStopPathIndex = 0;
                _activeRoadPath.Add(new Vector3(_depotParkPosition.x, transform.position.y, _depotParkPosition.z));
            }
        }

        private static void ApplyRightHandLaneOffset(List<Vector3> path)
        {
            if (path == null || path.Count < 2) return;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 dir;
                if (i == 0) dir = path[1] - path[0];
                else if (i == path.Count - 1) dir = path[i] - path[i - 1];
                else dir = path[i + 1] - path[i - 1];

                dir.y = 0f;
                if (dir.sqrMagnitude < 0.0001f) continue;
                dir.Normalize();

                // Sag serit vektoru: (dir.z, 0, -dir.x)
                Vector3 right = new Vector3(dir.z, 0f, -dir.x) * RIGHT_LANE_OFFSET;
                Vector3 p = path[i];
                path[i] = new Vector3(p.x + right.x, p.y, p.z + right.z);
            }
        }

        private void AppendAStarGridPath(Vector3 startWorld, Vector3 endWorld)
        {
            Vector2Int start = WorldToCell(startWorld);
            Vector2Int goal = WorldToCell(endWorld);
            float y = transform.position.y;

            if (start == goal)
            {
                _activeRoadPath.Add(CellToWorld(goal, y));
                return;
            }

            _openHeap.Clear();
            _cameFrom.Clear();
            _gScore.Clear();

            _cameFrom[start] = start;
            _gScore[start] = 0;
            HeapPush(new AStarNode { Cell = start, GCost = 0, FCost = ManhattanDistance(start, goal) });

            bool found = false;
            int safetyLimit = 6000;

            while (_openHeap.Count > 0 && safetyLimit-- > 0)
            {
                AStarNode current = HeapPop();
                if (current.Cell == goal)
                {
                    found = true;
                    break;
                }

                if (_gScore.TryGetValue(current.Cell, out int bestG) && current.GCost > bestG)
                    continue;

                int nextG = current.GCost + 1;
                for (int i = 0; i < 4; i++)
                {
                    Vector2Int next = current.Cell + CardinalDirs[i];
                    if (_blockedCells.Contains(next)) continue;

                    float wx = next.x * CELL_SIZE;
                    float wz = next.y * CELL_SIZE;
                    if (wx < _cityBounds.min.x - 2f || wx > _cityBounds.max.x + 2f ||
                        wz < _cityBounds.min.z - 2f || wz > _cityBounds.max.z + 2f)
                        continue;

                    if (!_gScore.TryGetValue(next, out int existingG) || nextG < existingG)
                    {
                        _gScore[next] = nextG;
                        _cameFrom[next] = current.Cell;
                        int f = nextG + ManhattanDistance(next, goal);
                        HeapPush(new AStarNode { Cell = next, GCost = nextG, FCost = f });
                    }
                }
            }

            if (found)
            {
                _reconstructBuffer.Clear();
                Vector2Int curr = goal;
                while (curr != start)
                {
                    _reconstructBuffer.Add(CellToWorld(curr, y));
                    curr = _cameFrom[curr];
                }
                for (int i = _reconstructBuffer.Count - 1; i >= 0; i--)
                {
                    _activeRoadPath.Add(_reconstructBuffer[i]);
                }
            }
        }

        private static void HeapPush(AStarNode node)
        {
            _openHeap.Add(node);
            int idx = _openHeap.Count - 1;
            while (idx > 0)
            {
                int parent = (idx - 1) >> 1;
                if (_openHeap[idx].FCost >= _openHeap[parent].FCost) break;
                AStarNode tmp = _openHeap[parent];
                _openHeap[parent] = _openHeap[idx];
                _openHeap[idx] = tmp;
                idx = parent;
            }
        }

        private static AStarNode HeapPop()
        {
            AStarNode root = _openHeap[0];
            int lastIdx = _openHeap.Count - 1;
            _openHeap[0] = _openHeap[lastIdx];
            _openHeap.RemoveAt(lastIdx);

            int count = _openHeap.Count;
            int idx = 0;
            while (true)
            {
                int left = (idx << 1) + 1;
                int right = left + 1;
                int smallest = idx;

                if (left < count && _openHeap[left].FCost < _openHeap[smallest].FCost) smallest = left;
                if (right < count && _openHeap[right].FCost < _openHeap[smallest].FCost) smallest = right;
                if (smallest == idx) break;

                AStarNode tmp = _openHeap[idx];
                _openHeap[idx] = _openHeap[smallest];
                _openHeap[smallest] = tmp;
                idx = smallest;
            }
            return root;
        }

        private void FollowComputedRoadPath()
        {
            if (_currentPathIndex >= _activeRoadPath.Count)
            {
                CompleteCurrentOrder();
                return;
            }

            Vector3 targetPos = _activeRoadPath[_currentPathIndex];
            targetPos.y = transform.position.y;

            float effectiveSpeed = moveSpeed * _personalSpeedBonus * _dirtSpeedMultiplier * _wearSpeedMultiplier * World.MapBonusManager.GlobalTurboSpeedMultiplier;

            // Sivil sehir trafigi kontrolu: onde yavaslayan arac varsa trafige takil ve gecikme biriktir
            bool inTraffic = _isVisualVisible && CityTrafficManager.IsBlockedByTrafficAhead(transform.position, transform.forward, 3.8f);
            if (inTraffic)
            {
                effectiveSpeed *= 0.32f;
                _trafficDelaySeconds += Time.deltaTime;
                if (_trafficDelaySeconds >= 1.2f && !_showedTrafficPopup)
                {
                    _showedTrafficPopup = true;
                    FloatingTextManager.Instance?.SpawnInfoPopup(
                        transform.position + Vector3.up * 2.1f,
                        "TRAFİK!",
                        new Color(0.98f, 0.72f, 0.12f, 1f));
                }
            }

            float stepDist = effectiveSpeed * Time.deltaTime;
            float arrivalDist = Mathf.Max(waypointThreshold, stepDist * 1.1f);
            float dx = targetPos.x - transform.position.x;
            float dz = targetPos.z - transform.position.z;

            if (dx * dx + dz * dz <= arrivalDist * arrivalDist)
            {
                _accumulatedDistanceMeters += Mathf.Sqrt(dx * dx + dz * dz);
                transform.position = targetPos;

                // Teslimat adresine ulasildi: 1.5 saniye bekle ve uzerinde dairesel animasyon oynat
                if (!_hasWaitedAtAddress && _currentPathIndex == _addressStopPathIndex)
                {
                    _hasWaitedAtAddress = true;
                    _currentPathIndex++;
                    _isWaitingAtStop = true;
                    _isWaitingAtAddress = true;
                    _currentWaitTotal = Mathf.Max(0.2f, addressWaitDuration);
                    _waitTimer = _currentWaitTotal;
                    if (_isVisualVisible)
                    {
                        if (_waitRing == null) _waitRing = CourierWaitRing.AttachTo(transform, 2.4f);
                        _waitRing.SetProgress(0f);
                    }
                    return;
                }

                _currentPathIndex++;
                if (_currentPathIndex >= _activeRoadPath.Count)
                {
                    CompleteCurrentOrder();
                }
                return;
            }

            MoveStepToward(targetPos, effectiveSpeed, trackDirt: true);
        }

        private void MoveStepToward(Vector3 targetPos, float speed, bool trackDirt)
        {
            Vector3 nextPos = Vector3.MoveTowards(transform.position, targetPos, speed * Time.deltaTime);
            Vector3 flatDir = new Vector3(nextPos.x - transform.position.x, 0f, nextPos.z - transform.position.z);
            if (trackDirt)
            {
                _accumulatedDistanceMeters += flatDir.magnitude;
            }
            transform.position = nextPos;

            if (flatDir.sqrMagnitude > 0.0001f)
            {
                Quaternion lookRot = Quaternion.LookRotation(flatDir);
                transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, 18f * Time.deltaTime);
            }
        }

        private void CompleteCurrentOrder()
        {
            FlushDirtAccumulation();

            DeliveryOrder order = _currentOrder;
            if (order != null)
            {
                bool isLateFromTraffic = _trafficDelaySeconds >= TRAFFIC_PENALTY_THRESHOLD_SECONDS;
                bool isUrgent = order.isUrgent;
                bool urgentExpired = isUrgent && _orderElapsedSeconds > order.urgentTimeLimit;
                bool urgentOnTime = isUrgent && !urgentExpired && !isLateFromTraffic;

                bool isDamaged = false;
                double rewardEarned = 0;

                int vehicleTierIdx = 0;
                if (FleetManager.Instance != null && !string.IsNullOrEmpty(_boundVehicleUnitId))
                {
                    var veh = FleetManager.Instance.GetVehicleByUnitId(_boundVehicleUnitId);
                    if (veh != null) vehicleTierIdx = veh.tierIndex;

                    if (CompanySimulationManager.Instance != null)
                    {
                        var drv = _boundDriverId >= 0 ? FleetManager.Instance.GetDriverById(_boundDriverId) : null;
                        if (CompanySimulationManager.Instance.EvaluateTripIncident(veh, drv, out isDamaged, out double _, out string incidentSummary) &&
                            _isVisualVisible && !string.IsNullOrEmpty(incidentSummary))
                        {
                            FloatingTextManager.Instance?.SpawnInfoPopup(
                                transform.position + Vector3.up * 2.6f,
                                incidentSummary,
                                new Color(0.95f, 0.35f, 0.15f, 1f));
                        }
                    }
                }

                if (isLateFromTraffic)
                {
                    // Musteri memnuniyetsizligi: kazanc yok + paket bedeli tazminati bizden kesilir!
                    double penalty = System.Math.Max(25, System.Math.Round(order.reward * 0.45));
                    double charged = EconomyManager.Instance != null
                        ? EconomyManager.Instance.ChargePackagePenalty(penalty)
                        : penalty;

                    AudioManager.Instance?.PlayPenalty();
                    if (_isVisualVisible)
                    {
                        FloatingTextManager.Instance?.SpawnPenaltyPopup(
                            transform.position + Vector3.up * 2.2f,
                            charged,
                            "Gecikme Tazminatı!");
                    }
                }
                else if (DeliveryManager.Instance != null)
                {
                    if (urgentExpired)
                    {
                        order.reward = System.Math.Max(25, System.Math.Round(order.reward * 0.45));
                    }
                    else if (isDamaged)
                    {
                        order.reward = System.Math.Max(20, System.Math.Round(order.reward * 0.70));
                    }

                    // Anlamli Kargo <-> Arac eslesme carpani
                    float matchMult = DeliveryManager.GetVehicleMatchMultiplier(
                        order.cargoType, vehicleTierIdx, out bool isPerfectMatch, out bool isMismatch);
                    if (matchMult != 1.0f)
                    {
                        order.reward = System.Math.Max(20, System.Math.Round(order.reward * matchMult));
                        if (_isVisualVisible)
                        {
                            string cargoLbl = DeliveryManager.GetCargoLabel(order.cargoType);
                            if (isPerfectMatch)
                            {
                                FloatingTextManager.Instance?.SpawnInfoPopup(
                                    transform.position + Vector3.up * 2.85f,
                                    $"Uyumlu • {cargoLbl} (+%{Mathf.RoundToInt((matchMult - 1f) * 100f)})",
                                    new Color(0.20f, 0.85f, 0.52f, 1f));
                            }
                            else if (isMismatch)
                            {
                                FloatingTextManager.Instance?.SpawnInfoPopup(
                                    transform.position + Vector3.up * 2.85f,
                                    $"Uygunsuz • {cargoLbl}",
                                    new Color(0.95f, 0.55f, 0.20f, 1f));
                            }
                        }
                    }

                    rewardEarned = order.reward;
                    DeliveryManager.Instance.CompleteOrder(order);
                    if (_isVisualVisible)
                    {
                        FloatingTextManager.Instance?.SpawnMoneyPopup(
                            transform.position + Vector3.up * 2.0f,
                            rewardEarned);
                    }
                }

                if (rewardEarned > 0 && FleetManager.Instance != null && !string.IsNullOrEmpty(_boundVehicleUnitId))
                {
                    var deliveredVeh = FleetManager.Instance.GetVehicleByUnitId(_boundVehicleUnitId);
                    if (deliveredVeh != null) deliveredVeh.totalEarned += rewardEarned;
                }

                CompanySimulationManager.Instance?.RecordDeliveryOutcome(
                    _boundVehicleUnitId,
                    _boundDriverId,
                    order.regionId,
                    rewardEarned,
                    isLateFromTraffic || urgentExpired,
                    isDamaged,
                    isUrgent,
                    urgentOnTime);
            }
            _orderElapsedSeconds = 0f;
            _currentOrder = null;
            _activeRoadPath.Clear();
            _addressStopPathIndex = -1;
            _hasWaitedAtAddress = false;
            _isWaitingAtAddress = false;
            _trafficDelaySeconds = 0f;
            _showedTrafficPopup = false;
            _waitRing?.Hide();

            // Teslimat bitiminde aracin kirliligini artir ve esigi gectiyse otomatik oto yikamaya gonder
            if (!string.IsNullOrEmpty(_boundVehicleUnitId) && CarWashManager.Instance != null)
            {
                CarWashManager.Instance.NotifyVehicleDeliveryCompleted(_boundVehicleUnitId);
            }

            // Bagimsiz tamir atolyesi icin teslimat yipranmasini kaydet
            if (!string.IsNullOrEmpty(_boundVehicleUnitId))
            {
                RepairShopManager.Instance?.NotifyVehicleDeliveryCompleted(_boundVehicleUnitId);
            }
        }
    }
}
