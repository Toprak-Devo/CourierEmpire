using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using CourierEmpire.UI;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// Play butonuna basmadan once (Edit Mode) Game ekraninin guncel Mavi Tema,
    /// 3 satirli Top_HUD_Unified, Ticaret alt sekmesi ve Nunito fontlu halini
    /// gostermesi icin sahneye (02_Game.unity) kalici olarak uygular.
    /// </summary>
    public static class ModernUIEditModePreviewApplier
    {
        private const string MainGameScenePath = "Assets/Scenes/02_Game/02_Game.unity";

        private static readonly Color ColBottomBarBg = new Color(0.000f, 0.090f, 0.122f, 0.98f); // #00171F
        private static readonly Color ColIvory = new Color(1.000f, 1.000f, 0.941f, 1f);          // #FFFFF0
        private static readonly Color ColSoftLabel = new Color(0.890f, 0.949f, 0.992f, 0.95f);   // #E3F2FD

        [MenuItem("Courier Empire/UI/Bake Modern UI Preview To Scene (02_Game)", priority = 10)]
        public static void BakePreviewToScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Uyarı", "Bu araç yalnızca Edit Mode'da (Play kapalıyken) çalıştırılabilir.", "Tamam");
                return;
            }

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
                EditorUtility.DisplayDialog("Hata", "02_Game.unity içinde '--- MAIN_GAME_UI ---' bulunamadı!", "Tamam");
                return;
            }

            Transform root = mainUi.transform;
            Canvas canvas = mainUi.GetComponent<Canvas>();
            if (canvas != null)
            {
                Undo.RecordObject(canvas, "Disable pixelPerfect");
                canvas.pixelPerfect = false;
                EditorUtility.SetDirty(canvas);
            }

            // 1. Eski Top_HUD_Unified varsa Edit Mode'da guvenle sil (Object.Destroy Edit Mode'da hata verir)
            Transform prevUnified = root.Find("Top_HUD_Unified");
            if (prevUnified != null)
            {
                Undo.DestroyObjectImmediate(prevUnified.gameObject);
            }

            // 2. TopBarModernizer ile guncel 3 satirli ust bar olustur
            Transform existingTopHud = root.Find("Top_HUD");
            TopBarModernizer.EnsureCanvasScaler(root);
            TopHudHandles handles = TopBarModernizer.BuildUnifiedTopHud(
                root,
                existingTopHud,
                null,
                null, null, null, null, null, null, null, null, null, null);

            if (handles != null)
            {
                handles.Root.name = "Top_HUD_Unified";
                if (handles.PlayerNameText != null) handles.PlayerNameText.text = "CourierBoss";
                if (handles.LevelText != null) handles.LevelText.text = "SV.1";
                if (handles.XpText != null) handles.XpText.text = "0 / 100";
                if (handles.MoneyText != null) handles.MoneyText.text = "₺5.000";
                if (handles.GemsText != null) handles.GemsText.text = "25";
                if (handles.ReputationText != null) handles.ReputationText.text = "İtibar 600";
                if (handles.SatisfactionText != null) handles.SatisfactionText.text = "Memnuniyet %65";
                if (handles.TotalDeliveriesText != null) handles.TotalDeliveriesText.text = "0";
                if (handles.DailyIncomeText != null) handles.DailyIncomeText.text = "₺0";
                if (handles.NextRewardText != null) handles.NextRewardText.text = "--:--";
                Undo.RegisterCreatedObjectUndo(handles.Root, "Bake Top_HUD_Unified");
            }

            // 3. Alt menuyu en alta sifirla, koyu lacivert yap ve 5. sekmeyi 'Ticaret' olarak guncelle
            ApplyBottomNavPreview(root);

            // 4. Nunito fontunu tum metinlere uygula (sayilar Regular)
            Font nunitoRegular = Resources.Load<Font>("Fonts/Nunito-Regular");
            if (nunitoRegular != null)
            {
                Text[] allTexts = mainUi.GetComponentsInChildren<Text>(true);
                foreach (Text t in allTexts)
                {
                    if (t == null) continue;
                    Undo.RecordObject(t, "Apply Nunito Font");
                    t.font = nunitoRegular;
                    EditorUtility.SetDirty(t);
                }
            }

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log("[ModernUIEditModePreviewApplier] 02_Game.unity Edit Mode önizlemesi güncellendi ve kaydedildi.");
            EditorUtility.DisplayDialog(
                "Tamamlandı",
                "02_Game.unity sahnesi güncellendi ve kaydedildi.\nGame ekranı artık Play'e basmadan önce de yeni Mavi Tema ve 3 satırlı üst bar ile görünecek.",
                "Harika");
        }

        private static void ApplyBottomNavPreview(Transform root)
        {
            Transform bottomNav = FindFirst(root, "Bottom_Nav", "Bottom_Nav_Bar", "BottomBar");
            if (bottomNav == null) return;

            RectTransform navRt = bottomNav.GetComponent<RectTransform>();
            if (navRt != null)
            {
                Undo.RecordObject(navRt, "Flush Bottom Nav");
                navRt.anchorMin = new Vector2(0f, 0f);
                navRt.anchorMax = new Vector2(1f, 0.088f);
                navRt.offsetMin = Vector2.zero;
                navRt.offsetMax = Vector2.zero;
                EditorUtility.SetDirty(navRt);
            }

            Image navBg = bottomNav.GetComponent<Image>();
            if (navBg != null)
            {
                Undo.RecordObject(navBg, "Dark Navy Bottom Nav");
                navBg.color = ColBottomBarBg;
                EditorUtility.SetDirty(navBg);
            }

            // 5. sekme: Harita (alt bara tasindi)
            Transform washTab = FindFirst(bottomNav, "Btn_Tab_CarWash", "Tab_CarWash");
            if (washTab == null && bottomNav.childCount >= 5)
            {
                washTab = bottomNav.GetChild(4);
            }

            if (washTab != null)
            {
                Undo.RecordObject(washTab.gameObject, "Show Harita tab");
                washTab.gameObject.SetActive(true);
                EditorUtility.SetDirty(washTab.gameObject);

                Text lbl = washTab.GetComponentInChildren<Text>(true);
                if (lbl != null)
                {
                    Undo.RecordObject(lbl, "Rename 5th tab to Harita");
                    lbl.text = "Haritalar";
                    lbl.color = ColSoftLabel;
                    EditorUtility.SetDirty(lbl);
                }

                Transform iconTr = FindFirst(washTab, "Icon", "Img_Icon");
                Sprite mapSpr = Resources.Load<Sprite>("UI/KenneyIcons/map");
                if (iconTr != null && mapSpr != null)
                {
                    Image iconImg = iconTr.GetComponent<Image>();
                    if (iconImg != null)
                    {
                        Undo.RecordObject(iconImg, "Set Harita Icon");
                        iconImg.sprite = mapSpr;
                        iconImg.color = ColIvory;
                        iconImg.preserveAspect = true;
                        EditorUtility.SetDirty(iconImg);
                    }
                }

                Transform lockOverlay = FindFirst(washTab, "LockOverlay", "Lock_Overlay", "UnlockLockOverlay");
                if (lockOverlay != null)
                {
                    Undo.RecordObject(lockOverlay.gameObject, "Hide Harita Lock");
                    lockOverlay.gameObject.SetActive(false);
                    EditorUtility.SetDirty(lockOverlay.gameObject);
                }
            }

            // Alt bar ikon ve etiket renklerini #FFFFF0 / #E3F2FD yap
            foreach (Transform child in bottomNav)
            {
                Transform iconTr = FindFirst(child, "Icon", "Img_Icon");
                if (iconTr != null)
                {
                    Image ic = iconTr.GetComponent<Image>();
                    if (ic != null)
                    {
                        Undo.RecordObject(ic, "Brighten Nav Icon");
                        ic.color = ColIvory;
                        ic.preserveAspect = true;
                        EditorUtility.SetDirty(ic);
                    }
                }

                Text t = child.GetComponentInChildren<Text>(true);
                if (t != null)
                {
                    Undo.RecordObject(t, "Brighten Nav Label");
                    t.color = ColSoftLabel;
                    EditorUtility.SetDirty(t);
                }
            }
        }

        private static Transform FindFirst(Transform parent, params string[] names)
        {
            if (parent == null) return null;
            for (int i = 0; i < names.Length; i++)
            {
                Transform found = parent.Find(names[i]);
                if (found != null) return found;
            }
            return null;
        }
    }
}
