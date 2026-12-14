using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using CourierEmpire.Progression;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// Manuel calisan Progression kurulum ve Play-Mode QA test araci.
    /// Otomatik [InitializeOnLoad] icermez; yalnizca kullanici menuden calistirdiginda sahneyi kurar.
    /// </summary>
    public static class ProgressionSetupEditor
    {
        private const string GameScenePath = "Assets/Scenes/02_Game/02_Game.unity";
        private const string ConfigAssetPath = "Assets/Data/Progression/DefaultProgressionConfig.asset";
        private const string PanelSettingsPath = "Assets/UI/CourierEmpire/Home/HomePanelSettings.asset";
        private const string OverlayUxmlPath = "Assets/UI/CourierEmpire/Progression/ProgressionOverlay.uxml";

        [MenuItem("Tools/Courier Empire/Progression/Setup Progression System & UI Toolkit in 02_Game", priority = 10)]
        public static void SetupProgressionInGameScene()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Play Mode Aktif", "Kurulumu çalıştırmak için önce Play Mode'dan çıkın.", "Tamam");
                return;
            }

            // 1. DefaultProgressionConfig ScriptableObject'i olustur veya yukle
            ProgressionConfig config = EnsureDefaultConfigAsset();

            // 2. 02_Game sahnesini ac
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != GameScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                activeScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            }

            // 3. ProgressionHub yoneticilerini kur
            Transform managersRoot = FindRootObject(activeScene, "--- MANAGERS ---");
            GameObject hubGo = FindChildOrSceneObject(managersRoot, "ProgressionHub");
            if (hubGo == null)
            {
                hubGo = new GameObject("ProgressionHub");
                Undo.RegisterCreatedObjectUndo(hubGo, "Create ProgressionHub");
                if (managersRoot != null) hubGo.transform.SetParent(managersRoot, false);
            }

            PlayerLevelSystem levelSys = EnsureComponent<PlayerLevelSystem>(hubGo);
            EnsureComponent<ExperienceManager>(hubGo);
            EnsureComponent<UnlockManager>(hubGo);
            EnsureComponent<BusinessManager>(hubGo);
            EnsureComponent<RegionQuestManager>(hubGo);

            // Config referansini Inspector'a bagla
            var soLvl = new SerializedObject(levelSys);
            SerializedProperty cfgProp = soLvl.FindProperty("config");
            if (cfgProp != null)
            {
                cfgProp.objectReferenceValue = config;
                soLvl.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(levelSys);
            }

            // 4. UI Toolkit Overlay (UIDocument + ProgressionUIController) kur
            GameObject overlayGo = FindRootObject(activeScene, "Progression_UIToolkit_Overlay")?.gameObject;
            if (overlayGo == null)
            {
                overlayGo = new GameObject("Progression_UIToolkit_Overlay");
                Undo.RegisterCreatedObjectUndo(overlayGo, "Create Progression_UIToolkit_Overlay");
            }

            UIDocument uiDoc = EnsureComponent<UIDocument>(overlayGo);
            EnsureComponent<ProgressionUIController>(overlayGo);

            PanelSettings panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            VisualTreeAsset uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(OverlayUxmlPath);

            if (panelSettings == null)
                Debug.LogWarning($"[ProgressionSetupEditor] PanelSettings bulunamadi: {PanelSettingsPath}");
            if (uxml == null)
                Debug.LogWarning($"[ProgressionSetupEditor] ProgressionOverlay.uxml bulunamadi: {OverlayUxmlPath}");

            uiDoc.panelSettings = panelSettings;
            uiDoc.visualTreeAsset = uxml;
            uiDoc.sortingOrder = 40f;
            EditorUtility.SetDirty(uiDoc);

            // 5. Sahneyi kaydet
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            AssetDatabase.SaveAssets();

            Debug.Log("[ProgressionSetupEditor] Progression sistemi (7 Bolge, 18 Ozellik, 8 Isletme, Bolge Gorevleri) ve UI Toolkit overlay 02_Game.unity sahnesine basariyla baglandi!");
            EditorUtility.DisplayDialog(
                "Progression Kurulumu Tamamlandı",
                "02_Game.unity güncellendi:\n\n" +
                "• DefaultProgressionConfig.asset oluşturuldu/bağlandı\n" +
                "• ProgressionHub (Level, XP, Unlock, Business, RegionQuest) eklendi\n" +
                "• Progression_UIToolkit_Overlay (UIDocument, sortingOrder=40) eklendi\n\n" +
                "Play'e basıp sağ alttaki 'HARİTA' butonuna tıklayarak test edebilirsiniz.",
                "Harika!");
        }

        [MenuItem("Tools/Courier Empire/Progression/QA: +500 XP Ekle (Play Mode)", priority = 30)]
        public static void DebugAdd500Xp()
        {
            if (!EditorApplication.isPlaying || PlayerLevelSystem.Instance == null)
            {
                Debug.LogWarning("[ProgressionSetupEditor] Bu test komutu yalnizca Play Mode aktifken calisir.");
                return;
            }
            PlayerLevelSystem.Instance.AddXp(500, "editor_qa");
            Debug.Log($"[QA] +500 XP eklendi -> Sv.{PlayerLevelSystem.Instance.CurrentLevel} ({PlayerLevelSystem.Instance.CurrentRank.titleTR})");
        }

        [MenuItem("Tools/Courier Empire/Progression/QA: +1 Seviye Atla (Play Mode)", priority = 31)]
        public static void DebugLevelUpOnce()
        {
            if (!EditorApplication.isPlaying || PlayerLevelSystem.Instance == null)
            {
                Debug.LogWarning("[ProgressionSetupEditor] Bu test komutu yalnizca Play Mode aktifken calisir.");
                return;
            }
            int needed = Mathf.Max(1, PlayerLevelSystem.Instance.XpToNextLevel - PlayerLevelSystem.Instance.CurrentXp);
            PlayerLevelSystem.Instance.AddXp(needed, "editor_qa_lvl");
            Debug.Log($"[QA] Seviye atlandi -> Sv.{PlayerLevelSystem.Instance.CurrentLevel} ({PlayerLevelSystem.Instance.CurrentRank.titleTR})");
        }

        [MenuItem("Tools/Courier Empire/Progression/QA: +5 Seviye Atla (Play Mode)", priority = 32)]
        public static void DebugLevelUpFive()
        {
            if (!EditorApplication.isPlaying || PlayerLevelSystem.Instance == null)
            {
                Debug.LogWarning("[ProgressionSetupEditor] Bu test komutu yalnizca Play Mode aktifken calisir.");
                return;
            }
            for (int i = 0; i < 5; i++)
            {
                int needed = Mathf.Max(1, PlayerLevelSystem.Instance.XpToNextLevel - PlayerLevelSystem.Instance.CurrentXp);
                PlayerLevelSystem.Instance.AddXp(needed, "editor_qa_lvl5");
            }
            Debug.Log($"[QA] +5 seviye atlandi -> Sv.{PlayerLevelSystem.Instance.CurrentLevel} ({PlayerLevelSystem.Instance.CurrentRank.titleTR})");
        }

        private static ProgressionConfig EnsureDefaultConfigAsset()
        {
            ProgressionConfig existing = AssetDatabase.LoadAssetAtPath<ProgressionConfig>(ConfigAssetPath);
            if (existing != null)
            {
                if (existing.regions == null || existing.regions.Count == 0)
                {
                    existing.PopulateDefaults();
                    EditorUtility.SetDirty(existing);
                    AssetDatabase.SaveAssets();
                }
                return existing;
            }

            string dir = Path.GetDirectoryName(ConfigAssetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            ProgressionConfig cfg = ScriptableObject.CreateInstance<ProgressionConfig>();
            cfg.PopulateDefaults();
            AssetDatabase.CreateAsset(cfg, ConfigAssetPath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return cfg;
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T comp = go.GetComponent<T>();
            if (comp == null) comp = Undo.AddComponent<T>(go);
            return comp;
        }

        private static Transform FindRootObject(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == name) return roots[i].transform;
            }
            return null;
        }

        private static GameObject FindChildOrSceneObject(Transform parent, string name)
        {
            if (parent != null)
            {
                Transform child = parent.Find(name);
                if (child != null) return child.gameObject;
            }
            return GameObject.Find(name);
        }
    }
}
