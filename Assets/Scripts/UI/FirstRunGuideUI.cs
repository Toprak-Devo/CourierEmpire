using System.Collections;
using CourierEmpire.Audio;
using CourierEmpire.Delivery;
using CourierEmpire.Vehicles;
using CourierEmpire.Warehouse;
using CourierEmpire.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Yeni oyuncular icin hafif, engelleyici olmayan ve kapatilabilir 4 adimli
    /// "Ilk 60 Saniye" yonlendirme karti. Tamamlandiginda veya kapatildiginda PlayerPrefs'e kaydedilir.
    /// </summary>
    public class FirstRunGuideUI : MonoBehaviour
    {
        private const string PrefDoneKey = "CE_FTUE_DONE";
        private const string PrefStepKey = "CE_FTUE_STEP";

        private static readonly string[] StepTitles =
        {
            "1/4  Araçlar → Galeri'den yeni bir araç al",
            "2/4  Bir şoför kirala ve aracına ata",
            "3/4  İlk teslimatını tamamla (+₺ kazan)",
            "4/4  Yeşil oklu bir binayı yükselt"
        };

        private static FirstRunGuideUI _instance;

        private GameObject _cardGo;
        private Text _stepText;
        private Image _fillImg;
        private int _currentStep;
        private float _checkTimer;
        private int _baselineDeliveries = -1;
        private int _baselineVehicles = -1;
        private bool _completedBannerShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoBootstrap()
        {
            if (PlayerPrefs.GetInt(PrefDoneKey, 0) == 1) return;
            Scene active = SceneManager.GetActiveScene();
            if (active.name != "02_Game") return;
            if (_instance != null) return;

            GameObject go = new GameObject("FirstRun_Guide_UI");
            _instance = go.AddComponent<FirstRunGuideUI>();
        }

        private IEnumerator Start()
        {
            if (PlayerPrefs.GetInt(PrefDoneKey, 0) == 1)
            {
                Destroy(gameObject);
                yield break;
            }

            // Ana UI Canvas hazir olana kadar kisa bekle
            yield return new WaitForSeconds(0.8f);

            GameObject mainUi = GameObject.Find("--- MAIN_GAME_UI ---");
            if (mainUi == null)
            {
                Destroy(gameObject);
                yield break;
            }

            _currentStep = Mathf.Clamp(PlayerPrefs.GetInt(PrefStepKey, 0), 0, StepTitles.Length - 1);
            BuildCard(mainUi.transform);
            CaptureBaselines();
            RefreshCardVisual();
        }

        private void CaptureBaselines()
        {
            if (DeliveryManager.Instance != null)
                _baselineDeliveries = DeliveryManager.Instance.CompletedDeliveriesCount;
            if (FleetManager.Instance != null)
                _baselineVehicles = FleetManager.Instance.OwnedVehicles.Count;
        }

        private void BuildCard(Transform canvasParent)
        {
            Sprite pillSpr = UIKenneySkin.PillSprite;

            GameObject card = new GameObject("Guide_Pill_Card", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(canvasParent, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.03f, 0.712f);
            rt.anchorMax = new Vector2(0.74f, 0.758f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            SafeAreaFitter safe = card.AddComponent<SafeAreaFitter>();
            safe.Configure(top: true, bottom: false);

            Image bg = card.GetComponent<Image>();
            bg.sprite = pillSpr;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.060f, 0.130f, 0.230f, 0.92f);
            bg.raycastTarget = true;

            Outline ol = card.AddComponent<Outline>();
            ol.effectColor = new Color(0.376f, 0.757f, 0.898f, 0.70f);
            ol.effectDistance = new Vector2(1.2f, -1.2f);
            ModernUIKit.AddSoftShadow(card, -2f);

            // Sol hedef rozeti
            Image iconChip = UIStyleHelper.CreatePanel(
                card.transform, "StepIcon", new Color(0.145f, 0.729f, 0.435f, 1f), pillSpr,
                new Vector2(0.018f, 0.14f), new Vector2(0.105f, 0.86f), false);
            UIKenneyIcons.PlaceIcon(iconChip.transform, "star", Color.white,
                new Vector2(0.20f, 0.20f), new Vector2(0.80f, 0.80f), "Ico");

            // Metin
            _stepText = UIStyleHelper.CreateLabel(
                card.transform, "Txt_Step", StepTitles[0],
                12, 17, new Color(1f, 1f, 0.941f, 1f), TextAnchor.MiddleLeft,
                new Vector2(0.125f, 0.18f), new Vector2(0.875f, 0.90f), UIFontWeight.SemiBold);

            // Alt ince ilerleme cubugu
            Image track = UIStyleHelper.CreatePanel(
                card.transform, "Track", new Color(0.03f, 0.06f, 0.12f, 0.85f), pillSpr,
                new Vector2(0.125f, 0.08f), new Vector2(0.875f, 0.18f), false);
            _fillImg = UIStyleHelper.CreatePanel(
                track.transform, "Fill", new Color(0.376f, 0.757f, 0.898f, 1f), pillSpr,
                new Vector2(0f, 0f), new Vector2(0.25f, 1f), false);

            // Kapat (X) butonu
            Image closeBg = UIStyleHelper.CreatePanel(
                card.transform, "Btn_CloseGuide", new Color(0.22f, 0.30f, 0.42f, 0.85f), pillSpr,
                new Vector2(0.900f, 0.16f), new Vector2(0.980f, 0.84f), true);
            UIKenneyIcons.PlaceIcon(closeBg.transform, "close", Color.white,
                new Vector2(0.26f, 0.26f), new Vector2(0.74f, 0.74f), "X");
            Button closeBtn = closeBg.gameObject.AddComponent<Button>();
            closeBtn.targetGraphic = closeBg;
            closeBtn.onClick.AddListener(DismissPermanently);

            _cardGo = card;
        }

        private void Update()
        {
            if (_cardGo == null || _completedBannerShown) return;

            _checkTimer += Time.unscaledDeltaTime;
            if (_checkTimer < 0.6f) return;
            _checkTimer = 0f;

            if (IsCurrentStepComplete())
            {
                _currentStep++;
                PlayerPrefs.SetInt(PrefStepKey, _currentStep);
                PlayerPrefs.Save();

                if (_currentStep >= StepTitles.Length)
                {
                    StartCoroutine(ShowCompletedAndFinish());
                }
                else
                {
                    AudioManager.Instance?.PlayQuestComplete();
                    RefreshCardVisual();
                }
            }
        }

        private bool IsCurrentStepComplete()
        {
            if (_currentStep == 0)
            {
                if (FleetManager.Instance == null) return false;
                int count = FleetManager.Instance.OwnedVehicles.Count;
                return (_baselineVehicles >= 0 && count > _baselineVehicles) || count >= 2;
            }
            if (_currentStep == 1)
            {
                if (FleetManager.Instance == null) return false;
                var drivers = FleetManager.Instance.HiredDrivers;
                for (int i = 0; i < drivers.Count; i++)
                {
                    if (drivers[i] != null && drivers[i].IsAssignedToVehicle) return true;
                }
                return false;
            }
            if (_currentStep == 2)
            {
                if (DeliveryManager.Instance == null) return false;
                int done = DeliveryManager.Instance.CompletedDeliveriesCount;
                return (_baselineDeliveries >= 0 && done > _baselineDeliveries) || done >= 3;
            }
            if (_currentStep == 3)
            {
                if (BuildingConstructionManager.Instance != null)
                {
                    if (BuildingConstructionManager.Instance.IsUpgrading(WorldBuildingKind.Depot)
                        || BuildingConstructionManager.Instance.IsUpgrading(WorldBuildingKind.CityHQ)
                        || BuildingConstructionManager.Instance.IsUpgrading(WorldBuildingKind.CarWash)
                        || BuildingConstructionManager.Instance.IsUpgrading(WorldBuildingKind.Workshop))
                        return true;
                }
                bool fleetUp = FleetManager.Instance != null && FleetManager.Instance.FleetLevel >= 2;
                bool whUp = WarehouseManager.Instance != null && WarehouseManager.Instance.WarehouseLevel >= 2;
                return fleetUp || whUp;
            }
            return false;
        }

        private void RefreshCardVisual()
        {
            if (_stepText != null && _currentStep < StepTitles.Length)
                _stepText.text = StepTitles[_currentStep];
            if (_fillImg != null)
            {
                float ratio = Mathf.Clamp01((_currentStep + 1f) / StepTitles.Length);
                _fillImg.rectTransform.anchorMax = new Vector2(ratio, 1f);
            }
        }

        private IEnumerator ShowCompletedAndFinish()
        {
            _completedBannerShown = true;
            AudioManager.Instance?.PlayLevelUp();
            if (_stepText != null) _stepText.text = "Harika! Başlangıç rehberi tamamlandı";
            if (_fillImg != null) _fillImg.rectTransform.anchorMax = new Vector2(1f, 1f);

            PlayerPrefs.SetInt(PrefDoneKey, 1);
            PlayerPrefs.Save();

            yield return new WaitForSeconds(2.6f);
            if (_cardGo != null) Destroy(_cardGo);
            Destroy(gameObject);
        }

        private void DismissPermanently()
        {
            AudioManager.Instance?.PlayUIClick();
            PlayerPrefs.SetInt(PrefDoneKey, 1);
            PlayerPrefs.Save();
            if (_cardGo != null) Destroy(_cardGo);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}
