using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.UI;

namespace CourierEmpire.World
{
    /// <summary>
    /// 3D sehirde Ana Depo ve Oto Yikama binalarinin uzerinde sade, tiklanabilir dunya tabelasi gosterir.
    /// Tiklandiginda ilgili menuyu (Depolar veya Yikama) acar; UI uzerindeki tiklamalari engellemez.
    /// </summary>
    public class WorldBuildingMarker : MonoBehaviour
    {
        private string _labelText;
        private Color _badgeColor;
        private GameTab _targetTab;
        private Transform _canvasTr;
        private Vector3 _baseLocalPos;
        private Camera _cam;

        public static WorldBuildingMarker Create(Transform parent, string name, Vector3 worldPos, string label, Color color, GameTab targetTab)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(4.5f, 2.2f, 4.5f);
            col.center = Vector3.zero;
            col.isTrigger = true;

            WorldBuildingMarker marker = go.AddComponent<WorldBuildingMarker>();
            marker.Setup(label, color, targetTab);
            return marker;
        }

        private void Setup(string label, Color color, GameTab targetTab)
        {
            _labelText = label;
            _badgeColor = color;
            _targetTab = targetTab;
            _baseLocalPos = transform.localPosition;
            _cam = Camera.main;

            GameObject canvasGo = new GameObject("MarkerCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localScale = Vector3.one * 0.018f;

            Canvas c = canvasGo.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 15;

            RectTransform crt = canvasGo.GetComponent<RectTransform>();
            crt.sizeDelta = new Vector2(260f, 68f);

            Image bg = canvasGo.AddComponent<Image>();
            bg.color = _badgeColor;
            bg.raycastTarget = false;

            GameObject txtGo = new GameObject("Lbl");
            txtGo.transform.SetParent(canvasGo.transform, false);
            Text txt = txtGo.AddComponent<Text>();
            txt.font = UIStyleHelper.DefaultFont;
            txt.text = _labelText;
            txt.fontSize = 30;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            UIStyleHelper.SetAnchors(txt.rectTransform, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.92f));

            _canvasTr = canvasGo.transform;
        }

        private void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            if (_cam != null && _canvasTr != null)
            {
                _canvasTr.forward = _cam.transform.forward;
                float bob = Mathf.Sin(Time.time * 2.2f + _baseLocalPos.x) * 0.16f;
                transform.localPosition = _baseLocalPos + new Vector3(0f, bob, 0f);
            }
        }

        private void OnMouseUpAsButton()
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            AudioManager.Instance?.PlayClick();
            UIManager.Instance?.SwitchTab(_targetTab);
        }
    }

    /// <summary>
    /// Simple Poly City aktif oldugunda Ana Depo (-18, -6) ve Oto Yikama (-6, -6) binalarinin
    /// uzerine tiklanabilir 3D tabelalari otomatik yerlestirir ve sivil trafigin sahnede
    /// olmamasina karsi guvenli yedek kurulum yapar.
    /// </summary>
    public class CityWorldEnhancer : MonoBehaviour
    {
        private void Start()
        {
            GameObject spRoot = GameObject.Find("SimplePoly_City_Root");
            if (spRoot == null) return;

            Transform markersRoot = spRoot.transform.Find("World_Building_Markers");
            if (markersRoot == null)
            {
                GameObject mGo = new GameObject("World_Building_Markers");
                mGo.transform.SetParent(spRoot.transform, false);
                markersRoot = mGo.transform;

                WorldBuildingMarker.Create(
                    markersRoot, "Marker_Depot", new Vector3(-18f, 5.4f, -6f),
                    "ANA DEPO", UIPalette.Primary, GameTab.Warehouses);

                WorldBuildingMarker.Create(
                    markersRoot, "Marker_CarWash", new Vector3(-6f, 4.8f, -6f),
                    "OTO YIKAMA", UIPalette.Info, GameTab.CarWash);
            }

            if (CityTrafficManager.Instance == null)
            {
                GameObject trafficGo = new GameObject("City_Traffic_Manager");
                trafficGo.transform.SetParent(spRoot.transform, false);
                trafficGo.AddComponent<CityTrafficManager>();
            }
        }
    }
}
