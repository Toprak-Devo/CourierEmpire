using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CourierEmpire.UI;
using CourierEmpire.World;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// 02_Game.unity icindeki Ust HUD (+ Ust-Sol Profil Fotografi), Kompakt Sol Cark,
    /// Buyutulmus 5'li Alt Bar (Ana Sayfa | Araclar | Soforler | Depolar | Yikama),
    /// Yari Seffaf Buzlu Cam Menuler, Bagimsiz Oto Yikama Paneli ve Vektor Carpi Butonlarini
    /// Edit Mode'da (kalici, Undo destekli) uygular.
    /// Otomatik calismaz ([InitializeOnLoad] yoktur); yalnizca Tools > Courier Empire menusuyle calisir.
    /// </summary>
    public static class ModernUISkinApplier
    {
        private const string MainGameScenePath = "Assets/Scenes/02_Game/02_Game.unity";
        private const string CasualGuiSheetPath = "Assets/2D Casual UI/Sprite/GUI.png";

        private const string BtnProPath         = "Assets/UI/Sprites/UI_Btn_Pro.png";
        private const string CardProPath        = "Assets/UI/Sprites/UI_Card_Pro.png";
        private const string ProfilePhotoPath   = "Assets/UI/Icons/Photo_Profile_Avatar.png";
        private const string CloseXIconPath     = "Assets/UI/Icons/Icon_Close_X.png";
        private const string CarWashTabIconPath = "Assets/UI/Icons/Icon_Tab_CarWash.png";
        private const string QuestIconPath      = "Assets/UI/Icons/Icon_Hud_Quest.png";

        [MenuItem("Courier Empire/Arayuz & Kurulum/Modern UI ve Ikonlari Uygula (02_Game)", priority = 20)]
        public static void ApplyModernUISkin()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != MainGameScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                activeScene = EditorSceneManager.OpenScene(MainGameScenePath, OpenSceneMode.Single);
            }

            GameObject mainUi = GameObject.Find("--- MAIN_GAME_UI ---");
            if (mainUi == null)
            {
                EditorUtility.DisplayDialog("Hata", "02_Game.unity icinde '--- MAIN_GAME_UI ---' bulunamadi!", "Tamam");
                return;
            }

            // 0. Yeni eklenen 3 PNG'nin Sprite olarak import edildiginden emin ol
            EnsureSpriteImport(ProfilePhotoPath);
            EnsureSpriteImport(CloseXIconPath);
            EnsureSpriteImport(CarWashTabIconPath);

            // 1. Sprite'lari yukle
            Dictionary<string, Sprite> guiSprites = LoadAllSubSprites(CasualGuiSheetPath);
            Sprite sprCoin       = GetDict(guiSprites, "GUI_21"); // Parlak altin para
            Sprite sprDiamond    = GetDict(guiSprites, "GUI_22"); // Parlak mavi elmas
            Sprite sprStar       = GetDict(guiSprites, "GUI_24"); // Parlak altin yildiz
            Sprite sprGear       = GetDict(guiSprites, "GUI_43"); // Temiz ayar carki
            Sprite sprBarFill    = GetDict(guiSprites, "GUI_12"); // Yuvarlatilmis yesil dolgu
            Sprite sprBarTrack   = GetDict(guiSprites, "GUI_13"); // Yuvarlatilmis koyu bar zemini

            Sprite sprProfile    = LoadFirstSprite(ProfilePhotoPath);
            Sprite sprCloseX     = LoadFirstSprite(CloseXIconPath);
            Sprite sprCarWashTab = LoadFirstSprite(CarWashTabIconPath);
            Sprite sprQuestIcon  = LoadFirstSprite(QuestIconPath);
            Sprite sprBtnPro     = LoadFirstSprite(BtnProPath);
            Sprite sprCardPro    = LoadFirstSprite(CardProPath);

            UIManager uiMgr = mainUi.GetComponent<UIManager>();

            int updatedCount = 0;
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Apply Modern Translucent UI & Separated CarWash");

            // =================================================================
            // 2. UST HUD (Daha buyuk 154px yukseklik, yari seffaf buzlu kapsuller + Ust-Sol Profil Fotografi)
            // =================================================================
            Transform topHud = mainUi.transform.Find("Top_HUD");
            if (topHud != null)
            {
                SetAnchorsUndo(topHud, new Vector2(0.020f, 0.905f), new Vector2(0.980f, 0.985f));
                updatedCount++;

                // 2a. Ust-Sol Profil Fotografi Butonu (Profil sekmesi yukari tasindi!)
                Transform topProfTr = topHud.Find("Btn_TopProfile");
                if (topProfTr == null)
                {
                    GameObject profGo = new GameObject("Btn_TopProfile");
                    Undo.RegisterCreatedObjectUndo(profGo, "Create Top Profile Button");
                    profGo.transform.SetParent(topHud, false);
                    profGo.AddComponent<RectTransform>();
                    profGo.AddComponent<Image>();
                    profGo.AddComponent<Button>();
                    topProfTr = profGo.transform;
                }
                SetAnchorsUndo(topProfTr, new Vector2(0.000f, 0.04f), new Vector2(0.132f, 0.96f));
                Image profBtnImg = topProfTr.GetComponent<Image>();
                if (profBtnImg != null && sprProfile != null)
                {
                    Undo.RecordObject(profBtnImg, "Top Profile Photo");
                    profBtnImg.sprite = sprProfile;
                    profBtnImg.type = Image.Type.Simple;
                    profBtnImg.preserveAspect = true;
                    profBtnImg.color = Color.white;
                    profBtnImg.raycastTarget = true;
                    EditorUtility.SetDirty(profBtnImg);
                    updatedCount++;
                }
                Button profBtn = topProfTr.GetComponent<Button>();
                if (profBtn != null && uiMgr != null)
                {
                    Undo.RecordObject(uiMgr, "Bind Top Profile Button");
                    profBtn.targetGraphic = profBtnImg;
                    uiMgr.btnTopProfile = profBtn;
                    EditorUtility.SetDirty(uiMgr);
                }

                // 2b. Level Pill
                Transform levelPill = topHud.Find("Level_Pill");
                if (levelPill != null)
                {
                    SetAnchorsUndo(levelPill, new Vector2(0.142f, 0.10f), new Vector2(0.430f, 0.92f));
                    updatedCount += ApplySlicedSprite(levelPill, sprBtnPro, UIPalette.HudPillGlass);

                    Transform txtLvl = levelPill.Find("Txt_Level");
                    SetAnchorsUndo(txtLvl, new Vector2(0.05f, 0.08f), new Vector2(0.38f, 0.92f));
                    updatedCount += StyleText(txtLvl, null, UIPalette.Primary, 19, 30, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);

                    Transform xpBar = levelPill.Find("XP_Bar");
                    if (xpBar != null)
                    {
                        SetAnchorsUndo(xpBar, new Vector2(0.39f, 0.20f), new Vector2(0.95f, 0.80f));
                        updatedCount += ApplySlicedSprite(xpBar, sprBarTrack, Color.white);
                        Transform txtXp = xpBar.Find("Txt_XP");
                        updatedCount += StyleText(txtXp, null, Color.white, 15, 22, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: false);
                    }
                }

                // 2c. Money Pill
                Transform moneyPill = topHud.Find("Money_Pill");
                if (moneyPill != null)
                {
                    SetAnchorsUndo(moneyPill, new Vector2(0.440f, 0.10f), new Vector2(0.752f, 0.92f));
                    updatedCount += ApplySlicedSprite(moneyPill, sprBtnPro, UIPalette.HudPillGlass);

                    Transform coinIco = moneyPill.Find("Coin_Icon");
                    SetAnchorsUndo(coinIco, new Vector2(0.05f, 0.16f), new Vector2(0.24f, 0.84f));
                    updatedCount += ApplyIconSprite(coinIco, sprCoin, Color.white);

                    Transform txtMoney = moneyPill.Find("Txt_Money");
                    SetAnchorsUndo(txtMoney, new Vector2(0.25f, 0.08f), new Vector2(0.78f, 0.92f));
                    updatedCount += StyleText(txtMoney, null, UIPalette.TextDark, 20, 32, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);

                    Transform addMoney = moneyPill.Find("Btn_AddMoney");
                    SetAnchorsUndo(addMoney, new Vector2(0.80f, 0.16f), new Vector2(0.96f, 0.84f));
                    updatedCount += ApplySlicedSprite(addMoney, sprBtnPro, UIPalette.Success);
                    updatedCount += StyleText(addMoney != null ? addMoney.Find("Plus") : null, "+", Color.white, 20, 30, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);
                }

                // 2d. Gem Pill
                Transform gemPill = topHud.Find("Gem_Pill");
                if (gemPill != null)
                {
                    SetAnchorsUndo(gemPill, new Vector2(0.762f, 0.10f), new Vector2(1.000f, 0.92f));
                    updatedCount += ApplySlicedSprite(gemPill, sprBtnPro, UIPalette.HudPillGlass);

                    Transform gemIco = gemPill.Find("Gem_Icon");
                    SetAnchorsUndo(gemIco, new Vector2(0.05f, 0.16f), new Vector2(0.28f, 0.84f));
                    updatedCount += ApplyIconSprite(gemIco, sprDiamond, Color.white);

                    Transform txtGems = gemPill.Find("Txt_Gems");
                    SetAnchorsUndo(txtGems, new Vector2(0.29f, 0.08f), new Vector2(0.72f, 0.92f));
                    updatedCount += StyleText(txtGems, null, UIPalette.Gem, 20, 32, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);

                    Transform addGems = gemPill.Find("Btn_AddGems");
                    SetAnchorsUndo(addGems, new Vector2(0.74f, 0.16f), new Vector2(0.95f, 0.84f));
                    updatedCount += ApplySlicedSprite(addGems, sprBtnPro, UIPalette.Success);
                    updatedCount += StyleText(addGems != null ? addGems.Find("Plus") : null, "+", Color.white, 20, 30, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);
                }

                // 2e. Gunluk Odul (sag ustte Gem_Pill altinda)
                Transform dailyGift = topHud.Find("Btn_DailyGift");
                if (dailyGift != null)
                {
                    SetAnchorsUndo(dailyGift, new Vector2(0.64f, -1.45f), new Vector2(1.00f, -0.78f));
                    updatedCount += ApplySlicedSprite(dailyGift, sprBtnPro, UIPalette.Secondary);

                    Transform dgIcon = dailyGift.Find("Icon");
                    SetAnchorsUndo(dgIcon, new Vector2(0.06f, 0.15f), new Vector2(0.26f, 0.85f));
                    updatedCount += ApplyIconSprite(dgIcon, sprStar, Color.white);

                    Transform dgLbl = dailyGift.Find("Lbl");
                    SetAnchorsUndo(dgLbl, new Vector2(0.27f, 0.08f), new Vector2(0.94f, 0.92f));
                    updatedCount += StyleText(dgLbl, "Günlük Ödül", Color.white, 16, 24, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);

                    Transform badge = dailyGift.Find("Badge_1");
                    if (badge != null)
                    {
                        SetAnchorsUndo(badge, new Vector2(0.89f, 0.66f), new Vector2(1.01f, 1.08f));
                        updatedCount += ApplySlicedSprite(badge, sprBtnPro, UIPalette.Danger);
                        updatedCount += StyleText(badge.Find("Num"), "1", Color.white, 14, 20, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);
                    }
                }
            }

            // =================================================================
            // 3. SOL ALT GOREVLER / OZET BUTONU (Daha buyuk ikon + sol alta tasindi)
            // =================================================================
            Transform leftToggle = mainUi.transform.Find("Btn_Left_Round_Toggle");
            if (leftToggle != null)
            {
                // Sol alt kose (Bottom_Nav ustunde): 94x94px kompakt kare buton
                SetAnchorsUndo(leftToggle, new Vector2(0.025f, 0.120f), new Vector2(0.112f, 0.169f));
                updatedCount += ApplySlicedSprite(leftToggle, sprBtnPro, UIPalette.Primary);

                Transform gearIco = FindDeep(leftToggle, "Gear_Icon");
                if (gearIco != null)
                {
                    // Ikon dolgu payi daraltildi -> ikon daha buyuk ve net gorunur (+3px+)
                    SetAnchorsUndo(gearIco, new Vector2(0.15f, 0.15f), new Vector2(0.85f, 0.85f));
                    updatedCount += ApplyIconSprite(gearIco, sprQuestIcon != null ? sprQuestIcon : sprGear, Color.white);
                }
            }

            // =================================================================
            // 4. BUYUTULMUS YARI SEFFAF 5'LI ALT MENU (Ana Sayfa | Araclar | Soforler | Depolar | Yikama)
            // =================================================================
            Transform bottomNav = mainUi.transform.Find("Bottom_Nav");
            if (bottomNav != null)
            {
                // 1080x1920'de 192px yukseklik — rahat dokunma ve buyuk okunakli etiketler
                SetAnchorsUndo(bottomNav, new Vector2(0.020f, 0.008f), new Vector2(0.980f, 0.108f));
                updatedCount += ApplySlicedSprite(bottomNav, sprCardPro, UIPalette.NavBarGlass);

                string[] tabNames = { "Tab_0", "Tab_1", "Tab_2", "Tab_3", "Tab_4" };
                string[] tabLabelsTR = { "Ana Sayfa", "Araçlar", "Şoförler", "Depolar", "Yıkama" };

                for (int i = 0; i < tabNames.Length; i++)
                {
                    Transform tab = bottomNav.Find(tabNames[i]);
                    if (tab == null) continue;

                    float x0 = 0.014f + i * 0.195f;
                    SetAnchorsUndo(tab, new Vector2(x0, 0.08f), new Vector2(x0 + 0.191f, 0.92f));

                    Image tabBg = tab.GetComponent<Image>();
                    if (tabBg != null && sprBtnPro != null)
                    {
                        Undo.RecordObject(tabBg, "Tab Pill Sprite");
                        tabBg.sprite = sprBtnPro;
                        tabBg.type = Image.Type.Sliced;
                        EditorUtility.SetDirty(tabBg);
                        updatedCount++;
                    }

                    Transform ico = tab.Find("Icon");
                    if (ico != null)
                    {
                        SetAnchorsUndo(ico, new Vector2(0.24f, 0.43f), new Vector2(0.76f, 0.90f));
                        Image icoImg = ico.GetComponent<Image>();
                        if (icoImg != null)
                        {
                            Undo.RecordObject(icoImg, "Nav Tab Icon");
                            // 5. sekme (Tab_4) artik bagimsiz YIKAMA sekmesi -> Su damlasi ikonu!
                            if (i == 4 && sprCarWashTab != null) icoImg.sprite = sprCarWashTab;
                            icoImg.type = Image.Type.Simple;
                            icoImg.preserveAspect = true;
                            EditorUtility.SetDirty(icoImg);
                            updatedCount++;
                        }
                    }

                    Transform lbl = tab.Find("Label");
                    if (lbl != null)
                    {
                        SetAnchorsUndo(lbl, new Vector2(0.03f, 0.05f), new Vector2(0.97f, 0.40f));
                        updatedCount += StyleText(lbl, tabLabelsTR[i], UIPalette.NavInactiveTxt, 17, 26, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);
                    }
                }
            }

            // =================================================================
            // 5. YARI SEFFAF ACILAN MENU PANELI (Modal_Backdrop + Tum Paneller + Vektor Carpi)
            // =================================================================
            Transform modalBackdrop = mainUi.transform.Find("Modal_Backdrop");
            if (modalBackdrop != null)
            {
                // Ferah yukseklik (%49.6 ekran) + %84 yari seffaf buzlu cam
                SetAnchorsUndo(modalBackdrop, new Vector2(0.022f, 0.116f), new Vector2(0.978f, 0.612f));
                updatedCount += ApplySlicedSprite(modalBackdrop, sprCardPro, UIPalette.SurfaceCream);

                // Bagimsiz Panel_CarWash sahnede olustur ve UIManager'a bagla
                Transform pCw = modalBackdrop.Find("Panel_CarWash");
                if (pCw == null)
                {
                    GameObject cwGo = new GameObject("Panel_CarWash");
                    Undo.RegisterCreatedObjectUndo(cwGo, "Create Panel_CarWash");
                    cwGo.transform.SetParent(modalBackdrop, false);
                    cwGo.AddComponent<RectTransform>();
                    pCw = cwGo.transform;
                }
                SetAnchorsUndo(pCw, Vector2.zero, Vector2.one);
                pCw.gameObject.SetActive(false);

                if (uiMgr != null)
                {
                    Undo.RecordObject(uiMgr, "Bind CarWash Panel & Close Icon");
                    uiMgr.panelCarWash = pCw.gameObject;
                    uiMgr.closeIconSprite = sprCloseX;
                    EditorUtility.SetDirty(uiMgr);
                }

                // Temiz Vektor Carpi Butonu (Btn_Close)
                Transform btnClose = FindDeep(modalBackdrop, "Btn_Close");
                if (btnClose != null)
                {
                    SetAnchorsUndo(btnClose, new Vector2(0.885f, 0.875f), new Vector2(0.970f, 0.965f));
                    updatedCount += ApplyCleanCloseButton(btnClose, sprBtnPro, sprCloseX);
                    btnClose.SetAsLastSibling();
                }

                // 5a. Panel_Vehicles (Filo — buyuk net yazilar, orantili kutular)
                Transform pVeh = modalBackdrop.Find("Panel_Vehicles");
                if (pVeh != null)
                {
                    SetAnchorsUndo(pVeh.Find("Header"), new Vector2(0.10f, 0.86f), new Vector2(0.86f, 0.97f));
                    updatedCount += StyleText(pVeh.Find("Header"), "ARAÇ FİLOSU", UIPalette.TextDark, 26, 36, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);

                    SetAnchorsUndo(pVeh.Find("Sub"), new Vector2(0.04f, 0.75f), new Vector2(0.96f, 0.85f));
                    updatedCount += StyleText(pVeh.Find("Sub"), null, UIPalette.TextBody, 19, 26, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);

                    SetAnchorsUndo(pVeh.Find("Btn_Gallery"), new Vector2(0.04f, 0.54f), new Vector2(0.96f, 0.72f));
                    updatedCount += StylePanelButton(pVeh.Find("Btn_Gallery"), sprBtnPro, UIPalette.Secondary, "ARAÇ GALERİSİ & SATIN AL", Color.white, 22, 32);

                    SetAnchorsUndo(pVeh.Find("Btn_UpGallery"), new Vector2(0.04f, 0.30f), new Vector2(0.49f, 0.50f));
                    updatedCount += StylePanelButton(pVeh.Find("Btn_UpGallery"), sprBtnPro, UIPalette.Primary, "GALERİ YÜKSELT", Color.white, 20, 28);

                    SetAnchorsUndo(pVeh.Find("Btn_UpFleet"), new Vector2(0.51f, 0.30f), new Vector2(0.96f, 0.50f));
                    updatedCount += StylePanelButton(pVeh.Find("Btn_UpFleet"), sprBtnPro, UIPalette.Success, "FİLO YÜKSELT", Color.white, 20, 28);
                }

                // 5b. Panel_Drivers (Soforler & Yoneticiler)
                Transform pDrv = modalBackdrop.Find("Panel_Drivers");
                if (pDrv != null)
                {
                    SetAnchorsUndo(pDrv.Find("Header"), new Vector2(0.10f, 0.86f), new Vector2(0.86f, 0.97f));
                    updatedCount += StyleText(pDrv.Find("Header"), "ŞOFÖRLER & YÖNETİCİLER", UIPalette.TextDark, 24, 34, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);
                    updatedCount += StyleText(pDrv.Find("TimerHeader"), null, UIPalette.TextBody, 17, 23, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: true);

                    Transform sv = pDrv.Find("Driver_ScrollView");
                    if (sv != null)
                    {
                        Image svImg = sv.GetComponent<Image>();
                        if (svImg != null)
                        {
                            Undo.RecordObject(svImg, "Driver Scroll BG");
                            svImg.color = UIPalette.ScrollSoftBg;
                            EditorUtility.SetDirty(svImg);
                            updatedCount++;
                        }
                    }
                }

                // 5c. Panel_Warehouses (Sadece Depo & Bolgeler — buyuk okunakli yazilar!)
                Transform pWh = modalBackdrop.Find("Panel_Warehouses");
                if (pWh != null)
                {
                    SetAnchorsUndo(pWh.Find("Header"), new Vector2(0.10f, 0.86f), new Vector2(0.86f, 0.97f));
                    updatedCount += StyleText(pWh.Find("Header"), "DEPOLAR & BÖLGELER", UIPalette.TextDark, 26, 36, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);

                    SetAnchorsUndo(pWh.Find("Btn_Wh"), new Vector2(0.04f, 0.67f), new Vector2(0.96f, 0.83f));
                    updatedCount += StylePanelButton(pWh.Find("Btn_Wh"), sprBtnPro, UIPalette.Primary, "DEPO KAPASİTESİ ARTIR", Color.white, 20, 28);

                    Vector2[] regMins = { new Vector2(0.04f, 0.46f), new Vector2(0.51f, 0.46f), new Vector2(0.04f, 0.25f), new Vector2(0.51f, 0.25f) };
                    Vector2[] regMaxs = { new Vector2(0.49f, 0.64f), new Vector2(0.96f, 0.64f), new Vector2(0.49f, 0.43f), new Vector2(0.96f, 0.43f) };
                    for (int r = 0; r < 4; r++)
                    {
                        Transform regTr = pWh.Find($"Reg_{r}");
                        SetAnchorsUndo(regTr, regMins[r], regMaxs[r]);
                        updatedCount += StylePanelButton(regTr, sprBtnPro, UIPalette.SlateDark, null, Color.white, 18, 25);
                    }
                }

                // 5d. Panel_Profile (Dengeli Oranlar: Buyuk Profil Fotografi + Tam Genislik Istatistik Karti)
                Transform pProf = modalBackdrop.Find("Panel_Profile");
                if (pProf != null)
                {
                    SetAnchorsUndo(pProf.Find("Header"), new Vector2(0.10f, 0.86f), new Vector2(0.86f, 0.97f));
                    updatedCount += StyleText(pProf.Find("Header"), "OYUNCU & ŞİRKET PROFİLİ", UIPalette.TextDark, 24, 34, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);

                    Transform profAv = pProf.Find("Profile_Avatar");
                    if (profAv != null)
                    {
                        SetAnchorsUndo(profAv, new Vector2(0.05f, 0.60f), new Vector2(0.29f, 0.84f));
                        Image avBg = profAv.GetComponent<Image>();
                        if (avBg != null) { Undo.RecordObject(avBg, "Profile Avatar Transparent BG"); avBg.color = new Color(1f, 1f, 1f, 0f); EditorUtility.SetDirty(avBg); }
                        Transform avIcon = profAv.Find("AvIcon");
                        SetAnchorsUndo(avIcon, new Vector2(0.02f, 0.02f), new Vector2(0.98f, 0.98f));
                        updatedCount += ApplyIconSprite(avIcon, sprProfile, Color.white);
                    }

                    Transform profName = pProf.Find("ProfName");
                    SetAnchorsUndo(profName, new Vector2(0.31f, 0.62f), new Vector2(0.95f, 0.82f));
                    updatedCount += StyleText(profName, "COURIER EMPIRE LOJİSTİK\nŞirket Seviyesi: 1", UIPalette.TextDark, 22, 32, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: true);

                    // Tam genislik ferah istatistik karti (ProfStats'in arkasinda)
                    Transform statsCard = pProf.Find("Profile_Stats_Card");
                    if (statsCard == null)
                    {
                        GameObject scGo = new GameObject("Profile_Stats_Card");
                        Undo.RegisterCreatedObjectUndo(scGo, "Create Profile Stats Card");
                        scGo.transform.SetParent(pProf, false);
                        scGo.AddComponent<RectTransform>();
                        scGo.AddComponent<Image>();
                        statsCard = scGo.transform;
                    }
                    SetAnchorsUndo(statsCard, new Vector2(0.05f, 0.23f), new Vector2(0.95f, 0.57f));
                    updatedCount += ApplySlicedSprite(statsCard, sprCardPro, UIPalette.CardWhite);
                    statsCard.SetSiblingIndex(0);

                    Transform profStats = pProf.Find("ProfStats");
                    if (profStats != null)
                    {
                        SetAnchorsUndo(profStats, new Vector2(0.09f, 0.26f), new Vector2(0.91f, 0.54f));
                        updatedCount += StyleText(profStats, null, UIPalette.TextBody, 20, 27, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: true);
                        Text st = profStats.GetComponent<Text>();
                        if (st != null) { Undo.RecordObject(st, "Stats LineSpacing"); st.lineSpacing = 1.25f; EditorUtility.SetDirty(st); }
                    }

                    Transform btnSettings = pProf.Find("Btn_OpenSettings");
                    SetAnchorsUndo(btnSettings, new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.19f));
                    updatedCount += StylePanelButton(btnSettings, sprBtnPro, UIPalette.SlateDark, "OYUN AYARLARI (SES & MÜZİK)", Color.white, 20, 27);
                }

                // 5e. Panel_Settings (Ince, zarif kart satirlari ve kompakt toggle switch'ler!)
                Transform pSet = modalBackdrop.Find("Panel_Settings");
                if (pSet != null)
                {
                    SetAnchorsUndo(pSet.Find("Header"), new Vector2(0.10f, 0.86f), new Vector2(0.86f, 0.97f));
                    updatedCount += StyleText(pSet.Find("Header"), "OYUN AYARLARI", UIPalette.TextDark, 24, 32, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);

                    Transform rowSfx = pSet.Find("Row_SFX");
                    if (rowSfx != null)
                    {
                        SetAnchorsUndo(rowSfx, new Vector2(0.05f, 0.65f), new Vector2(0.95f, 0.79f));
                        Image rowBg = rowSfx.GetComponent<Image>();
                        if (rowBg == null) rowBg = Undo.AddComponent<Image>(rowSfx.gameObject);
                        updatedCount += ApplySlicedSprite(rowSfx, sprCardPro, UIPalette.CardWhite);

                        Transform lbl = rowSfx.Find("Label");
                        SetAnchorsUndo(lbl, new Vector2(0.06f, 0.16f), new Vector2(0.68f, 0.84f));
                        updatedCount += StyleText(lbl, "Ses Efektleri", UIPalette.TextDark, 18, 24, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: true);

                        Transform trk = rowSfx.Find("SwitchTrack");
                        SetAnchorsUndo(trk, new Vector2(0.75f, 0.24f), new Vector2(0.94f, 0.76f));
                        updatedCount += ApplySlicedSprite(trk, sprBtnPro, UIPalette.Primary);
                        if (trk != null) updatedCount += ApplySlicedSprite(trk.Find("Knob"), sprBtnPro, Color.white);
                    }

                    Transform rowMus = pSet.Find("Row_Music");
                    if (rowMus != null)
                    {
                        SetAnchorsUndo(rowMus, new Vector2(0.05f, 0.48f), new Vector2(0.95f, 0.62f));
                        Image rowBg = rowMus.GetComponent<Image>();
                        if (rowBg == null) rowBg = Undo.AddComponent<Image>(rowMus.gameObject);
                        updatedCount += ApplySlicedSprite(rowMus, sprCardPro, UIPalette.CardWhite);

                        Transform lbl = rowMus.Find("Label");
                        SetAnchorsUndo(lbl, new Vector2(0.06f, 0.16f), new Vector2(0.68f, 0.84f));
                        updatedCount += StyleText(lbl, "Arka Plan Müziği", UIPalette.TextDark, 18, 24, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: true);

                        Transform trk = rowMus.Find("SwitchTrack");
                        SetAnchorsUndo(trk, new Vector2(0.75f, 0.24f), new Vector2(0.94f, 0.76f));
                        updatedCount += ApplySlicedSprite(trk, sprBtnPro, UIPalette.Primary);
                        if (trk != null) updatedCount += ApplySlicedSprite(trk.Find("Knob"), sprBtnPro, Color.white);
                    }

                    Transform btnBack = pSet.Find("Btn_BackProf");
                    SetAnchorsUndo(btnBack, new Vector2(0.05f, 0.07f), new Vector2(0.51f, 0.20f));
                    updatedCount += StylePanelButton(btnBack, sprBtnPro, UIPalette.Primary, "< PROFİLE DÖN", Color.white, 18, 24);

                    Transform btnRst = pSet.Find("Btn_Rst");
                    SetAnchorsUndo(btnRst, new Vector2(0.54f, 0.07f), new Vector2(0.95f, 0.20f));
                    updatedCount += StylePanelButton(btnRst, sprBtnPro, UIPalette.Danger, "KAYDI SIFIRLA", Color.white, 18, 24);
                }
            }

            // =================================================================
            // 6. ANA SAYFA GOREVLER & OZET PENCERESI (Kucultulmus sablon + +3px daha buyuk yazilar)
            // =================================================================
            Transform dashboard = mainUi.transform.Find("Home_Dashboard_Cards");
            if (dashboard != null)
            {
                // Sol alttaki gorev butonunun hemen ustunde, %34 daha kucuk ve kompakt pencere
                SetAnchorsUndo(dashboard, new Vector2(0.040f, 0.178f), new Vector2(0.960f, 0.458f));

                Transform cDaily = dashboard.Find("Card_Daily_Earnings");
                if (cDaily != null)
                {
                    updatedCount += ApplySlicedSprite(cDaily, sprCardPro, UIPalette.HudPillGlass);
                    updatedCount += ApplyIconSprite(cDaily.Find("Bag_Icon"), sprCoin, Color.white);
                    updatedCount += StyleText(cDaily.Find("Title"), "GÜNLÜK KAZANÇ", UIPalette.NavInactiveTxt, 18, 24, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: true);
                    updatedCount += StyleText(cDaily.Find("Val"), null, UIPalette.TextDark, 25, 35, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: true);
                    updatedCount += StyleText(cDaily.Find("Hr_Title"), "Saatlik", UIPalette.NavInactiveTxt, 18, 24, TextAnchor.MiddleRight, FontStyle.Bold, disableOutline: true);
                    updatedCount += StyleText(cDaily.Find("Hr_Val"), null, UIPalette.Primary, 21, 29, TextAnchor.MiddleRight, FontStyle.Bold, disableOutline: true);

                    Transform gPill = cDaily.Find("Growth_Pill");
                    updatedCount += ApplySlicedSprite(gPill, sprBtnPro, UIPalette.CardMint);
                    if (gPill != null)
                        updatedCount += StyleText(gPill.Find("Growth_Txt"), null, UIPalette.Success, 18, 24, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);
                }

                Transform cQuest = dashboard.Find("Card_Active_Quest");
                if (cQuest != null)
                {
                    updatedCount += ApplySlicedSprite(cQuest, sprCardPro, UIPalette.HudPillGlass);
                    Transform boxIco = cQuest.Find("Box_Icon");
                    if (boxIco != null)
                    {
                        Image bi = boxIco.GetComponent<Image>();
                        if (bi != null) { Undo.RecordObject(bi, "Box Icon"); bi.preserveAspect = true; bi.color = UIPalette.Secondary; EditorUtility.SetDirty(bi); updatedCount++; }
                    }
                    updatedCount += StyleText(cQuest.Find("Q_Title"), null, UIPalette.TextDark, 20, 27, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: true);
                    updatedCount += StyleText(cQuest.Find("Q_Prog"), null, UIPalette.NavInactiveTxt, 18, 24, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: true);
                    updatedCount += StylePanelButton(cQuest.Find("Btn_ViewDeliveries"), sprBtnPro, UIPalette.Secondary, "GÖREVLER >", Color.white, 20, 27);
                }

                Transform cVeh = dashboard.Find("Card_Active_Vehicle");
                if (cVeh != null)
                {
                    updatedCount += ApplySlicedSprite(cVeh, sprCardPro, UIPalette.HudPillGlass);
                    Transform vehPhoto = cVeh.Find("Veh_Photo");
                    if (vehPhoto != null)
                    {
                        Image vp = vehPhoto.GetComponent<Image>();
                        if (vp != null) { Undo.RecordObject(vp, "Veh Photo"); vp.preserveAspect = true; EditorUtility.SetDirty(vp); updatedCount++; }
                    }
                    updatedCount += StyleText(cVeh.Find("V_Name"), null, UIPalette.TextDark, 21, 28, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: true);
                    Transform lvlBadge = cVeh.Find("V_Lvl_Badge");
                    updatedCount += ApplySlicedSprite(lvlBadge, sprBtnPro, UIPalette.CardMint);
                    if (lvlBadge != null)
                        updatedCount += StyleText(lvlBadge.Find("V_Lvl"), null, UIPalette.Primary, 18, 24, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);

                    Transform btnUp = cVeh.Find("Btn_UpgradeVehicle");
                    updatedCount += ApplySlicedSprite(btnUp, sprBtnPro, UIPalette.Primary);
                    if (btnUp != null)
                    {
                        updatedCount += StyleText(btnUp.Find("TopLbl"), "YÜKSELT", Color.white, 19, 25, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);
                        updatedCount += StyleText(btnUp.Find("PriceLbl"), null, Color.white, 19, 25, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);
                    }
                }
            }

            // =================================================================
            // 7. ARAC GALERISI (Carpi + Yazilar) & SLIDER'LAR
            // =================================================================
            Transform btnCloseGal = FindDeep(mainUi.transform, "Btn_Close_Gallery");
            if (btnCloseGal != null)
                updatedCount += ApplyCleanCloseButton(btnCloseGal, sprBtnPro, sprCloseX);

            VehicleGalleryModal galModal = mainUi.GetComponentInChildren<VehicleGalleryModal>(true);
            if (galModal != null)
            {
                if (galModal.txtHeaderLevelInfo != null)
                    updatedCount += StyleText(galModal.txtHeaderLevelInfo.transform, null, Color.white, 20, 28, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: false);
                if (galModal.vehicleSlots != null)
                {
                    for (int i = 0; i < galModal.vehicleSlots.Count; i++)
                    {
                        var s = galModal.vehicleSlots[i];
                        if (s == null) continue;
                        if (s.titleText != null) updatedCount += StyleText(s.titleText.transform, null, Color.white, 19, 26, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: false);
                        if (s.statsText != null) updatedCount += StyleText(s.statsText.transform, null, new Color(0.86f, 0.91f, 0.96f, 1f), 15, 21, TextAnchor.MiddleLeft, FontStyle.Bold, disableOutline: false);
                        if (s.actionButtonText != null) updatedCount += StyleText(s.actionButtonText.transform, null, Color.white, 17, 24, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: false);
                    }
                }
            }

            if (uiMgr != null)
            {
                updatedCount += ApplySliderSkin(uiMgr.sliderCompanyXp,     sprBarTrack, sprBarFill);
                updatedCount += ApplySliderSkin(uiMgr.sliderQuestProgress, sprBarTrack, sprBarFill);

                if (uiMgr.imgActiveVehicleCard != null)
                {
                    Undo.RecordObject(uiMgr.imgActiveVehicleCard, "Vehicle Card Preserve Aspect");
                    uiMgr.imgActiveVehicleCard.preserveAspect = true;
                    EditorUtility.SetDirty(uiMgr.imgActiveVehicleCard);
                    updatedCount++;
                }
            }

            // =================================================================
            // 8. SIVIL SEHIR TRAFIGI (Simple Poly City sivil araclariyla otomatik bagla)
            // =================================================================
            GameObject spCityRoot = GameObject.Find("SimplePoly_City_Root");
            if (spCityRoot != null)
            {
                Transform trafficTr = spCityRoot.transform.Find("City_Traffic_Manager");
                if (trafficTr == null)
                {
                    GameObject tGo = new GameObject("City_Traffic_Manager");
                    Undo.RegisterCreatedObjectUndo(tGo, "Create City Traffic Manager");
                    tGo.transform.SetParent(spCityRoot.transform, false);
                    trafficTr = tGo.transform;
                }
                CityTrafficManager trafficMgr = trafficTr.GetComponent<CityTrafficManager>();
                if (trafficMgr == null) trafficMgr = Undo.AddComponent<CityTrafficManager>(trafficTr.gameObject);

                string vehDir = "Assets/SimplePoly City - Low Poly Assets/Prefab/Vehicles/Vehicle with Static Wheels";
                string[] civNames =
                {
                    "Vehicle_Car_color01",
                    "Vehicle_Car_color03",
                    "Vehicle_Taxi",
                    "Vehicle_SUV_color02",
                    "Vehicle_SUV_color03",
                    "Vehicle_Bus_color01",
                    "Vehicle_Police Car",
                    "Vehicle_Ambulance"
                };
                var civPrefabs = new List<GameObject>();
                for (int i = 0; i < civNames.Length; i++)
                {
                    GameObject p = AssetDatabase.LoadAssetAtPath<GameObject>($"{vehDir}/{civNames[i]}.prefab");
                    if (p != null) civPrefabs.Add(p);
                }
                Undo.RecordObject(trafficMgr, "Wire Civilian Traffic Prefabs");
                trafficMgr.SetCivilianPrefabs(civPrefabs);
                EditorUtility.SetDirty(trafficMgr);
                updatedCount++;
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            Debug.Log($"[ModernUISkinApplier] {updatedCount} UI bileseni guncellendi (Buyuk Ust/Alt Bar, Ust-Sol Profil Fotografi, Bagimsiz Yikama Sekmesi, %84 Yari Seffaf Menuler, Vektor Carpi Butonlari).");
            EditorUtility.DisplayDialog(
                "Modern UI v2 Uygulandi!",
                $"02_Game.unity icinde {updatedCount} UI elemani guncellendi ve kaydedildi:\n" +
                "- Ust & Alt Menuler buyutuldu ve yari seffaf (%84-%88) yapildi\n" +
                "- Profil ust-sola gercek Profil Fotografi olarak tasindi\n" +
                "- Alt Bar: Ana Sayfa | Araclar | Soforler | Depolar | Yikama (ayrildi!)\n" +
                "- Filo, Depo ve Yikama yazilari buyutulup netlestirildi\n" +
                "- Tum carpi (X) butonlari temiz vektor ikona cevrildi\n\n" +
                "Simdi Play'e basip sonucu gorebilirsin!",
                "Harika");
        }

        private static int ApplyCleanCloseButton(Transform btnTr, Sprite bgSprite, Sprite closeXSprite)
        {
            if (btnTr == null) return 0;
            int count = ApplySlicedSprite(btnTr, bgSprite, UIPalette.Danger);

            // Eski cirkin metin "X" varsa temizle
            Text[] texts = btnTr.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Undo.RecordObject(texts[i], "Clear Legacy X Text");
                texts[i].text = "";
                texts[i].enabled = false;
                EditorUtility.SetDirty(texts[i]);
            }

            // Temiz yuvarlatilmis vektor carpi ikonu ekle/guncelle
            if (closeXSprite != null)
            {
                Transform iconTr = btnTr.Find("CloseX_Icon");
                if (iconTr == null)
                {
                    GameObject icoGo = new GameObject("CloseX_Icon");
                    Undo.RegisterCreatedObjectUndo(icoGo, "Create CloseX Icon");
                    icoGo.transform.SetParent(btnTr, false);
                    icoGo.AddComponent<RectTransform>();
                    icoGo.AddComponent<Image>();
                    iconTr = icoGo.transform;
                }
                SetAnchorsUndo(iconTr, new Vector2(0.24f, 0.24f), new Vector2(0.76f, 0.76f));
                Image icoImg = iconTr.GetComponent<Image>();
                if (icoImg != null)
                {
                    Undo.RecordObject(icoImg, "Apply CloseX Sprite");
                    icoImg.sprite = closeXSprite;
                    icoImg.type = Image.Type.Simple;
                    icoImg.preserveAspect = true;
                    icoImg.color = Color.white;
                    icoImg.raycastTarget = false;
                    EditorUtility.SetDirty(icoImg);
                    count++;
                }
            }
            return count;
        }

        private static void EnsureSpriteImport(string assetPath)
        {
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (ti.spriteImportMode != SpriteImportMode.Single)
            {
                ti.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (!ti.alphaIsTransparency)
            {
                ti.alphaIsTransparency = true;
                dirty = true;
            }
            if (dirty) ti.SaveAndReimport();
        }

        private static void SetAnchorsUndo(Transform tr, Vector2 min, Vector2 max)
        {
            if (tr == null) return;
            RectTransform rt = tr.GetComponent<RectTransform>();
            if (rt == null) return;
            Undo.RecordObject(rt, "Adjust UI Anchors");
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            EditorUtility.SetDirty(rt);
        }

        private static int StylePanelButton(Transform tr, Sprite sprite, Color bgColor, string textOverride, Color textColor, int minFont, int maxFont)
        {
            if (tr == null) return 0;
            int count = ApplySlicedSprite(tr, sprite, bgColor);
            Transform lbl = tr.Find("Label");
            if (lbl == null)
            {
                Text childTxt = tr.GetComponentInChildren<Text>(true);
                if (childTxt != null) lbl = childTxt.transform;
            }
            count += StyleText(lbl, textOverride, textColor, minFont, maxFont, TextAnchor.MiddleCenter, FontStyle.Bold, disableOutline: true);
            return count;
        }

        private static int StyleText(Transform tr, string newText, Color color, int minFont, int maxFont, TextAnchor align, FontStyle style, bool disableOutline)
        {
            if (tr == null) return 0;
            Text txt = tr.GetComponent<Text>();
            if (txt == null) return 0;

            int adjMin = Mathf.Max(10, minFont + UIStyleHelper.GlobalFontBoostPx);
            int adjMax = Mathf.Max(adjMin, maxFont + UIStyleHelper.GlobalFontBoostPx);

            Undo.RecordObject(txt, "Style UI Text");
            if (newText != null) txt.text = newText;
            txt.color = color;
            txt.fontStyle = style;
            txt.alignment = align;
            txt.resizeTextForBestFit = true;
            txt.resizeTextMinSize = adjMin;
            txt.resizeTextMaxSize = adjMax;
            txt.fontSize = adjMax;
            EditorUtility.SetDirty(txt);

            if (disableOutline)
            {
                Outline outline = tr.GetComponent<Outline>();
                if (outline != null)
                {
                    Undo.RecordObject(outline, "Disable Heavy Text Outline");
                    outline.enabled = false;
                    EditorUtility.SetDirty(outline);
                }
            }
            return 1;
        }

        private static int ApplySlicedSprite(Transform tr, Sprite sprite, Color color)
        {
            if (tr == null || sprite == null) return 0;
            Image img = tr.GetComponent<Image>();
            if (img == null) return 0;

            Undo.RecordObject(img, "Apply Sliced Sprite");
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = color;
            EditorUtility.SetDirty(img);
            return 1;
        }

        private static int ApplyIconSprite(Transform tr, Sprite sprite, Color color)
        {
            if (tr == null || sprite == null) return 0;
            Image img = tr.GetComponent<Image>();
            if (img == null) return 0;

            Undo.RecordObject(img, "Apply Icon Sprite");
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = color;
            EditorUtility.SetDirty(img);
            return 1;
        }

        private static int ApplySliderSkin(Slider slider, Sprite trackSprite, Sprite fillSprite)
        {
            if (slider == null) return 0;
            int count = 0;

            Transform bgTr = slider.transform.Find("Background");
            Image bgImg = bgTr != null ? bgTr.GetComponent<Image>() : slider.GetComponent<Image>();
            if (bgImg != null && trackSprite != null)
            {
                Undo.RecordObject(bgImg, "Apply Slider Track");
                bgImg.sprite = trackSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
                EditorUtility.SetDirty(bgImg);
                count++;
            }

            if (slider.fillRect != null && fillSprite != null)
            {
                Image fillImg = slider.fillRect.GetComponent<Image>();
                if (fillImg != null)
                {
                    Undo.RecordObject(fillImg, "Apply Slider Fill");
                    fillImg.sprite = fillSprite;
                    fillImg.type = Image.Type.Sliced;
                    fillImg.color = Color.white;
                    EditorUtility.SetDirty(fillImg);
                    count++;
                }
            }

            return count;
        }

        private static Dictionary<string, Sprite> LoadAllSubSprites(string assetPath)
        {
            var dict = new Dictionary<string, Sprite>();
            Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (all == null) return dict;

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] is Sprite s)
                    dict[s.name] = s;
            }
            return dict;
        }

        private static Sprite LoadFirstSprite(string assetPath)
        {
            Sprite direct = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (direct != null) return direct;

            Object[] all = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (all != null)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] is Sprite s) return s;
                }
            }
            return null;
        }

        private static Sprite GetDict(Dictionary<string, Sprite> dict, string key)
        {
            return dict != null && dict.TryGetValue(key, out Sprite s) ? s : null;
        }

        private static Transform FindDeep(Transform parent, string targetName)
        {
            if (parent == null) return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == targetName) return child;
                Transform found = FindDeep(child, targetName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
