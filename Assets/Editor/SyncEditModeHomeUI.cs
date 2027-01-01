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

        private static readonly Color ColGlassNavy = new Color(0.055f, 0.114f, 0.196f, 0.95f);     // tok koyu lacivert
        private static readonly Color ColSubPillSlate = new Color(0.055f, 0.114f, 0.196f, 0.94f);  // uyumlu alt pill
        private static readonly Color ColActionBlue = new Color(0.051f, 0.278f, 0.631f, 0.98f);    // #0D47A1
        private static readonly Color ColXpCyan = new Color(0.180f, 0.780f, 0.980f, 1f);           // parlak cyan-blue
        private static readonly Color ColAddGreen = new Color(0.063f, 0.725f, 0.506f, 1f);         // zumrut yesili #10B981
        private static readonly Color ColTrackDark = new Color(0.028f, 0.060f, 0.118f, 0.94f);
        private static readonly Color ColBadgeRed = new Color(0.900f, 0.220f, 0.240f, 1f);
        private static readonly Color ColOutlineCyan = new Color(0.450f, 0.820f, 0.960f, 0.34f);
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

                // Avatar cercevesi (koyu lacivert #14283B + ince parlak cerceve + ortalanmis SV rozeti)
                Transform avatarFrame = top.Find("ProfileAvatar_Frame");
                if (avatarFrame != null)
                {
                    StyleSliced(avatarFrame.gameObject, roundedSpr, 1f, new Color(0.078f, 0.157f, 0.231f, 0.98f));
                    EnsureOutlineColor(avatarFrame.gameObject, new Color(0.376f, 0.757f, 0.898f, 0.68f), new Vector2(1.4f, -1.4f));
                    EnsureShadow(avatarFrame.gameObject, -3f);
                    Transform lvlBadge = avatarFrame.Find("LevelBadge");
                    if (lvlBadge != null)
                    {
                        RectTransform lRt = lvlBadge.GetComponent<RectTransform>();
                        if (lRt != null)
                        {
                            Undo.RecordObject(lRt, "Center LevelBadge");
                            lRt.anchorMin = new Vector2(0.12f, -0.14f);
                            lRt.anchorMax = new Vector2(0.88f, 0.24f);
                            lRt.offsetMin = Vector2.zero;
                            lRt.offsetMax = Vector2.zero;
                        }
                        StyleSliced(lvlBadge.gameObject, pillSpr, 1f, null);
                    }
                    updatedCount++;
                }

                // Sirket adi koyu yari saydam kapsul rozet icinde (#0E1F2F, %88 alfa, #4A7491 border)
                Transform playerNameTr = top.Find("Txt_PlayerName");
                if (playerNameTr != null)
                {
                    Transform namePillTr = top.Find("PlayerName_Pill");
                    if (namePillTr == null)
                    {
                        GameObject npGo = new GameObject("PlayerName_Pill", typeof(RectTransform), typeof(Image));
                        Undo.RegisterCreatedObjectUndo(npGo, "Create PlayerName_Pill");
                        npGo.transform.SetParent(top, false);
                        RectTransform npRt = npGo.GetComponent<RectTransform>();
                        npRt.anchorMin = new Vector2(0.168f, 0.838f);
                        npRt.anchorMax = new Vector2(0.600f, 0.962f);
                        npRt.offsetMin = Vector2.zero;
                        npRt.offsetMax = Vector2.zero;
                        Image npImg = npGo.GetComponent<Image>();
                        npImg.sprite = pillSpr;
                        npImg.type = Image.Type.Sliced;
                        npImg.pixelsPerUnitMultiplier = 1f;
                        npImg.color = new Color(0.055f, 0.122f, 0.184f, 0.88f);
                        npImg.raycastTarget = false;
                        EnsureOutlineColor(npGo, new Color(0.290f, 0.455f, 0.569f, 0.65f), new Vector2(1.1f, -1.1f));
                        EnsureShadow(npGo, -2f);
                        namePillTr = npGo.transform;
                    }
                    playerNameTr.SetParent(namePillTr, false);
                    RectTransform pnRt = playerNameTr.GetComponent<RectTransform>();
                    if (pnRt != null)
                    {
                        pnRt.anchorMin = new Vector2(0.06f, 0.06f);
                        pnRt.anchorMax = new Vector2(0.94f, 0.94f);
                        pnRt.offsetMin = Vector2.zero;
                        pnRt.offsetMax = Vector2.zero;
                    }
                    Text pTxt = playerNameTr.GetComponent<Text>();
                    if (pTxt != null)
                    {
                        pTxt.color = Color.white;
                        pTxt.alignment = TextAnchor.MiddleCenter;
                        pTxt.fontStyle = FontStyle.Bold;
                        pTxt.resizeTextMinSize = 15;
                        pTxt.resizeTextMaxSize = 20;
                    }
                    updatedCount++;
                }

                // XP Bar (tam genis + parlak cyan fill + ust parlaklik)
                Transform xpBar = top.Find("XP_Bar");
                if (xpBar != null)
                {
                    RectTransform xpRt = xpBar.GetComponent<RectTransform>();
                    if (xpRt != null)
                    {
                        Undo.RecordObject(xpRt, "Widen XP Bar");
                        xpRt.anchorMin = new Vector2(0.168f, 0.672f);
                        xpRt.anchorMax = new Vector2(0.978f, 0.822f);
                        xpRt.offsetMin = Vector2.zero;
                        xpRt.offsetMax = Vector2.zero;
                    }
                    StyleSliced(xpBar.gameObject, pillSpr, 1f, ColTrackDark);
                    EnsureOutline(xpBar.gameObject, ColOutlineCyan);
                    EnsureShadow(xpBar.gameObject, -2f);
                    Transform fill = xpBar.Find("Fill Area/Fill");
                    if (fill != null) StyleSliced(fill.gameObject, pillSpr, 1f, ColXpCyan);
                    updatedCount++;
                }

                // Sag ust hizli market butonunu kaldir (sepet ikonu artik Elmas kapsulu icinde)
                Transform quickBtn = top.Find("Btn_QuickContracts");
                if (quickBtn == null) quickBtn = top.Find("Btn_QuickMarket");
                if (quickBtn != null)
                {
                    Undo.RecordObject(quickBtn.gameObject, "Hide Quick Market Button");
                    quickBtn.gameObject.SetActive(false);
                    updatedCount++;
                }

                // Para & Elmas kapsulleri (cam efektli, daraltilmis, Elmas icinde market sepet ikonu)
                updatedCount += StyleResourcePill(
                    top.Find("Pill_Money"), pillSpr, "Btn_AddMoney", "Txt_Money",
                    0.09f, 0.47f,
                    ColGlassNavy,
                    new Color(1.000f, 0.800f, 0.220f, 0.58f),
                    new Color(1.000f, 0.780f, 0.080f, 1.00f),
                    new Color(1.000f, 0.880f, 0.400f, 1.00f),
                    "plus");
                updatedCount += StyleResourcePill(
                    top.Find("Pill_Gems"), pillSpr, "Btn_AddGems", "Txt_Gems",
                    0.53f, 0.91f,
                    ColGlassNavy,
                    new Color(0.200f, 0.840f, 1.000f, 0.62f),
                    new Color(0.000f, 0.760f, 1.000f, 1.00f),
                    new Color(0.400f, 0.910f, 1.000f, 1.00f),
                    "cart");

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
            float xMin, float xMax, Color bgCol, Color borderCol, Color chipCol, Color textCol, string actionIconKey)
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
                    vTxt.resizeTextMinSize = 15;
                    vTxt.resizeTextMaxSize = 22;
                    EditorUtility.SetDirty(vTxt);
                }
                EnsureOutlineColor(valTr.gameObject, new Color(textCol.r, textCol.g, textCol.b, 0.55f), new Vector2(0.65f, -0.65f));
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
                    sImg.color = new Color(1f, 1f, 1f, 0.28f);
                    sImg.raycastTarget = false;
                }

                // Ikonu guncelle (Elmas icinde 'cart', Para icinde 'plus')
                Sprite iconSpr = Resources.Load<Sprite>("UI/KenneyIcons/" + actionIconKey);
                if (iconSpr != null)
                {
                    Transform icoTr = plus.Find("PlusIco");
                    if (icoTr == null) icoTr = plus.Find("ActionIco");
                    if (icoTr != null)
                    {
                        Image icoImg = icoTr.GetComponent<Image>();
                        if (icoImg != null)
                        {
                            Undo.RecordObject(icoImg, "Update Action Icon " + actionIconKey);
                            icoImg.sprite = iconSpr;
                            icoImg.color = Color.white;
                            EditorUtility.SetDirty(icoImg);
                        }
                    }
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

        private static void EnsureOutlineColor(GameObject go, Color color, Vector2 distance)
        {
            Outline ol = go.GetComponent<Outline>();
            if (ol == null) ol = Undo.AddComponent<Outline>(go);
            else Undo.RecordObject(ol, "Update Outline");
            ol.effectColor = color;
            ol.effectDistance = distance;
            EditorUtility.SetDirty(ol);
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
