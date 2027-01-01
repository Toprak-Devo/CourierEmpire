using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Employees;
using CourierEmpire.Progression;
using CourierEmpire.UI;

namespace CourierEmpire.World
{
    public enum MapBonusKind
    {
        GoldPackage = 0,
        TurboLightning = 1
    }

    /// <summary>
    /// Sehir haritasinda 45-90 saniyede bir aktif bina veya arac uzerinde beliren
    /// tiklanabilir bonus balonlarini (Altin Paket & Turbo Simsek) Object Pooling ile yonetir.
    /// </summary>
    public class MapBonusManager : MonoBehaviour
    {
        public static MapBonusManager Instance { get; private set; }

        /// <summary>
        /// Turbo Simsek aktifken 1.5f, aksi halde 1.0f doner.
        /// </summary>
        public static float GlobalTurboSpeedMultiplier { get; private set; } = 1f;
        public static float TurboRemainingSeconds { get; private set; }

        private const float SPAWN_INTERVAL_MIN = 45f;
        private const float SPAWN_INTERVAL_MAX = 90f;
        private const float BALLOON_LIFETIME = 20f;
        private const float TURBO_DURATION = 30f;
        private const int MAX_ACTIVE_BALLOONS = 2;

        private sealed class PooledBalloon
        {
            public GameObject Root;
            public Transform CanvasTr;
            public Image Bg;
            public Outline Border;
            public Text Label;
            public Button TapButton;
            public MapBonusKind Kind;
            public Transform TargetTransform;
            public Vector3 WorldOffset;
            public Vector3 AnchorPos;
            public float Age;
            public bool Active;
            public float BobPhase;
        }

        private readonly List<PooledBalloon> _pool = new List<PooledBalloon>(MAX_ACTIVE_BALLOONS);
        private readonly List<Transform> _candidateTargets = new List<Transform>(16);
        private int _activeCount;
        private float _nextSpawnTimer;
        private Camera _cam;

        public static MapBonusManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("MapBonusManager");
            Instance = go.AddComponent<MapBonusManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            _cam = Camera.main;
            ScheduleNextSpawn();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                GlobalTurboSpeedMultiplier = 1f;
                TurboRemainingSeconds = 0f;
            }
        }

        private void ScheduleNextSpawn()
        {
            _nextSpawnTimer = Random.Range(SPAWN_INTERVAL_MIN, SPAWN_INTERVAL_MAX);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // 1. Turbo sayaci (sadece aktifse calisir)
            if (TurboRemainingSeconds > 0f)
            {
                TurboRemainingSeconds -= dt;
                if (TurboRemainingSeconds <= 0f)
                {
                    TurboRemainingSeconds = 0f;
                    GlobalTurboSpeedMultiplier = 1f;
                }
            }

            // 2. Spawn sayaci
            if (_activeCount < MAX_ACTIVE_BALLOONS)
            {
                _nextSpawnTimer -= dt;
                if (_nextSpawnTimer <= 0f)
                {
                    SpawnRandomBalloon();
                    ScheduleNextSpawn();
                }
            }

            // 3. Aktif balon yoksa hicbir pozisyon/animasyon guncellemesi yapma
            if (_activeCount == 0) return;

            if (_cam == null) _cam = Camera.main;
            float t = Time.time;

            for (int i = 0; i < _pool.Count; i++)
            {
                var b = _pool[i];
                if (!b.Active) continue;

                b.Age += dt;
                if (b.Age >= BALLOON_LIFETIME)
                {
                    DespawnBalloon(b);
                    continue;
                }

                // Hedef hareket ediyorsa takip et (arac), yoksa sabit bina ustu
                Vector3 basePos = b.TargetTransform != null && b.TargetTransform.gameObject.activeInHierarchy
                    ? b.TargetTransform.position + b.WorldOffset
                    : b.AnchorPos;

                float bob = Mathf.Sin(t * 3.1f + b.BobPhase) * 0.35f;
                b.Root.transform.position = basePos + new Vector3(0f, bob, 0f);

                if (_cam != null && b.CanvasTr != null)
                    b.CanvasTr.forward = _cam.transform.forward;

                // Son 2 saniyede yumusak kuculerek kaybolma
                if (b.Age > BALLOON_LIFETIME - 2f)
                {
                    float k = Mathf.Clamp01((BALLOON_LIFETIME - b.Age) / 2f);
                    b.CanvasTr.localScale = Vector3.one * (0.021f * k);
                }
            }
        }

        private void SpawnRandomBalloon()
        {
            Transform target = PickRandomTarget();
            if (target == null) return;

            PooledBalloon b = GetOrCreateBalloon();
            if (b == null) return;

            MapBonusKind kind = Random.value < 0.6f ? MapBonusKind.GoldPackage : MapBonusKind.TurboLightning;
            b.Kind = kind;
            b.TargetTransform = target;
            b.WorldOffset = target.GetComponent<CourierController>() != null
                ? new Vector3(0f, 3.2f, 0f)
                : new Vector3(0f, 2.2f, 0f);
            b.AnchorPos = target.position + b.WorldOffset;
            b.Age = 0f;
            b.BobPhase = Random.Range(0f, Mathf.PI * 2f);
            b.Active = true;
            _activeCount++;

            if (kind == MapBonusKind.GoldPackage)
            {
                b.Bg.color = new Color(0.961f, 0.722f, 0.180f, 0.96f); // Altin
                b.Border.effectColor = new Color(1f, 0.95f, 0.70f, 0.95f);
                b.Label.text = "₺+";
                b.Label.color = new Color(0.16f, 0.10f, 0.02f, 1f);
            }
            else
            {
                b.Bg.color = new Color(0.169f, 0.612f, 0.949f, 0.96f); // Turbo Mavi
                b.Border.effectColor = new Color(0.75f, 0.95f, 1f, 0.95f);
                b.Label.text = "⚡";
                b.Label.color = Color.white;
            }

            b.Root.transform.position = b.AnchorPos;
            b.CanvasTr.localScale = Vector3.one * 0.021f;
            b.Root.SetActive(true);
        }

        private Transform PickRandomTarget()
        {
            _candidateTargets.Clear();

            var markers = FindObjectsByType<WorldBuildingMarker>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < markers.Length; i++)
            {
                if (markers[i] != null && markers[i].gameObject.activeInHierarchy)
                    _candidateTargets.Add(markers[i].transform);
            }

            var couriers = FindObjectsByType<CourierController>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            for (int i = 0; i < couriers.Length; i++)
            {
                if (couriers[i] != null && couriers[i].gameObject.activeInHierarchy)
                    _candidateTargets.Add(couriers[i].transform);
            }

            if (_candidateTargets.Count == 0) return null;
            return _candidateTargets[Random.Range(0, _candidateTargets.Count)];
        }

        private PooledBalloon GetOrCreateBalloon()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                if (!_pool[i].Active) return _pool[i];
            }
            if (_pool.Count >= MAX_ACTIVE_BALLOONS) return null;

            GameObject root = new GameObject($"MapBonus_Balloon_{_pool.Count}");
            root.transform.SetParent(transform, false);

            SphereCollider col = root.AddComponent<SphereCollider>();
            col.radius = 1.4f;
            col.isTrigger = true;

            GameObject canvasGo = new GameObject("BalloonCanvas");
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.transform.localScale = Vector3.one * 0.021f;

            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 25;
            canvasGo.AddComponent<GraphicRaycaster>();

            RectTransform crt = canvasGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(110f, 110f);

            Image bg = canvasGo.AddComponent<Image>();
            bg.sprite = WorldBuildingStatusProvider.GetCircleSprite();
            bg.color = new Color(0.961f, 0.722f, 0.180f, 0.96f);

            Outline ol = canvasGo.AddComponent<Outline>();
            ol.effectColor = Color.white;
            ol.effectDistance = new Vector2(3f, -3f);

            Shadow sh = canvasGo.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
            sh.effectDistance = new Vector2(0f, -6f);

            GameObject lblGo = new GameObject("Lbl");
            lblGo.transform.SetParent(canvasGo.transform, false);
            Text lbl = lblGo.AddComponent<Text>();
            lbl.font = UITheme.GetFont(UIFontWeight.Bold);
            lbl.fontSize = 48;
            lbl.fontStyle = FontStyle.Bold;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.raycastTarget = false;
            UIStyleHelper.SetAnchors(lbl.rectTransform, Vector2.zero, Vector2.one);

            Button btn = canvasGo.AddComponent<Button>();
            btn.targetGraphic = bg;

            var balloon = new PooledBalloon
            {
                Root = root,
                CanvasTr = canvasGo.transform,
                Bg = bg,
                Border = ol,
                Label = lbl,
                TapButton = btn,
                Active = false
            };

            btn.onClick.AddListener(() => CollectBalloon(balloon));
            var clickProxy = root.AddComponent<MapBonusClickProxy>();
            clickProxy.Bind(this, balloon);

            root.SetActive(false);
            _pool.Add(balloon);
            return balloon;
        }

        private void CollectBalloon(PooledBalloon b)
        {
            if (b == null || !b.Active) return;

            Vector3 popupPos = b.Root.transform.position + Vector3.up * 0.6f;
            if (b.Kind == MapBonusKind.GoldPackage)
            {
                int pLvl = PlayerLevelSystem.Instance != null ? PlayerLevelSystem.Instance.CurrentLevel : 1;
                int reward = Mathf.RoundToInt(250 + pLvl * 85);
                EconomyManager.Instance?.AddMoney(reward);
                FloatingTextManager.Instance?.SpawnInfoPopup(
                    popupPos,
                    $"+₺{reward:N0}",
                    new Color(1f, 0.84f, 0.25f, 1f));
            }
            else
            {
                TurboRemainingSeconds = TURBO_DURATION;
                GlobalTurboSpeedMultiplier = 1.5f;
                FloatingTextManager.Instance?.SpawnInfoPopup(
                    popupPos,
                    "TURBO x1.5!",
                    new Color(0.31f, 0.76f, 0.97f, 1f));
            }

            AudioManager.Instance?.PlayCoin();
            DespawnBalloon(b);
        }

        private void DespawnBalloon(PooledBalloon b)
        {
            if (!b.Active) return;
            b.Active = false;
            b.TargetTransform = null;
            b.Root.SetActive(false);
            _activeCount = Mathf.Max(0, _activeCount - 1);
        }

        private sealed class MapBonusClickProxy : MonoBehaviour
        {
            private MapBonusManager _mgr;
            private PooledBalloon _balloon;

            public void Bind(MapBonusManager mgr, PooledBalloon balloon)
            {
                _mgr = mgr;
                _balloon = balloon;
            }

            private void OnMouseUpAsButton()
            {
                if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                    return;
                _mgr?.CollectBalloon(_balloon);
            }
        }
    }
}
