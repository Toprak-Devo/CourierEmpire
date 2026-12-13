using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Kurye teslimat adresinde beklerken uzerinde gosterilen dairesel 360 derece ilerleme animasyonu.
    /// Tum kuryeler tek bir paylasimli procedural Sprite kullanir (sifira yakin bellek/GC).
    /// </summary>
    public class CourierWaitRing : MonoBehaviour
    {
        private static Sprite _sharedDiscSprite;
        private static Sprite _sharedRingSprite;

        private GameObject _canvasRoot;
        private Image _fillRingImage;
        private Transform _cachedCamera;
        private bool _isVisible;

        private static readonly Color ColStart = new Color(0.08f, 0.84f, 0.90f, 1f);
        private static readonly Color ColEnd = new Color(0.20f, 0.88f, 0.44f, 1f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearStaticSprites()
        {
            _sharedDiscSprite = null;
            _sharedRingSprite = null;
        }

        public static CourierWaitRing AttachTo(Transform courierTransform, float heightOffset = 2.4f)
        {
            CourierWaitRing existing = courierTransform.GetComponent<CourierWaitRing>();
            if (existing != null) return existing;

            CourierWaitRing ring = courierTransform.gameObject.AddComponent<CourierWaitRing>();
            ring.BuildVisual(heightOffset);
            return ring;
        }

        private void BuildVisual(float heightOffset)
        {
            if (_canvasRoot != null) return;

            EnsureSharedSprites();

            _canvasRoot = new GameObject("WaitProgressRing_Canvas");
            _canvasRoot.transform.SetParent(transform, false);
            _canvasRoot.transform.localPosition = new Vector3(0f, heightOffset, 0f);
            _canvasRoot.transform.localScale = Vector3.one * 0.016f;

            Canvas canvas = _canvasRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 15;

            RectTransform rootRt = _canvasRoot.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(110f, 110f);

            // Arka koyu daire (kontrast icin)
            Image disc = CreateChildImage(_canvasRoot.transform, "Backdrop", _sharedDiscSprite, new Color(0.07f, 0.11f, 0.18f, 0.78f));
            StretchFull(disc.rectTransform);

            // Pasif halka izi
            Image track = CreateChildImage(_canvasRoot.transform, "Track", _sharedRingSprite, new Color(1f, 1f, 1f, 0.22f));
            StretchFull(track.rectTransform);

            // Aktif 360 derece dolan halka
            _fillRingImage = CreateChildImage(_canvasRoot.transform, "FillRing", _sharedRingSprite, ColStart);
            StretchFull(_fillRingImage.rectTransform);
            _fillRingImage.type = Image.Type.Filled;
            _fillRingImage.fillMethod = Image.FillMethod.Radial360;
            _fillRingImage.fillOrigin = (int)Image.Origin360.Top;
            _fillRingImage.fillClockwise = true;
            _fillRingImage.fillAmount = 0f;

            _canvasRoot.SetActive(false);
            _isVisible = false;
        }

        public void SetProgress(float normalizedProgress)
        {
            if (_canvasRoot == null) BuildVisual(2.4f);

            if (!_isVisible)
            {
                _isVisible = true;
                _canvasRoot.SetActive(true);
            }

            float p = Mathf.Clamp01(normalizedProgress);
            if (_fillRingImage != null)
            {
                _fillRingImage.fillAmount = p;
                _fillRingImage.color = Color.Lerp(ColStart, ColEnd, p);
            }

            // Hafif canli nabiz efekti
            float pulse = 1f + Mathf.Sin(p * Mathf.PI) * 0.10f;
            _canvasRoot.transform.localScale = Vector3.one * (0.016f * pulse);
        }

        public void Hide()
        {
            if (!_isVisible || _canvasRoot == null) return;
            _isVisible = false;
            _canvasRoot.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!_isVisible || _canvasRoot == null) return;

            if (_cachedCamera == null && Camera.main != null)
                _cachedCamera = Camera.main.transform;

            if (_cachedCamera != null)
            {
                _canvasRoot.transform.rotation = _cachedCamera.rotation;
            }
        }

        private static Image CreateChildImage(Transform parent, string name, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void EnsureSharedSprites()
        {
            if (_sharedRingSprite != null && _sharedDiscSprite != null) return;

            const int size = 128;
            float center = (size - 1) * 0.5f;
            float outerR = size * 0.46f;
            float innerR = size * 0.29f;
            float discR = size * 0.48f;

            Texture2D ringTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            ringTex.wrapMode = TextureWrapMode.Clamp;
            ringTex.filterMode = FilterMode.Bilinear;

            Texture2D discTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            discTex.wrapMode = TextureWrapMode.Clamp;
            discTex.filterMode = FilterMode.Bilinear;

            Color[] ringPixels = new Color[size * size];
            Color[] discPixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float dy = y - center;
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    int idx = y * size + x;

                    // Yumusak kenarli halka (anti-aliased)
                    float outerAlpha = Mathf.Clamp01((outerR - dist) * 0.8f + 0.5f);
                    float innerAlpha = Mathf.Clamp01((dist - innerR) * 0.8f + 0.5f);
                    ringPixels[idx] = new Color(1f, 1f, 1f, outerAlpha * innerAlpha);

                    // Yumusak kenarli arka daire
                    float discAlpha = Mathf.Clamp01((discR - dist) * 0.8f + 0.5f);
                    discPixels[idx] = new Color(1f, 1f, 1f, discAlpha);
                }
            }

            ringTex.SetPixels(ringPixels);
            ringTex.Apply(false, true);

            discTex.SetPixels(discPixels);
            discTex.Apply(false, true);

            _sharedRingSprite = Sprite.Create(ringTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _sharedDiscSprite = Sprite.Create(discTex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
