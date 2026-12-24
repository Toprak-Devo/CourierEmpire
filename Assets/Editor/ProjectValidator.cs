using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CourierEmpire.CarWash;
using CourierEmpire.Core;
using CourierEmpire.Economy;
using CourierEmpire.Regions;
using CourierEmpire.Save;
using CourierEmpire.Vehicles;

namespace CourierEmpire.EditorTools
{
    public static class ProjectValidator
    {
        private const string CARWASH_CONFIG_PATH = "Assets/Data/Upgrades/DefaultCarWashConfig.asset";
        private const string UI_HOME_TEST_SCENE_PATH = "Assets/Scenes/UI_HomeTest/UI_HomeTest.unity";

        [MenuItem("Courier Empire/Arayuz & Kurulum/UI Toolkit Test Sahnesini Ac", priority = 22)]
        public static void OpenUIToolkitHomeTestScene()
        {
            if (!File.Exists(UI_HOME_TEST_SCENE_PATH))
            {
                Debug.LogError($"[Validator] Test sahnesi bulunamadi: {UI_HOME_TEST_SCENE_PATH}");
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(UI_HOME_TEST_SCENE_PATH, OpenSceneMode.Single);
                Debug.Log("[Validator] UI_HomeTest.unity sahnesi acildi.");
            }
        }

        [MenuItem("Courier Empire/Binalar & Sahne/Oto Yikama Config Olustur ve Bagla", priority = 12)]
        public static void EnsureCarWashSetupInScene()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[Validator] Bu islem Play Mode disinda (Edit Mode) calistirilmalidir.");
                return;
            }

            if (!Directory.Exists("Assets/Data/Upgrades"))
                Directory.CreateDirectory("Assets/Data/Upgrades");

            CarWashConfig cfg = AssetDatabase.LoadAssetAtPath<CarWashConfig>(CARWASH_CONFIG_PATH);
            if (cfg == null)
            {
                cfg = ScriptableObject.CreateInstance<CarWashConfig>();
                AssetDatabase.CreateAsset(cfg, CARWASH_CONFIG_PATH);
                AssetDatabase.SaveAssets();
            }

            SaveManager saveMgr = Object.FindAnyObjectByType<SaveManager>();
            if (saveMgr != null)
            {
                CarWashManager cw = saveMgr.GetComponent<CarWashManager>();
                if (cw == null) cw = saveMgr.gameObject.AddComponent<CarWashManager>();
                SerializedObject so = new SerializedObject(cw);
                SerializedProperty cfgProp = so.FindProperty("config");
                if (cfgProp != null)
                {
                    cfgProp.objectReferenceValue = cfg;
                    so.ApplyModifiedProperties();
                }
                EditorUtility.SetDirty(cw);
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                EditorSceneManager.SaveOpenScenes();
                Debug.Log("[Validator] CarWashManager ve DefaultCarWashConfig.asset basariyla sahneye baglandi.");
            }
        }

        [MenuItem("Courier Empire/Proje Saglik Kontrolu", priority = 60)]
        public static void ValidateActiveScene()
        {
            int issues = 0;

            if (EditorBuildSettings.scenes.Length == 0 || !EditorBuildSettings.scenes[0].enabled)
            {
                Debug.LogError("[Validator] Build Settings icinde aktif baslangic sahnesi yok!");
                issues++;
            }

            GameObject[] allObjects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
            for (int i = 0; i < allObjects.Length; i++)
            {
                Component[] comps = allObjects[i].GetComponents<Component>();
                for (int c = 0; c < comps.Length; c++)
                {
                    if (comps[c] == null)
                    {
                        Debug.LogError($"[Validator] Missing Script: {allObjects[i].name}", allObjects[i]);
                        issues++;
                    }
                }
            }

            EconomyManager eco = Object.FindAnyObjectByType<EconomyManager>();
            if (eco == null || eco.Balance == null)
            {
                Debug.LogWarning("[Validator] EconomyManager veya GameBalanceConfig referansi eksik.");
                issues++;
            }

            RegionManager reg = Object.FindAnyObjectByType<RegionManager>();
            if (reg != null && reg.TotalRegionBonusMultiplier < 1f)
            {
                Debug.LogError($"[Validator] RegionManager toplam carpan 1.0'in altinda ({reg.TotalRegionBonusMultiplier})!");
                issues++;
            }

            FleetManager fleet = Object.FindAnyObjectByType<FleetManager>();
            if (fleet != null && fleet.VehicleTiers != null)
            {
                for (int i = 0; i < fleet.VehicleTiers.Count; i++)
                {
                    var t = fleet.VehicleTiers[i];
                    if (t == null || t.vehiclePrefab == null)
                    {
                        Debug.LogError($"[Validator] VehicleTierConfig #{i} veya prefab'i eksik!");
                        issues++;
                    }
                }
            }

            IsometricCameraController cam = Object.FindAnyObjectByType<IsometricCameraController>();
            if (cam == null)
            {
                Debug.LogWarning("[Validator] Sahnede IsometricCameraController bulunamadi.");
                issues++;
            }

            CarWashConfig cwCfg = AssetDatabase.LoadAssetAtPath<CarWashConfig>(CARWASH_CONFIG_PATH);
            if (cwCfg == null)
            {
                Debug.LogWarning("[Validator] DefaultCarWashConfig.asset yok. 'Oto Yikama Config Olustur ve Bagla' calistirabilirsiniz.");
            }

            if (issues == 0)
                Debug.Log("[Validator] Tum kontroller basarili — 0 sorun tespit edildi!");
            else
                Debug.LogWarning($"[Validator] Kontrol tamamlandi — {issues} uyari/hata bulundu.");
        }
    }
}
