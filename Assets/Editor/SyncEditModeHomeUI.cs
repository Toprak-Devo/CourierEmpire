using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// Play modunda TopBarModernizer / UIManager tarafindan olusturulan modern UI gorunumunu
    /// Edit Mode (Play oncesi Game ekrani) sahnesine (02_Game.unity) kalici sprite asset'leri ile uygular.
    /// Oyun mantigina, buton event'lerine ve veri baglantilarina dokunmaz.
    /// </summary>
    public static class SyncEditModeHomeUI
    {
        private const string AssetDir = "Assets/Art/UI/HomeModern";
        private const string PillPath = AssetDir + "/ui_pill_9slice.png";
        private const string RoundedPath = AssetDir + "/ui_rounded_rect_9slice.png";
        private const string CirclePath = AssetDir + "/ui_circle.png";
        private const string VigTopPath = AssetDir + "/ui_vignette_top.png";
        private const string VigBotPath = AssetDir + "/ui_vignette_bottom.png";

        private static readonly Color ColPillBlue = new Color(0.086f, 0.173f, 0.298f, 0.90f);      // #162C4C
        private static readonly Color ColSubPillSlate = new Color(0.118f, 0.200f, 0.290f, 0.88f);  // #1E334A
        private static readonly Color ColActionBlue = new Color(0.051f, 0.278f, 0.631f, 0.98f);    // #0D47A1
        private static readonly Color ColXpCyan = new Color(0.376f, 0.757f, 0.898f, 1f);           // #60C1E5
        private static readonly Color ColAddGreen = new Color(0.145f, 0.729f, 0.435f, 1f);         // #25BA6F
        private static readonly Color ColTrackDark = new Color(0.045f, 0.075f, 0.130f, 0.95f);
        private static readonly Color ColBadgeRed = new Color(0.900f, 0.220f, 0.240f, 1f);
        private static readonly Color ColOutlineCyan = new Color(0.65f, 0.85f, 0.96f, 0.24f);
        private static readonly Color ColNavActive = new Color(0.027f, 0.231f, 0.298f, 1f);        // #073B4C
        private static readonly Color ColNavInactiveBg = new Color(1f, 1f, 1f, 0f);
        private static readonly Color ColNavActiveText = new Color(1.000f, 1.000f, 0.941f, 1f);    // #FFFFF0
        private static readonly Color ColNavInactiveText = new Color(0.92f, 0.95f, 0.98f, 0.56f);

        [MenuItem("Courier Empire/Sync Edit Mode Home UI")]
        public static void Apply()
        {
            EnsureUiSprites();

            Sprite pillSpr = AssetDatabase.LoadAssetAtPath<Sprite>(PillPath);
            Sprite roundedSpr = AssetDatabase.LoadAssetAtPath<Sprite>(RoundedPath);
            Sprite circleSpr = AssetDatabase.LoadAssetAtPath<Sprite>(CirclePath);
            Sprite vigTopSpr = AssetDatabase.LoadAssetAtPath<Sprite>(VigTopPath);
            Sprite vigBotSpr = AssetDatabase.LoadAssetAtPath<Sprite>(VigBotPath);

            GameObject mainUi = GameObject.Find("--- MAIN_GAME_UI ---");
            if (mainUi == null)
            {
                Debug.LogError("[SyncEditModeHomeUI] '--- MAIN_GAME_UI ---' bulunamadi.");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Sync Edit Mode Home UI");

            int updatedCount = 0;

            // 1. Ust ve alt kenar vignette gradient katmanlari (en arka UI katmaninda, raycastTarget = false)
            EnsureVignette(mainUi.transform, "Home_Edge_Vignette_Top", vigTopSpr,
                new Vector2(0f, 0.72f), new Vector2(1f, 1f));
            EnsureVignette(mainUi.transform, "Home_Edge_Vignette_Bottom", vigBotSpr,
                new Vector2(0f, 0f), new Vector2(1f, 0.22f));
            updatedCount += 2;

            // 2. Top_HUD_Unified: tamamen seffaf arka plan, yuzen yuvarlatilmis pill'ler
            Transform top = mainUi.transform.Find("Top_HUD_Unified");
            if (top != null)
            {
                Image topImg = top.GetComponent<Image>();
                if (topImg != null)
                {
                    Undo.RecordObject(topImg, "Transparent Top HUD");
                    topImg.sprite = null;
                    topImg.type = Image.Type.Simple;
                    topImg.color = new Color(0f, 0f, 0f, 0f);
                    topImg.raycastTarget = false;
                    EditorUtility.SetDirty(topImg);
                    updatedCount++;
                }

                Shadow topShadow = top.GetComponent<Shadow>();
                if (topShadow != null) Undo.DestroyObjectImmediate(topShadow);

                Transform hairline = top.Find("BottomHairline");
                if (hairline != null)
                {
                    Undo.DestroyObjectImmediate(hairline.gameObject);
                    updatedCount++;
                }

                // Avatar cercevesi
                Transform avatarFrame = top.Find("ProfileAvatar_Frame");
                if (avatarFrame != null)
                {
                    StyleSliced(avatarFrame.gameObject, roundedSpr, 1f, null);
                    EnsureShadow(avatarFrame.gameObject, -2f);
                    Transform lvlBadge = avatarFrame.Find("LevelBadge");
                    if (lvlBadge != null) StyleSliced(lvlBadge.gameObject, roundedSpr, 1f, null);
                    updatedCount++;
                }

                // Sirket adi kontrast (yaya gecidi uzerinde net okunabilirlik)
                Transform playerNameTr = top.Find("Txt_PlayerName");
                if (playerNameTr != null)
                {
                    EnsureOutline(playerNameTr.gameObject, new Color(0.02f, 0.05f, 0.12f, 0.85f));
                    EnsureShadow(playerNameTr.gameObject, -2f);
                    updatedCount++;
                }

                // XP Bar
                Transform xpBar = top.Find("XP_Bar");
                if (xpBar != null)
                {
                    StyleSliced(xpBar.gameObject, pillSpr, 1f, ColTrackDark);
                    Transform fill = xpBar.Find("Fill Area/Fill");
                    if (fill != null) StyleSliced(fill.gameObject, pillSpr, 1f, ColXpCyan);
                    updatedCount++;
                }

                // Sag ust hizli aksiyon butonu
                Transform quickBtn = top.Find("Btn_QuickContracts");
                if (quickBtn == null) quickBtn = top.Find("Btn_QuickMarket");
                if (quickBtn != null)
                {
                    StyleSliced(quickBtn.gameObject, roundedSpr, 1.5f, ColActionBlue);
                    EnsureOutline(quickBtn.gameObject, new Color(0.55f, 0.78f, 1f, 0.35f));
                    EnsureShadow(quickBtn.gameObject, -2.5f);

                    Transform badge = quickBtn.Find("Badge");
                    if (badge != null)
                    {
                        Image bImg = badge.GetComponent<Image>();
                        if (bImg != null)
                        {
                            Undo.RecordObject(bImg, "Circular Badge");
                            bImg.sprite = circleSpr;
                            bImg.type = Image.Type.Simple;
                            bImg.color = ColBadgeRed;
                            bImg.raycastTarget = false;
                            EditorUtility.SetDirty(bImg);
                        }
                        EnsureOutline(badge.gameObject, new Color(1f, 1f, 1f, 0.75f));
                    }
                    updatedCount++;
                }

                // Para & Elmas kapsulleri (daraltilmis, belirgin altin ve turkuaz renkler)
                updatedCount += StyleResourcePill(
                    top.Find("Pill_Money"), pillSpr, "Btn_AddMoney", "Txt_Money",
                    0.09f, 0.47f,
                    new Color(0.086f, 0.165f, 0.260f, 0.93f),
                    new Color(1.000f, 0.800f, 0.200f, 0.58f),
                    new Color(1.000f, 0.780f, 0.080f, 1.00f),
                    new Color(1.000f, 0.880f, 0.400f, 1.00f));
                updatedCount += StyleResourcePill(
                    top.Find("Pill_Gems"), pillSpr, "Btn_AddGems", "Txt_Gems",
                    0.53f, 0.91f,
                    new Color(0.065f, 0.175f, 0.310f, 0.93f),
                    new Color(0.180f, 0.840f, 1.000f, 0.62f),
                    new Color(0.000f, 0.760f, 1.000f, 1.00f),
                    new Color(0.400f, 0.910f, 1.000f, 1.00f));

                // Alt KPI kapsulleri
                updatedCount += StyleSubPill(top.Find("Pill_Reputation"), pillSpr, "Txt_Rep", "60.0%");
                updatedCount += StyleSubPill(top.Find("Pill_Satisfaction"), pillSpr, "Txt_Sat", "68.0%");
                updatedCount += StyleSubPill(top.Find("Badge_NextReward"), pillSpr, null, null);
            }

            // 3. Bottom_Nav: aktif sekme (Ana Sayfa) vurgulu, pasif sekmeler yumusak opaklikta
            Transform bottomNav = mainUi.transform.Find("Bottom_Nav");
            if (bottomNav != null)
            {
                for (int i = 0; i < bottomNav.childCount; i++)
                {
                    Transform tab = bottomNav.GetChild(i);
                    bool active = (i == 0);
                    Undo.RecordObject(tab, "Nav Tab Scale");
                    tab.localScale = active ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;

                    Image tabImg = tab.GetComponent<Image>();
                    if (tabImg != null)
                    {
                        Undo.RecordObject(tabImg, "Nav Tab Bg");
                        tabImg.color = active ? ColNavActive : ColNavInactiveBg;
                        EditorUtility.SetDirty(tabImg);
                    }

                    Transform hlTr = tab.Find("NavActiveHighlight");
                    if (hlTr == null && active)
                    {
                        GameObject hlGo = new GameObject("NavActiveHighlight", typeof(RectTransform), typeof(Image));
                        Undo.RegisterCreatedObjectUndo(hlGo, "Create NavActiveHighlight");
                        hlGo.transform.SetParent(tab, false);
                        RectTransform hlRt = hlGo.GetComponent<RectTransform>();
                        hlRt.anchorMin = new Vector2(0.14f, 0.92f);
                        hlRt.anchorMax = new Vector2(0.86f, 1.0f);
                        hlRt.offsetMin = Vector2.zero;
                        hlRt.offsetMax = Vector2.zero;
                        Image hlImg = hlGo.GetComponent<Image>();
                        hlImg.color = ColXpCyan;
                        hlImg.raycastTarget = false;
                        hlTr = hlGo.transform;
                    }
                    if (hlTr != null)
                    {
                        Undo.RecordObject(hlTr.gameObject, "Toggle NavActiveHighlight");
                        hlTr.gameObject.SetActive(active);
                    }

                    Transform icon = tab.Find("Icon");
                    if (icon != null)
                    {
                        Image icImg = icon.GetComponent<Image>();
                        if (icImg != null)
                        {
                            Undo.RecordObject(icImg, "Nav Icon Color");
                            icImg.color = active ? ColNavActiveText : ColNavInactiveText;
                            EditorUtility.SetDirty(icImg);
                        }
                    }

                    Transform label = tab.Find("Label");
                    if (label != null)
                    {
                        Text txt = label.GetComponent<Text>();
                        if (txt != null)
                        {
                            Undo.RecordObject(txt, "Nav Label Color");
                            txt.color = active ? ColNavActiveText : ColNavInactiveText;
                            EditorUtility.SetDirty(txt);
                        }
                    }
                    updatedCount++;
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[SyncEditModeHomeUI] Tamamlandi. Guncellenen oge sayisi: " + updatedCount + ", sahne kaydedildi: " + scene.path);
        }

        private static int StyleResourcePill(
            Transform pill, Sprite pillSpr, string plusBtnName, string valueTextName,
            float xMin, float xMax, Color bgCol, Color borderCol, Color chipCol, Color textCol)
        {
            if (pill == null) return 0;
            RectTransform rt = pill.GetComponent<RectTransform>();
            if (rt != null)
            {
                Undo.RecordObject(rt, "Narrow Resource Pill " + pill.name);
                rt.anchorMin = new Vector2(xMin, rt.anchorMin.y);
                rt.anchorMax = new Vector2(xMax, rt.anchorMax.y);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                EditorUtility.SetDirty(rt);
            }

            StyleSliced(pill.gameObject, pillSpr, 1f, bgCol);
            EnsureOutline(pill.gameObject, borderCol);
            EnsureShadow(pill.gameObject, -2f);

            Transform chip = pill.Find("IconChip");
            if (chip != null)
            {
                RectTransform cRt = chip.GetComponent<RectTransform>();
                if (cRt != null)
                {
                    Undo.RecordObject(cRt, "Resize IconChip");
                    cRt.anchorMin = new Vector2(0.030f, 0.14f);
                    cRt.anchorMax = new Vector2(0.220f, 0.86f);
                    cRt.offsetMin = Vector2.zero;
                    cRt.offsetMax = Vector2.zero;
                }
                StyleSliced(chip.gameObject, pillSpr, 1f, chipCol);
            }

            Transform valTr = pill.Find(valueTextName);
            if (valTr != null)
            {
                RectTransform vRt = valTr.GetComponent<RectTransform>();
                if (vRt != null)
                {
                    Undo.RecordObject(vRt, "Resize Value Text");
                    vRt.anchorMin = new Vector2(0.23f, 0.08f);
                    vRt.anchorMax = new Vector2(0.77f, 0.92f);
                    vRt.offsetMin = Vector2.zero;
                    vRt.offsetMax = Vector2.zero;
                }
                Text vTxt = valTr.GetComponent<Text>();
                if (vTxt != null)
                {
                    Undo.RecordObject(vTxt, "Color Value Text");
                    vTxt.color = textCol;
                    vTxt.fontStyle = FontStyle.Bold;
                    EditorUtility.SetDirty(vTxt);
                }
                EnsureShadow(valTr.gameObject, -1.5f);
            }

            Transform plus = pill.Find(plusBtnName);
            if (plus != null)
            {
                RectTransform pRt = plus.GetComponent<RectTransform>();
                if (pRt != null)
                {
                    Undo.RecordObject(pRt, "Resize Plus Button");
                    pRt.anchorMin = new Vector2(0.79f, 0.12f);
                    pRt.anchorMax = new Vector2(0.97f, 0.88f);
                    pRt.offsetMin = Vector2.zero;
                    pRt.offsetMax = Vector2.zero;
                }
                StyleSliced(plus.gameObject, pillSpr, 1f, ColAddGreen);
                EnsureOutline(plus.gameObject, new Color(0.75f, 1f, 0.86f, 0.42f));
                EnsureShadow(plus.gameObject, -2f);

                Transform sheen = plus.Find("TopSheen");
                if (sheen == null)
                {
                    GameObject sGo = new GameObject("TopSheen", typeof(RectTransform), typeof(Image));
                    Undo.RegisterCreatedObjectUndo(sGo, "Create TopSheen");
                    sGo.transform.SetParent(plus, false);
                    sGo.transform.SetAsFirstSibling();
                    RectTransform sRt = sGo.GetComponent<RectTransform>();
                    sRt.anchorMin = new Vector2(0.10f, 0.54f);
                    sRt.anchorMax = new Vector2(0.90f, 0.90f);
                    sRt.offsetMin = Vector2.zero;
                    sRt.offsetMax = Vector2.zero;
                    Image sImg = sGo.GetComponent<Image>();
                    sImg.sprite = pillSpr;
                    sImg.type = Image.Type.Sliced;
                    sImg.pixelsPerUnitMultiplier = 1f;
                    sImg.color = new Color(1f, 1f, 1f, 0.24f);
                    sImg.raycastTarget = false;
                }
            }
            return 1;
        }

        private static int StyleSubPill(Transform pill, Sprite pillSpr, string previewTextChild, string previewText)
        {
            if (pill == null) return 0;
            StyleSliced(pill.gameObject, pillSpr, 1f, ColSubPillSlate);
            EnsureOutline(pill.gameObject, ColOutlineCyan);
            EnsureShadow(pill.gameObject, -2f);

            Transform chip = pill.Find("IconChip");
            if (chip != null) StyleSliced(chip.gameObject, pillSpr, 1f, null);

            if (!string.IsNullOrEmpty(previewTextChild) && !string.IsNullOrEmpty(previewText))
            {
                Transform txtTr = pill.Find(previewTextChild);
                if (txtTr != null)
                {
                    Text txt = txtTr.GetComponent<Text>();
                    if (txt != null)
                    {
                        Undo.RecordObject(txt, "Update Preview Text");
                        txt.text = previewText;
                        EditorUtility.SetDirty(txt);
                    }
                }
            }
            return 1;
        }

        private static void EnsureVignette(Transform parent, string name, Sprite spr, Vector2 aMin, Vector2 aMax)
        {
            Transform tr = parent.Find(name);
            GameObject go;
            if (tr == null)
            {
                go = new GameObject(name, typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(go, "Create " + name);
                go.transform.SetParent(parent, false);
            }
            else
            {
                go = tr.gameObject;
            }
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = go.GetComponent<Image>();
            img.sprite = spr;
            img.type = Image.Type.Simple;
            img.color = Color.white;
            img.raycastTarget = false;
            go.transform.SetAsFirstSibling();
            EditorUtility.SetDirty(img);
        }

        private static void StyleSliced(GameObject go, Sprite spr, float ppuMult, Color? colorOverride)
        {
            Image img = go.GetComponent<Image>();
            if (img == null) return;
            Undo.RecordObject(img, "Style Image " + go.name);
            if (spr != null) img.sprite = spr;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMult;
            if (colorOverride.HasValue) img.color = colorOverride.Value;
            EditorUtility.SetDirty(img);
        }

        private static void EnsureOutline(GameObject go, Color color)
        {
            Outline ol = go.GetComponent<Outline>();
            if (ol == null) ol = Undo.AddComponent<Outline>(go);
            else Undo.RecordObject(ol, "Update Outline");
            ol.effectColor = color;
            ol.effectDistance = new Vector2(1f, -1f);
            EditorUtility.SetDirty(ol);
        }

        private static void EnsureShadow(GameObject go, float yOffset)
        {
            Shadow sh = go.GetComponent<Shadow>();
            if (sh == null) sh = Undo.AddComponent<Shadow>(go);
            else Undo.RecordObject(sh, "Update Shadow");
            sh.effectColor = new Color(0.02f, 0.05f, 0.12f, 0.40f);
            sh.effectDistance = new Vector2(0f, yOffset);
            EditorUtility.SetDirty(sh);
        }

        private static void EnsureUiSprites()
        {
            if (!Directory.Exists(AssetDir))
                Directory.CreateDirectory(AssetDir);

            bool createdAny = false;
            createdAny |= WriteRoundedPng(PillPath, 64, 64, 30);
            createdAny |= WriteRoundedPng(RoundedPath, 64, 64, 18);
            createdAny |= WriteCirclePng(CirclePath, 64);
            createdAny |= WriteVignettePng(VigTopPath, 4, 64, true);
            createdAny |= WriteVignettePng(VigBotPath, 4, 64, false);

            if (createdAny) AssetDatabase.Refresh();

            ConfigureSpriteImporter(PillPath, new Vector4(30, 30, 30, 30));
            ConfigureSpriteImporter(RoundedPath, new Vector4(18, 18, 18, 18));
            ConfigureSpriteImporter(CirclePath, Vector4.zero);
            ConfigureSpriteImporter(VigTopPath, Vector4.zero);
            ConfigureSpriteImporter(VigBotPath, Vector4.zero);
        }

        private static bool WriteRoundedPng(string path, int w, int h, int radius)
        {
            if (File.Exists(path)) return false;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float r = Mathf.Min(radius, Mathf.Min(w, h) * 0.48f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(r - x, x - (w - 1 - r)));
                    float dy = Mathf.Max(0f, Mathf.Max(r - y, y - (h - 1 - r)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return true;
        }

        private static bool WriteCirclePng(string path, int size)
        {
            if (File.Exists(path)) return false;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float c = (size - 1) * 0.5f;
            float r = c - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    float alpha = Mathf.Clamp01(r - dist + 0.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return true;
        }

        private static bool WriteVignettePng(string path, int w, int h, bool isTopDown)
        {
            if (File.Exists(path)) return false;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float maxAlpha = isTopDown ? 0.42f : 0.46f;
            for (int y = 0; y < h; y++)
            {
                float t = y / (float)(h - 1);
                float a = isTopDown ? Mathf.Pow(t, 1.6f) * maxAlpha : Mathf.Pow(1f - t, 1.6f) * maxAlpha;
                Color col = new Color(0.02f, 0.05f, 0.10f, a);
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, col);
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return true;
        }

        private static void ConfigureSpriteImporter(string path, Vector4 border)
        {
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return;
            bool changed = false;
            if (imp.textureType != TextureImporterType.Sprite)
            {
                imp.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (imp.spriteImportMode != SpriteImportMode.Single)
            {
                imp.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (imp.spriteBorder != border)
            {
                imp.spriteBorder = border;
                changed = true;
            }
            if (imp.wrapMode != TextureWrapMode.Clamp)
            {
                imp.wrapMode = TextureWrapMode.Clamp;
                changed = true;
            }
            if (!imp.alphaIsTransparency)
            {
                imp.alphaIsTransparency = true;
                changed = true;
            }
            if (imp.mipmapEnabled)
            {
                imp.mipmapEnabled = false;
                changed = true;
            }
            if (changed) imp.SaveAndReimport();
        }
    }
}
