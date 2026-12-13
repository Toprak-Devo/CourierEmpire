using UnityEngine;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Tum UI bilesenleri icin tek merkezden yuksek cozunurluklu, anti-aliased 9-Slice Sprite seti.
    /// Yumusak golgeler ve ince kenarliklar dogrudan 9-Slice dokusuna gomulu oldugu icin mobil performansi korur.
    /// </summary>
    public static class UISpriteKit
    {
        private static Sprite _sheetTopRounded;
        private static Sprite _cardSoft;
        private static Sprite _cardFlat;
        private static Sprite _buttonTactile;
        private static Sprite _pillCapsule;
        private static Sprite _circle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _sheetTopRounded = null;
            _cardSoft = null;
            _cardFlat = null;
            _buttonTactile = null;
            _pillCapsule = null;
            _circle = null;
        }

        public static Sprite Sheet => _sheetTopRounded != null ? _sheetTopRounded : (_sheetTopRounded = CreateRoundedRectSprite("UI_Sheet", 160, 160, 36, 36, 12, 12, borderPx: 2f, shadowBottomPx: 6f, lipPx: 0f));
        public static Sprite Card => _cardSoft != null ? _cardSoft : (_cardSoft = CreateRoundedRectSprite("UI_Card", 128, 128, 24, 24, 24, 24, borderPx: 2f, shadowBottomPx: 7f, lipPx: 0f));
        public static Sprite CardFlat => _cardFlat != null ? _cardFlat : (_cardFlat = CreateRoundedRectSprite("UI_CardFlat", 96, 96, 20, 20, 20, 20, borderPx: 1.5f, shadowBottomPx: 0f, lipPx: 0f));
        public static Sprite Button => _buttonTactile != null ? _buttonTactile : (_buttonTactile = CreateRoundedRectSprite("UI_Button", 128, 128, 22, 22, 22, 22, borderPx: 0f, shadowBottomPx: 4f, lipPx: 7f));
        public static Sprite Pill => _pillCapsule != null ? _pillCapsule : (_pillCapsule = CreateRoundedRectSprite("UI_Pill", 128, 64, 30, 30, 30, 30, borderPx: 1.5f, shadowBottomPx: 4f, lipPx: 0f));
        public static Sprite Circle => _circle != null ? _circle : (_circle = CreateCircleSprite("UI_Circle", 96));

        private static Sprite CreateRoundedRectSprite(
            string name,
            int w,
            int h,
            float rTL,
            float rTR,
            float rBL,
            float rBR,
            float borderPx,
            float shadowBottomPx,
            float lipPx)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[w * h];
            float padX = 4f;
            float padTop = 3f;
            float padBottom = 3f + shadowBottomPx;

            float left = padX;
            float right = w - 1f - padX;
            float bottom = padBottom;
            float top = h - 1f - padTop;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float distMain = SignedDistRoundedBox(x, y, left, bottom, right, top, rTL, rTR, rBL, rBR);
                    float mainAlpha = Mathf.Clamp01(0.5f - distMain);

                    Color col = new Color(1f, 1f, 1f, 0f);

                    // Yumusak alt golge (kart/panel derinligi)
                    if (shadowBottomPx > 0.1f && mainAlpha < 1f)
                    {
                        float distShadow = SignedDistRoundedBox(x, y, left + 1f, bottom - shadowBottomPx * 0.65f, right - 1f, top - 2f, rTL, rTR, rBL, rBR);
                        float shadowAlpha = Mathf.Clamp01(1f - Mathf.Max(0f, distShadow) / (shadowBottomPx + 2f));
                        shadowAlpha = shadowAlpha * shadowAlpha * 0.16f;
                        col = new Color(0.08f, 0.12f, 0.22f, shadowAlpha);
                    }

                    if (mainAlpha > 0.001f)
                    {
                        float shade = 1f;

                        // Dokunsal 3D buton alt dudagi (toy city hissi)
                        if (lipPx > 0.1f && (y - bottom) < lipPx)
                        {
                            float lipT = Mathf.Clamp01((y - bottom) / lipPx);
                            shade = Mathf.Lerp(0.80f, 1.0f, lipT);
                        }
                        // Ust hafif parlama kenari
                        else if (lipPx > 0.1f && (top - y) < 4f)
                        {
                            shade = 1.04f;
                        }

                        // Ince kenarlik (kart/panel ayrimi)
                        if (borderPx > 0.1f && distMain > -borderPx)
                        {
                            shade *= 0.90f;
                        }

                        Color body = new Color(Mathf.Min(1f, shade), Mathf.Min(1f, shade), Mathf.Min(1f, shade), mainAlpha);
                        col = AlphaBlend(body, col);
                    }

                    pixels[y * w + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);

            float borderL = Mathf.Max(rTL, rBL) + padX + 2f;
            float borderR = Mathf.Max(rTR, rBR) + padX + 2f;
            float borderB = Mathf.Max(rBL, rBR) + padBottom + lipPx + 2f;
            float borderT = Mathf.Max(rTL, rTR) + padTop + 2f;
            borderL = Mathf.Min(borderL, w * 0.45f);
            borderR = Mathf.Min(borderR, w * 0.45f);
            borderB = Mathf.Min(borderB, h * 0.45f);
            borderT = Mathf.Min(borderT, h * 0.45f);

            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(borderL, borderB, borderR, borderT));
        }

        private static Sprite CreateCircleSprite(string name, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float c = (size - 1) * 0.5f;
            float radius = size * 0.45f;

            for (int y = 0; y < size; y++)
            {
                float dy = y - c;
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((radius - d) * 0.9f + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static float SignedDistRoundedBox(float px, float py, float left, float bottom, float right, float top, float rTL, float rTR, float rBL, float rBR)
        {
            float cx = (left + right) * 0.5f;
            float cy = (bottom + top) * 0.5f;
            float hx = (right - left) * 0.5f;
            float hy = (top - bottom) * 0.5f;

            float x = px - cx;
            float y = py - cy;

            float r;
            if (x >= 0f && y >= 0f) r = rTR;
            else if (x < 0f && y >= 0f) r = rTL;
            else if (x < 0f && y < 0f) r = rBL;
            else r = rBR;

            float qx = Mathf.Abs(x) - hx + r;
            float qy = Mathf.Abs(y) - hy + r;
            float outDist = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inDist = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outDist + inDist - r;
        }

        private static Color AlphaBlend(Color fg, Color bg)
        {
            float outA = fg.a + bg.a * (1f - fg.a);
            if (outA <= 0.0001f) return Color.clear;
            return new Color(
                (fg.r * fg.a + bg.r * bg.a * (1f - fg.a)) / outA,
                (fg.g * fg.a + bg.g * bg.a * (1f - fg.a)) / outA,
                (fg.b * fg.a + bg.b * bg.a * (1f - fg.a)) / outA,
                outA);
        }
    }
}
