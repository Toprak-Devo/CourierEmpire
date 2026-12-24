using UnityEditor;
using UnityEngine;
using CourierEmpire.CarWash;
using CourierEmpire.Economy;
using CourierEmpire.Save;
using CourierEmpire.UI;
using CourierEmpire.Vehicles;

namespace CourierEmpire.EditorTools
{
    public class CourierEmpireAdminWindow : EditorWindow
    {
        private const string BALANCE_ASSET_PATH = "Assets/Data/Upgrades/DefaultGameBalance.asset";
        private const string CARWASH_ASSET_PATH = "Assets/Data/Upgrades/DefaultCarWashConfig.asset";

        private GameBalanceConfig _balance;
        private SerializedObject _serializedBalance;
        private CarWashConfig _carWashConfig;
        private SerializedObject _serializedCarWash;
        private Vector2 _scrollPos;
        private int _selectedTab;

        private readonly string[] _tabs = { "Genel Denge", "Oto Yikama", "Canli Test" };

        [MenuItem("Courier Empire/Oyun Yonetim Paneli (Admin)", priority = 0)]
        public static void ShowWindow()
        {
            var win = GetWindow<CourierEmpireAdminWindow>("Courier Empire Admin");
            win.minSize = new Vector2(440f, 520f);
            win.Show();
        }

        private void OnEnable()
        {
            LoadAssets();
        }

        private void LoadAssets()
        {
            _balance = AssetDatabase.LoadAssetAtPath<GameBalanceConfig>(BALANCE_ASSET_PATH);
            _serializedBalance = _balance != null ? new SerializedObject(_balance) : null;

            _carWashConfig = AssetDatabase.LoadAssetAtPath<CarWashConfig>(CARWASH_ASSET_PATH);
            _serializedCarWash = _carWashConfig != null ? new SerializedObject(_carWashConfig) : null;
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(6);
            GUIStyle headerStyle = new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter
            };
            EditorGUILayout.LabelField("COURIER EMPIRE — YONETIM PANELI", headerStyle);
            EditorGUILayout.Space(6);

            _selectedTab = GUILayout.Toolbar(_selectedTab, _tabs, GUILayout.Height(26));
            EditorGUILayout.Space(8);

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);
            if (_selectedTab == 0) DrawBalanceTab();
            else if (_selectedTab == 1) DrawCarWashTab();
            else DrawLiveTestTab();
            EditorGUILayout.EndScrollView();
        }

        private void DrawBalanceTab()
        {
            if (_balance == null || _serializedBalance == null) LoadAssets();
            if (_balance == null)
            {
                EditorGUILayout.HelpBox($"Denge dosyasi bulunamadi: {BALANCE_ASSET_PATH}", MessageType.Warning);
                return;
            }

            DrawSerializedInspector(_serializedBalance, _balance, "Tek merkezi ekonomi denge dosyasi (DefaultGameBalance.asset).");
        }

        private void DrawCarWashTab()
        {
            if (_carWashConfig == null || _serializedCarWash == null) LoadAssets();
            if (_carWashConfig == null)
            {
                EditorGUILayout.HelpBox("DefaultCarWashConfig.asset henuz olusturulmamis.", MessageType.Info);
                if (GUILayout.Button("DefaultCarWashConfig.asset Olustur ve Sahneye Bagla", GUILayout.Height(32)))
                {
                    ProjectValidator.EnsureCarWashSetupInScene();
                    LoadAssets();
                }
                return;
            }

            DrawSerializedInspector(_serializedCarWash, _carWashConfig, "Oto Yikama bina, peron, personel, kirlilik ve gider ayarlari.");
        }

        private static void DrawSerializedInspector(SerializedObject so, Object target, string infoText)
        {
            so.Update();
            EditorGUILayout.HelpBox(infoText, MessageType.Info);

            SerializedProperty prop = so.GetIterator();
            bool enterChildren = true;
            while (prop.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (prop.name == "m_Script") continue;
                EditorGUILayout.PropertyField(prop, true);
            }

            if (so.ApplyModifiedProperties())
            {
                EditorUtility.SetDirty(target);
                AssetDatabase.SaveAssets();
            }
        }

        private void DrawLiveTestTab()
        {
            EditorGUILayout.LabelField("Canli Test Araclari (Play Modu)", EditorStyles.boldLabel);
            if (!Application.isPlaying)
            {
                EditorGUILayout.HelpBox("Canli test butonlari Play modunda aktif olur.", MessageType.Info);
            }

            GUI.enabled = Application.isPlaying;
            if (GUILayout.Button("+ ₺10.000 Para Ekle", GUILayout.Height(30)))
            {
                EconomyManager.Instance?.AddMoney(10000);
                UIManager.Instance?.RefreshAllUI();
            }
            if (GUILayout.Button("+ 50 Elmas Ekle", GUILayout.Height(30)))
            {
                EconomyManager.Instance?.AddGems(50);
                UIManager.Instance?.RefreshAllUI();
            }
            if (GUILayout.Button("Sofor Aday Havuzunu Yenile", GUILayout.Height(30)))
            {
                FleetManager.Instance?.RefreshCandidatePool();
            }
            if (GUILayout.Button("Tum Araclari %85 Kirlet (Oto Yikama Testi)", GUILayout.Height(30)))
            {
                if (FleetManager.Instance != null && CarWashManager.Instance != null)
                {
                    foreach (var v in FleetManager.Instance.OwnedVehicles)
                    {
                        CarWashManager.Instance.AddVehicleDirt(v.unitId, 85f, allowAutoEnqueue: true);
                    }
                    UIManager.Instance?.RefreshAllUI();
                }
            }
            if (GUILayout.Button("2 Saat Offline Kazanc & Oto Yikama Simule Et", GUILayout.Height(30)))
            {
                OfflineManager.Instance?.SimulateTwoHoursOffline();
            }
            GUI.enabled = true;

            EditorGUILayout.Space(12);
            GUI.backgroundColor = new Color(0.90f, 0.30f, 0.30f, 1f);
            if (GUILayout.Button("TUM KAYITLI OYUN VERISINI SIFIRLA", GUILayout.Height(32)))
            {
                if (EditorUtility.DisplayDialog("Kaydi Sifirla", "Tum JSON kayitlari ve PlayerPrefs verileri silinecek. Emin misin?", "Evet, Sil", "Iptal"))
                {
                    if (Application.isPlaying && SaveManager.Instance != null)
                    {
                        SaveManager.Instance.ResetSaveData();
                    }
                    else
                    {
                        string p = Application.persistentDataPath;
                        TryDeleteFile(System.IO.Path.Combine(p, "courier_empire_save.json"));
                        TryDeleteFile(System.IO.Path.Combine(p, "courier_empire_save.bak"));
                        TryDeleteFile(System.IO.Path.Combine(p, "courier_empire_save.tmp"));
                        PlayerPrefs.DeleteAll();
                        PlayerPrefs.Save();
                    }
                    Debug.Log("[Admin Panel] Tum kayit verileri temizlendi.");
                }
            }
            GUI.backgroundColor = Color.white;
        }

        private static void TryDeleteFile(string path)
        {
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        }
    }
}
