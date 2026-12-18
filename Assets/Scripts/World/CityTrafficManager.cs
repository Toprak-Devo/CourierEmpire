using System.Collections.Generic;
using UnityEngine;

namespace CourierEmpire.World
{
    /// <summary>
    /// Simple Poly City 7x7 yol aginda (-36..+36, adim 12) sag seritte dogal sekilde dolasan
    /// sivil sehir trafigini yonetir. Kuryeler onlerindeki sivil trafigi algilayip yavaslayabilir.
    /// </summary>
    public class CityTrafficManager : MonoBehaviour
    {
        public static CityTrafficManager Instance { get; private set; }

        [Header("Sivil Trafik Ayarlari")]
        [SerializeField] private List<GameObject> civilianVehiclePrefabs = new List<GameObject>();
        [SerializeField] private int trafficCarCount = 8;
        [SerializeField] private float minSpeed = 2.6f;
        [SerializeField] private float maxSpeed = 4.2f;

        private const int GRID_MIN = -3;
        private const int GRID_MAX = 3;
        private const float GRID_STEP = 12f;
        private const float RIGHT_LANE_OFFSET = 0.55f;

        private sealed class TrafficCar
        {
            public Transform Root;
            public Vector2Int CurrentNode;
            public Vector2Int TargetNode;
            public Vector3 TargetWorld;
            public float BaseSpeed;
            public float WaitTimer;
        }

        private readonly List<TrafficCar> _cars = new List<TrafficCar>(12);
        private static readonly List<Transform> _activeCarTransforms = new List<Transform>(12);

        private static readonly Vector2Int[] Dirs =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _activeCarTransforms.Clear();
        }

        public void SetCivilianPrefabs(List<GameObject> prefabs)
        {
            civilianVehiclePrefabs = prefabs ?? new List<GameObject>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            SpawnTrafficFleet();
        }

        private void OnDestroy()
        {
            _activeCarTransforms.Clear();
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Kuryenin hemen onunde (ileri koni icinde) yavaslayan/duran sivil trafik araci var mi kontrol eder.
        /// </summary>
        public static bool IsBlockedByTrafficAhead(Vector3 worldPos, Vector3 forward, float checkDist = 3.8f)
        {
            if (_activeCarTransforms.Count == 0) return false;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f) return false;
            forward.Normalize();

            float sqrMax = checkDist * checkDist;
            for (int i = 0; i < _activeCarTransforms.Count; i++)
            {
                Transform t = _activeCarTransforms[i];
                if (t == null) continue;
                Vector3 diff = t.position - worldPos;
                diff.y = 0f;
                float sqr = diff.sqrMagnitude;
                if (sqr < 0.04f || sqr > sqrMax) continue;

                float dot = Vector3.Dot(forward, diff.normalized);
                if (dot > 0.65f)
                {
                    return true;
                }
            }
            return false;
        }

        private void SpawnTrafficFleet()
        {
            _cars.Clear();
            _activeCarTransforms.Clear();

            // Inspector listesi bossa Resources/Vehicles/Traffic altindaki SimplePoly 3D arac prefablarini yukle
            if (civilianVehiclePrefabs == null || civilianVehiclePrefabs.Count == 0)
            {
                GameObject[] loaded = Resources.LoadAll<GameObject>("Vehicles/Traffic");
                if (loaded != null && loaded.Length > 0)
                {
                    civilianVehiclePrefabs = new List<GameObject>(loaded);
                }
            }

            if (civilianVehiclePrefabs == null || civilianVehiclePrefabs.Count == 0)
            {
                Debug.LogWarning("[CityTrafficManager] 3D trafik araci prefablari bulunamadi; kutu prototip olusturulmayacak.");
                return;
            }

            int count = Mathf.Clamp(trafficCarCount, 3, 12);
            for (int i = 0; i < count; i++)
            {
                GameObject carGo = CreateTrafficCarVisual(i);
                if (carGo == null) continue;
                carGo.transform.SetParent(transform, false);

                Vector2Int startNode = new Vector2Int(Random.Range(GRID_MIN, GRID_MAX + 1), Random.Range(GRID_MIN, GRID_MAX + 1));
                Vector2Int nextNode = PickNextIntersection(startNode, Vector2Int.zero);

                Vector3 segDir = (new Vector3(nextNode.x * GRID_STEP, 0f, nextNode.y * GRID_STEP) -
                                  new Vector3(startNode.x * GRID_STEP, 0f, startNode.y * GRID_STEP)).normalized;
                Vector3 right = new Vector3(segDir.z, 0f, -segDir.x) * RIGHT_LANE_OFFSET;
                Vector3 startWorld = new Vector3(startNode.x * GRID_STEP, 0.02f, startNode.y * GRID_STEP) + right;
                Vector3 targetWorld = new Vector3(nextNode.x * GRID_STEP, 0.02f, nextNode.y * GRID_STEP) + right;

                carGo.transform.position = Vector3.Lerp(startWorld, targetWorld, Random.Range(0.15f, 0.85f));
                if (segDir.sqrMagnitude > 0.01f)
                    carGo.transform.rotation = Quaternion.LookRotation(segDir);

                _cars.Add(new TrafficCar
                {
                    Root = carGo.transform,
                    CurrentNode = startNode,
                    TargetNode = nextNode,
                    TargetWorld = targetWorld,
                    BaseSpeed = Random.Range(minSpeed, maxSpeed),
                    WaitTimer = 0f
                });
                _activeCarTransforms.Add(carGo.transform);
            }
        }

        private GameObject CreateTrafficCarVisual(int index)
        {
            if (civilianVehiclePrefabs == null || civilianVehiclePrefabs.Count == 0) return null;

            GameObject prefab = civilianVehiclePrefabs[index % civilianVehiclePrefabs.Count];
            if (prefab == null) return null;

            GameObject root = new GameObject($"Civilian_Traffic_{index + 1:00}");
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            GameObject inst = Instantiate(prefab, root.transform);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one * 0.175f;

            // Trafik araclarindaki colliderlari kaldir (yol izgarasi ve kuryelerle fiziksel takilma olmasin)
            Collider[] cols = inst.GetComponentsInChildren<Collider>(true);
            for (int c = 0; c < cols.Length; c++)
            {
                if (cols[c] != null) Destroy(cols[c]);
            }

            // Yonu ileri (+Z) hizala ve tekerlekleri tam y=0 zeminine oturt
            Renderer[] rs = inst.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int r = 1; r < rs.Length; r++) b.Encapsulate(rs[r].bounds);

                if (b.size.x > b.size.z * 1.15f)
                {
                    inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    b = rs[0].bounds;
                    for (int r = 1; r < rs.Length; r++) b.Encapsulate(rs[r].bounds);
                }

                inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            }

            return root;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _cars.Count; i++)
            {
                TrafficCar car = _cars[i];
                if (car.Root == null) continue;

                if (car.WaitTimer > 0f)
                {
                    car.WaitTimer -= dt;
                    continue;
                }

                // Ondeki baska sivil araca yaklasirsa yavasla
                float speed = car.BaseSpeed;
                Vector3 fwd = car.Root.forward;
                for (int j = 0; j < _cars.Count; j++)
                {
                    if (i == j || _cars[j].Root == null) continue;
                    Vector3 diff = _cars[j].Root.position - car.Root.position;
                    diff.y = 0f;
                    if (diff.sqrMagnitude < 9.0f && Vector3.Dot(fwd, diff.normalized) > 0.7f)
                    {
                        speed *= 0.25f;
                        break;
                    }
                }

                Vector3 pos = car.Root.position;
                Vector3 next = Vector3.MoveTowards(pos, car.TargetWorld, speed * dt);
                Vector3 dir = next - pos;
                dir.y = 0f;
                car.Root.position = next;

                if (dir.sqrMagnitude > 0.0001f)
                {
                    car.Root.rotation = Quaternion.Slerp(car.Root.rotation, Quaternion.LookRotation(dir), 10f * dt);
                }

                if ((car.TargetWorld - next).sqrMagnitude < 0.08f)
                {
                    // Kavsakta bazen kisa trafik isigi beklemesi (dogal trafik yogunlugu olusturur)
                    if (Random.value < 0.22f)
                    {
                        car.WaitTimer = Random.Range(0.9f, 2.2f);
                    }

                    Vector2Int prevDir = car.TargetNode - car.CurrentNode;
                    Vector2Int newNext = PickNextIntersection(car.TargetNode, prevDir);
                    car.CurrentNode = car.TargetNode;
                    car.TargetNode = newNext;

                    Vector3 segDir = new Vector3(
                        (car.TargetNode.x - car.CurrentNode.x) * GRID_STEP,
                        0f,
                        (car.TargetNode.y - car.CurrentNode.y) * GRID_STEP).normalized;
                    Vector3 right = new Vector3(segDir.z, 0f, -segDir.x) * RIGHT_LANE_OFFSET;
                    car.TargetWorld = new Vector3(car.TargetNode.x * GRID_STEP, 0.02f, car.TargetNode.y * GRID_STEP) + right;
                }
            }
        }

        private static Vector2Int PickNextIntersection(Vector2Int node, Vector2Int prevDir)
        {
            List<Vector2Int> valid = new List<Vector2Int>(4);
            for (int i = 0; i < Dirs.Length; i++)
            {
                Vector2Int d = Dirs[i];
                if (prevDir != Vector2Int.zero && d == -prevDir) continue; // U donusu yapma
                Vector2Int cand = node + d;
                if (cand.x >= GRID_MIN && cand.x <= GRID_MAX && cand.y >= GRID_MIN && cand.y <= GRID_MAX)
                    valid.Add(cand);
            }

            if (valid.Count == 0)
            {
                for (int i = 0; i < Dirs.Length; i++)
                {
                    Vector2Int cand = node + Dirs[i];
                    if (cand.x >= GRID_MIN && cand.x <= GRID_MAX && cand.y >= GRID_MIN && cand.y <= GRID_MAX)
                        valid.Add(cand);
                }
            }

            return valid.Count > 0 ? valid[Random.Range(0, valid.Count)] : node;
        }
    }
}
