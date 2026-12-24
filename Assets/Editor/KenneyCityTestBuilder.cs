using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using CourierEmpire.UI;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// Kenney City Kit Commercial + Roads (yalnizca FBX) modellerinden URP materyalleri,
    /// kategorize prefablar, 1080x1080 RenderTexture ve izole Assets/Scenes/CityTest.unity sahnesini kurar.
    /// Ana oyun sahnesi 02_Game.unity'ye hic dokunmaz. Yalnizca manuel menu komutuyla calisir.
    /// </summary>
    public static class KenneyCityTestBuilder
    {
        private const string CommercialFbxDir = "Assets/Art/KenneyCity/Source/Models/FBX format";
        private const string CommercialColormapPath = "Assets/Art/KenneyCity/Source/Models/FBX format/Textures/colormap.png";

        private const string RoadsFbxDir = "Assets/Art/KenneyCity/Source/Roads/kenney_city-kit-roads/Models/FBX format";
        private const string RoadsColormapPath = "Assets/Art/KenneyCity/Source/Roads/kenney_city-kit-roads/Models/FBX format/Textures/colormap.png";

        private const string MaterialsDir = "Assets/Art/KenneyCity/Materials";
        private const string CommercialMatPath = "Assets/Art/KenneyCity/Materials/Mat_KenneyCommercial_URP.mat";
        private const string RoadsMatPath = "Assets/Art/KenneyCity/Materials/Mat_KenneyRoads_URP.mat";

        private const string PrefabsRoot = "Assets/Prefabs/City";
        private const string PrefabsRoadsDir = "Assets/Prefabs/City/Roads";
        private const string PrefabsBuildingsDir = "Assets/Prefabs/City/Buildings";
        private const string PrefabsPropsDir = "Assets/Prefabs/City/Props";

        private const string RenderTexturePath = "Assets/UI/CourierEmpire/Home/RT_CityPreview.renderTexture";
        private const string PanelSettingsPath = "Assets/UI/CourierEmpire/Home/HomePanelSettings.asset";
        private const string HomeUxmlPath = "Assets/UI/CourierEmpire/Home/HomeScreen.uxml";
        private const string CityTestScenePath = "Assets/Scenes/CityTest.unity";

        [MenuItem("Courier Empire/Arayuz & Kurulum/Kenney City Test Olustur", priority = 23)]
        public static void BuildAndOpenCityTest()
        {
            BuildAll(openSceneAfterBuild: true);
        }

        public static void BuildAll(bool openSceneAfterBuild)
        {
            EnsureDir(MaterialsDir);
            EnsureDir(PrefabsRoadsDir);
            EnsureDir(PrefabsBuildingsDir);
            EnsureDir(PrefabsPropsDir);
            EnsureDir("Assets/Scenes");

            // 1. URP/Lit materyalleri (Smoothness = 0, Metallic = 0, Base Map = colormap.png)
            Material commercialMat = CreateOrUpdateUrpMaterial(CommercialMatPath, CommercialColormapPath);
            Material roadsMat = CreateOrUpdateUrpMaterial(RoadsMatPath, RoadsColormapPath);

            if (commercialMat == null || roadsMat == null)
            {
                Debug.LogError("[KenneyCityTestBuilder] URP materyalleri veya colormap.png yuklenemedi.");
                return;
            }

            // 2. Kategorize Prefablar (yalnizca FBX)
            var roadPrefabs = BuildCategoryPrefabs(RoadsFbxDir, PrefabsRoadsDir, roadsMat, new[]
            {
                "road-straight", "road-bend", "road-intersection", "road-crossroad",
                "road-crossing", "road-end-round", "tile-low"
            });

            var buildingPrefabs = BuildCategoryPrefabs(CommercialFbxDir, PrefabsBuildingsDir, commercialMat, new[]
            {
                "building-a", "building-b", "building-c", "building-d",
                "building-e", "building-f", "building-g", "building-h",
                "building-i", "building-j", "building-k", "building-l",
                "building-skyscraper-a", "building-skyscraper-b"
            });

            var propPrefabs = new Dictionary<string, GameObject>();
            foreach (var kv in BuildCategoryPrefabs(RoadsFbxDir, PrefabsPropsDir, roadsMat, new[]
            {
                "light-curved", "light-square", "traffic-light", "road-sign-stop", "dumpster"
            })) propPrefabs[kv.Key] = kv.Value;

            foreach (var kv in BuildCategoryPrefabs(CommercialFbxDir, PrefabsPropsDir, commercialMat, new[]
            {
                "detail-awning", "detail-parasol-a", "detail-parasol-b"
            })) propPrefabs[kv.Key] = kv.Value;

            // 3. 1080x1080 RenderTexture
            RenderTexture cityRt = CreateOrUpdateRenderTexture(RenderTexturePath, 1080, 1080);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 4. Izole CityTest.unity sahnesini kur (02_Game.unity'ye hic dokunmadan Additive olusturup kaydeder)
            Scene cityScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            Scene prevActive = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(cityScene);

            try
            {
                PopulateCityTestScene(roadPrefabs, buildingPrefabs, propPrefabs, cityRt);
                EditorSceneManager.SaveScene(cityScene, CityTestScenePath);
                Debug.Log($"[KenneyCityTestBuilder] {CityTestScenePath} basariyla olusturuldu! Prefab sayisi: Yol={roadPrefabs.Count}, Bina={buildingPrefabs.Count}, Prop={propPrefabs.Count}");
            }
            finally
            {
                if (prevActive.IsValid()) SceneManager.SetActiveScene(prevActive);
                EditorSceneManager.CloseScene(cityScene, true);
            }

            if (openSceneAfterBuild)
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(CityTestScenePath, OpenSceneMode.Single);
                }
            }
        }

        private static Material CreateOrUpdateUrpMaterial(string matPath, string texturePath)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[KenneyCityTestBuilder] 'Universal Render Pipeline/Lit' shader bulunamadi!");
                return null;
            }

            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null)
            {
                Debug.LogWarning($"[KenneyCityTestBuilder] Doku bulunamadi: {texturePath}");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = urpLit;
            }

            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0f);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Dictionary<string, GameObject> BuildCategoryPrefabs(string fbxDir, string outDir, Material sharedMat, string[] modelNames)
        {
            var result = new Dictionary<string, GameObject>();
            for (int i = 0; i < modelNames.Length; i++)
            {
                string name = modelNames[i];
                string fbxPath = $"{fbxDir}/{name}.fbx";
                GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbxAsset == null)
                {
                    Debug.LogWarning($"[KenneyCityTestBuilder] FBX bulunamadi: {fbxPath}");
                    continue;
                }

                string prefabPath = $"{outDir}/{name}.prefab";
                GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
                temp.name = name;

                // Tum alt MeshRenderer'lara tek URP materyalini bagla (pembe/gri model kalmasin)
                MeshRenderer[] renderers = temp.GetComponentsInChildren<MeshRenderer>(true);
                for (int r = 0; r < renderers.Length; r++)
                {
                    int slotCount = Mathf.Max(1, renderers[r].sharedMaterials.Length);
                    Material[] mats = new Material[slotCount];
                    for (int m = 0; m < slotCount; m++) mats[m] = sharedMat;
                    renderers[r].sharedMaterials = mats;
                }

                GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
                Object.DestroyImmediate(temp);
                if (savedPrefab != null) result[name] = savedPrefab;
            }
            return result;
        }

        private static RenderTexture CreateOrUpdateRenderTexture(string path, int width, int height)
        {
            RenderTexture rt = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            if (rt == null)
            {
                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
                {
                    name = "RT_CityPreview",
                    antiAliasing = 2,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                AssetDatabase.CreateAsset(rt, path);
            }
            else
            {
                rt.width = width;
                rt.height = height;
                EditorUtility.SetDirty(rt);
            }
            return rt;
        }

        private static void PopulateCityTestScene(
            Dictionary<string, GameObject> roads,
            Dictionary<string, GameObject> buildings,
            Dictionary<string, GameObject> props,
            RenderTexture cityRt)
        {
            // 1. Tek yumusak gun isigi (mobil performans dostu)
            GameObject lightGo = new GameObject("Directional Light");
            Light dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(1.0f, 0.96f, 0.89f, 1f);
            dirLight.intensity = 1.25f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            // 2. Izgara boyutunu gercek FBX olcusunden olc (parcalar tam otursun)
            float tileSize = MeasureTileSize(roads.ContainsKey("road-straight") ? roads["road-straight"] : null);
            const int gridSize = 6;
            float halfOffset = (gridSize - 1) * 0.5f * tileSize;

            GameObject cityRoot = new GameObject("--- KENNEY_TOY_CITY ---");

            // 6x6 Toy City duzeni:
            // R = Yol, B = Bina arsasi (tile-low + Commercial bina)
            // Satir 0 & 5 + Sutun 0 & 5 cevre yolu + Satir 2 & Sutun 3 ic bulvar (temiz sehir adalari)
            bool[,] isRoad = new bool[gridSize, gridSize];
            for (int x = 0; x < gridSize; x++)
            {
                for (int z = 0; z < gridSize; z++)
                {
                    isRoad[x, z] = (x == 0 || x == gridSize - 1 || z == 0 || z == gridSize - 1 || x == 3 || z == 2);
                }
            }

            List<GameObject> bldgList = new List<GameObject>(buildings.Values);
            int bldgCursor = 0;

            for (int x = 0; x < gridSize; x++)
            {
                for (int z = 0; z < gridSize; z++)
                {
                    Vector3 cellPos = new Vector3(x * tileSize - halfOffset, 0f, z * tileSize - halfOffset);

                    if (isRoad[x, z])
                    {
                        PlaceMatchedRoadPiece(cityRoot.transform, roads, isRoad, x, z, gridSize, cellPos);
                    }
                    else
                    {
                        // Taban zemin parcasi (tile-low)
                        if (roads.TryGetValue("tile-low", out GameObject groundPrefab))
                        {
                            GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(groundPrefab, cityRoot.transform);
                            g.transform.position = cellPos;
                            g.name = $"Tile_{x}_{z}";
                        }

                        // Yol kenarina bakan Kenney Commercial binasi
                        if (bldgList.Count > 0)
                        {
                            GameObject bPrefab = bldgList[bldgCursor % bldgList.Count];
                            bldgCursor++;

                            GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(bPrefab, cityRoot.transform);
                            b.transform.position = cellPos;
                            b.transform.rotation = Quaternion.Euler(0f, GetBuildingFacingYaw(isRoad, x, z, gridSize), 0f);
                            b.name = $"Building_{x}_{z}_{bPrefab.name}";

                            // Yola bakan kenara ufak sokak lambasi / semsiye detayi
                            if ((x + z) % 2 == 0 && props.TryGetValue("light-curved", out GameObject lampPrefab))
                            {
                                GameObject lamp = (GameObject)PrefabUtility.InstantiatePrefab(lampPrefab, cityRoot.transform);
                                lamp.transform.position = cellPos + new Vector3(tileSize * 0.42f, 0f, tileSize * 0.42f);
                                lamp.name = $"Lamp_{x}_{z}";
                            }
                        }
                    }
                }
            }

            // Kavsaklara trafik isigi detayi
            if (props.TryGetValue("traffic-light", out GameObject tlPrefab))
            {
                Vector3 crossCenter = new Vector3(3 * tileSize - halfOffset, 0f, 2 * tileSize - halfOffset);
                GameObject tl = (GameObject)PrefabUtility.InstantiatePrefab(tlPrefab, cityRoot.transform);
                tl.transform.position = crossCenter + new Vector3(tileSize * 0.45f, 0f, tileSize * 0.45f);
                tl.name = "TrafficLight_Center";
            }

            // 3. Sehir Kamerasi (Orthographic, Izometrik X:30 Y:45, RenderTexture 1080x1080)
            GameObject cityCamGo = new GameObject("CityCamera");
            Camera cityCam = cityCamGo.AddComponent<Camera>();
            cityCam.orthographic = true;
            cityCam.orthographicSize = gridSize * tileSize * 0.56f;
            cityCam.nearClipPlane = 0.1f;
            cityCam.farClipPlane = 200f;
            cityCam.clearFlags = CameraClearFlags.SolidColor;
            cityCam.backgroundColor = new Color(0.745f, 0.925f, 0.910f, 1f); // Toy City yumusak turkuaz
            cityCam.targetTexture = cityRt;
            cityCam.depth = -2;

            cityCamGo.transform.rotation = Quaternion.Euler(30f, 45f, 0f);
            cityCamGo.transform.position = -cityCamGo.transform.forward * (gridSize * tileSize * 3.2f) + new Vector3(0f, tileSize * 0.4f, 0f);

            UniversalAdditionalCameraData cityCamUrp = cityCamGo.AddComponent<UniversalAdditionalCameraData>();
            cityCamUrp.renderShadows = true;

            // 4. Ana Ekran UI Kamerasi (ekrani kremle temizler, UIDocument ustune cizer)
            GameObject uiCamGo = new GameObject("Main Camera");
            uiCamGo.tag = "MainCamera";
            Camera uiCam = uiCamGo.AddComponent<Camera>();
            uiCam.clearFlags = CameraClearFlags.SolidColor;
            uiCam.backgroundColor = new Color(1.0f, 0.969f, 0.910f, 1f); // Toy City krem
            uiCam.cullingMask = 0; // Sadece temizleme (3D dunyayi CityCamera RT'ye cizer)
            uiCam.depth = 0;
            uiCamGo.AddComponent<AudioListener>();
            uiCamGo.AddComponent<UniversalAdditionalCameraData>();

            // 5. UI Toolkit Ana Ekran (UIDocument + HomePanelSettings + HomeScreen.uxml + Controller + Presenter)
            GameObject uiDocGo = new GameObject("HomeScreen_UIDocument");
            uiDocGo.layer = 5;

            UIDocument uiDoc = uiDocGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            uiDoc.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(HomeUxmlPath);

            CourierEmpireHomeController controller = uiDocGo.AddComponent<CourierEmpireHomeController>();
            SerializedObject soCtrl = new SerializedObject(controller);
            SerializedProperty rtProp = soCtrl.FindProperty("cityTexture");
            if (rtProp != null)
            {
                rtProp.objectReferenceValue = cityRt;
                soCtrl.ApplyModifiedPropertiesWithoutUndo();
            }

            uiDocGo.AddComponent<CourierEmpireHomePresenter>();
        }

        private static float MeasureTileSize(GameObject straightRoadPrefab)
        {
            if (straightRoadPrefab == null) return 1f;
            GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(straightRoadPrefab);
            Bounds b = new Bounds(temp.transform.position, Vector3.zero);
            Renderer[] rends = temp.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                if (i == 0) b = rends[i].bounds;
                else b.Encapsulate(rends[i].bounds);
            }
            Object.DestroyImmediate(temp);
            float measured = Mathf.Max(b.size.x, b.size.z);
            return measured > 0.1f ? Mathf.Round(measured * 100f) / 100f : 1f;
        }

        private static void PlaceMatchedRoadPiece(
            Transform parent,
            Dictionary<string, GameObject> roads,
            bool[,] grid,
            int x,
            int z,
            int size,
            Vector3 pos)
        {
            bool n = (z + 1 < size) && grid[x, z + 1];
            bool s = (z - 1 >= 0) && grid[x, z - 1];
            bool e = (x + 1 < size) && grid[x + 1, z];
            bool w = (x - 1 >= 0) && grid[x - 1, z];

            int count = (n ? 1 : 0) + (s ? 1 : 0) + (e ? 1 : 0) + (w ? 1 : 0);
            string key = "road-straight";
            float yaw = 0f;

            if (count == 4)
            {
                key = "road-crossroad";
                yaw = 0f;
            }
            else if (count == 3)
            {
                key = "road-intersection";
                // Eksik kenara gore T-kavsak yonu
                if (!s) yaw = 0f;
                else if (!w) yaw = 90f;
                else if (!n) yaw = 180f;
                else yaw = 270f;
            }
            else if (count == 2)
            {
                if (n && s)
                {
                    key = (z == 1 || z == 4) && roads.ContainsKey("road-crossing") ? "road-crossing" : "road-straight";
                    yaw = 0f;
                }
                else if (e && w)
                {
                    key = (x == 1 || x == 4) && roads.ContainsKey("road-crossing") ? "road-crossing" : "road-straight";
                    yaw = 90f;
                }
                else
                {
                    key = "road-bend";
                    if (n && e) yaw = 0f;
                    else if (e && s) yaw = 90f;
                    else if (s && w) yaw = 180f;
                    else yaw = 270f;
                }
            }
            else
            {
                key = roads.ContainsKey("road-end-round") ? "road-end-round" : "road-straight";
                if (n) yaw = 0f;
                else if (e) yaw = 90f;
                else if (s) yaw = 180f;
                else yaw = 270f;
            }

            if (!roads.TryGetValue(key, out GameObject prefab))
                roads.TryGetValue("road-straight", out prefab);

            if (prefab == null) return;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.name = $"Road_{x}_{z}_{key}";
        }

        private static float GetBuildingFacingYaw(bool[,] isRoad, int x, int z, int size)
        {
            if (z - 1 >= 0 && isRoad[x, z - 1]) return 0f;
            if (x - 1 >= 0 && isRoad[x - 1, z]) return 90f;
            if (z + 1 < size && isRoad[x, z + 1]) return 180f;
            if (x + 1 < size && isRoad[x + 1, z]) return 270f;
            return 0f;
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }
    }
}
