#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CourierEmpire.EditorTools
{
    public static class EnvironmentPolishSetup
    {
        private const string PROPS_SRC = "Assets/Blenders/Props";
        private const string PROPS_PREFAB_DIR = "Assets/Prefabs/Props";
        private const string ROOT_GROUP_NAME = "Environment_Props";

        [MenuItem("Courier Empire/Apply Stage 4 & 5 Polish")]
        public static void ApplyAllPolish()
        {
            AssetDatabase.Refresh();
            var prefabs = ImportAndBuildPropPrefabs();
            int placedCount = PlacePropsInActiveScene(prefabs);
            ApplyLightingAndShadows();
            int smoothedCount = AuditAndLowerRoadBuildingSmoothness();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            Debug.Log($"[EnvironmentPolishSetup] DONE! Prefabs={prefabs.Count}, PlacedProps={placedCount}, SmoothnessClamped={smoothedCount}");
        }

        private static Dictionary<string, GameObject> ImportAndBuildPropPrefabs()
        {
            Directory.CreateDirectory(PROPS_PREFAB_DIR);
            var result = new Dictionary<string, GameObject>(StringComparer.OrdinalIgnoreCase);

            string[] fbxPaths = Directory.GetFiles(PROPS_SRC, "*.fbx", SearchOption.TopDirectoryOnly)
                .Select(p => p.Replace('\\', '/'))
                .ToArray();

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");

            foreach (string fbxPath in fbxPaths)
            {
                string propName = Path.GetFileNameWithoutExtension(fbxPath);
                GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (modelAsset == null) continue;

                GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
                if (temp == null) continue;
                temp.name = propName;

                // Remove any colliders so vehicles and building clicks are never blocked
                foreach (var col in temp.GetComponentsInChildren<Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);

                // Configure URP Lit material settings & shadows
                foreach (var rend in temp.GetComponentsInChildren<Renderer>(true))
                {
                    rend.shadowCastingMode = ShadowCastingMode.On;
                    rend.receiveShadows = true;

                    var mats = rend.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        var mat = mats[m];
                        if (mat == null) continue;
                        if (urpLit != null && mat.shader != urpLit) mat.shader = urpLit;

                        bool isMetallicPipe = mat.name.IndexOf("Pipe", StringComparison.OrdinalIgnoreCase) >= 0
                                              || mat.name.IndexOf("Flange", StringComparison.OrdinalIgnoreCase) >= 0
                                              || mat.name.IndexOf("Cap", StringComparison.OrdinalIgnoreCase) >= 0;
                        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
                        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", isMetallicPipe ? 0.2f : 0.0f);
                        EditorUtility.SetDirty(mat);
                    }
                }

                string prefabPath = $"{PROPS_PREFAB_DIR}/{propName}.prefab";
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
                UnityEngine.Object.DestroyImmediate(temp);
                if (prefab != null) result[propName] = prefab;
            }

            return result;
        }

        private static int PlacePropsInActiveScene(Dictionary<string, GameObject> prefabs)
        {
            if (prefabs.Count == 0) return 0;

            GameObject existing = GameObject.Find(ROOT_GROUP_NAME);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            GameObject root = new GameObject(ROOT_GROUP_NAME);
            Transform grpRoofs = CreateGroup(root.transform, "Roofs");
            Transform grpFoliage = CreateGroup(root.transform, "Foliage");
            Transform grpDepot = CreateGroup(root.transform, "Depot_Details");
            Transform grpWorkshop = CreateGroup(root.transform, "Workshop_Details");
            Transform grpCurbs = CreateGroup(root.transform, "Curbs");

            int placed = 0;
            System.Random rng = new System.Random(2026);

            // 1. Roof props on flat decorative buildings
            prefabs.TryGetValue("Roof_AC_Unit", out GameObject acPrefab);
            prefabs.TryGetValue("Roof_Vent_Pipe", out GameObject ventPrefab);

            var allRenderers = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            int roofBuildings = 0;
            foreach (var r in allRenderers)
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("building") || n.Contains("block") || n.Contains("apt") || n.Contains("office"))
                {
                    if (n.Contains("custommodel") || n.Contains("warehouse") || n.Contains("depot") || n.Contains("carwash") || n.Contains("workshop") || n.Contains("fuel") || n.Contains("gallery") || n.Contains("cityhq"))
                        continue;

                    Bounds b = r.bounds;
                    if (b.size.y < 2.2f || b.size.x < 2.5f || b.size.z < 2.5f) continue;

                    Vector3 roofPos = new Vector3(b.center.x, b.max.y, b.center.z);
                    if (acPrefab != null && roofBuildings % 2 == 0)
                    {
                        SpawnProp(acPrefab, grpRoofs, roofPos + new Vector3(-0.35f, 0f, 0.25f), Quaternion.Euler(0, 90f * (roofBuildings % 4), 0), Vector3.one);
                        placed++;
                    }
                    if (ventPrefab != null && roofBuildings % 3 == 0)
                    {
                        SpawnProp(ventPrefab, grpRoofs, roofPos + new Vector3(0.55f, 0f, -0.35f), Quaternion.identity, Vector3.one);
                        placed++;
                    }
                    roofBuildings++;
                    if (roofBuildings >= 18) break;
                }
            }

            // 2. Wooden_Pallet_Cargo near Depot & City HQ
            if (prefabs.TryGetValue("Wooden_Pallet_Cargo", out GameObject palletPrefab))
            {
                placed += PlaceAroundNamed(palletPrefab, grpDepot, new[] { "Main_Warehouse", "Warehouse_Building", "CityHQ_CustomModel", "CityHQ" },
                    new[] { new Vector3(-2.6f, 0f, -1.8f), new Vector3(2.5f, 0f, -1.6f) }, 0.95f);
            }

            // 3. Tire_Stack near Workshop & Fuel Station
            if (prefabs.TryGetValue("Tire_Stack", out GameObject tirePrefab))
            {
                placed += PlaceAroundNamed(tirePrefab, grpWorkshop, new[] { "Workshop_CustomModel", "RepairShop", "FuelStation_CustomModel", "FuelStation" },
                    new[] { new Vector3(2.4f, 0f, -1.5f), new Vector3(-2.2f, 0f, -1.4f) }, 1.0f);
            }

            // 4. Bush_Cluster_A in parks / empty corners
            if (prefabs.TryGetValue("Bush_Cluster_A", out GameObject bushPrefab))
            {
                Vector3[] bushSpots =
                {
                    new Vector3(-11.5f, 0f, 6.5f), new Vector3(-9.8f, 0f, 8.2f),
                    new Vector3(11.0f, 0f, 7.5f),  new Vector3(13.2f, 0f, 6.0f),
                    new Vector3(-12.5f, 0f, -7.5f), new Vector3(12.8f, 0f, -8.5f),
                    new Vector3(6.5f, 0f, 11.5f),  new Vector3(-6.2f, 0f, 11.2f)
                };
                foreach (var spot in bushSpots)
                {
                    float s = Mathf.Lerp(0.85f, 1.15f, (float)rng.NextDouble());
                    float ry = (float)rng.NextDouble() * 360f;
                    SpawnProp(bushPrefab, grpFoliage, spot, Quaternion.Euler(0f, ry, 0f), new Vector3(s, s, s));
                    placed++;
                }
            }

            // 5. Curbs around main buildings (Y = 0)
            if (prefabs.TryGetValue("Curb_Straight_2m", out GameObject curbStraight) && prefabs.TryGetValue("Curb_Corner", out GameObject curbCorner))
            {
                string[] mains = { "Main_Warehouse", "Workshop_CustomModel", "CarWash_CustomModel", "AutoGallery_CustomModel", "FuelStation_CustomModel" };
                foreach (string name in mains)
                {
                    GameObject b = GameObject.Find(name);
                    if (b == null) continue;
                    Vector3 c = b.transform.position;
                    SpawnProp(curbStraight, grpCurbs, new Vector3(c.x, 0f, c.z - 3.6f), Quaternion.identity, Vector3.one);
                    SpawnProp(curbCorner, grpCurbs, new Vector3(c.x + 3.2f, 0f, c.z - 3.6f), Quaternion.identity, Vector3.one);
                    placed += 2;
                }
            }

            return placed;
        }

        private static int PlaceAroundNamed(GameObject prefab, Transform parent, string[] targetNames, Vector3[] offsets, float scale)
        {
            int count = 0;
            foreach (string nm in targetNames)
            {
                GameObject go = GameObject.Find(nm);
                if (go == null) continue;
                Vector3 basePos = go.transform.position;
                for (int i = 0; i < offsets.Length; i++)
                {
                    SpawnProp(prefab, parent, new Vector3(basePos.x + offsets[i].x, 0f, basePos.z + offsets[i].z), Quaternion.Euler(0f, i * 25f, 0f), Vector3.one * scale);
                    count++;
                }
            }
            return count;
        }

        private static void SpawnProp(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (inst == null) return;
            inst.transform.position = pos;
            inst.transform.rotation = rot;
            inst.transform.localScale = scale;
        }

        private static Transform CreateGroup(Transform parent, string name)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            return g.transform;
        }

        private static void ApplyLightingAndShadows()
        {
            // Main Directional Light
            Light dirLight = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                .FirstOrDefault(l => l.type == LightType.Directional);
            if (dirLight != null)
            {
                dirLight.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
                if (ColorUtility.TryParseHtmlString("#FFF5E4", out Color warmSun)) dirLight.color = warmSun;
                dirLight.intensity = 1.15f;
                dirLight.shadows = LightShadows.Soft;
                dirLight.shadowStrength = 0.50f;
                EditorUtility.SetDirty(dirLight);
            }

            // Ambient Trilight Gradient
            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (ColorUtility.TryParseHtmlString("#CFE8FF", out Color sky)) RenderSettings.ambientSkyColor = sky;
            if (ColorUtility.TryParseHtmlString("#DCE4EB", out Color eq)) RenderSettings.ambientEquatorColor = eq;
            if (ColorUtility.TryParseHtmlString("#6E7A91", out Color gr)) RenderSettings.ambientGroundColor = gr;

            // Active URP Pipeline Asset shadows
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                var so = new SerializedObject(urp);
                SetPropIfExists(so, "m_MainLightShadowmapResolution", 2048);
                SetPropIfExists(so, "m_ShadowDistance", 130f);
                SetPropIfExists(so, "m_ShadowCascadeCount", 2);
                SetPropIfExists(so, "m_ShadowDepthBias", 0.4f);
                SetPropIfExists(so, "m_ShadowNormalBias", 0.8f);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(urp);
            }

            // SSAO Renderer Feature on Renderer Data assets
            string[] rendererPaths = { "Assets/Settings/Mobile_Renderer.asset", "Assets/Settings/PC_Renderer.asset" };
            foreach (string rPath in rendererPaths)
            {
                var rData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rPath);
                if (rData == null) continue;

                var existingSsao = rData.rendererFeatures.FirstOrDefault(f => f != null && f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"));
                if (existingSsao == null)
                {
                    var ssaoType = Type.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion, Unity.RenderPipelines.Universal.Runtime");
                    if (ssaoType != null)
                    {
                        var feat = ScriptableObject.CreateInstance(ssaoType) as ScriptableRendererFeature;
                        if (feat != null)
                        {
                            feat.name = "ScreenSpaceAmbientOcclusion";
                            AssetDatabase.AddObjectToAsset(feat, rData);
                            rData.rendererFeatures.Add(feat);
                            existingSsao = feat;
                        }
                    }
                }

                if (existingSsao != null)
                {
                    existingSsao.SetActive(true);
                    var fso = new SerializedObject(existingSsao);
                    var settings = fso.FindProperty("m_Settings");
                    if (settings != null)
                    {
                        SetChildIfExists(settings, "Intensity", 0.42f);
                        SetChildIfExists(settings, "Radius", 0.50f);
                        SetChildIfExists(settings, "DirectLightingStrength", 0.15f);
                        SetChildIfExists(settings, "Source", 1); // Depth Normals
                        SetChildIfExists(settings, "AOMethod", 1); // Interleaved Gradient
                    }
                    fso.ApplyModifiedProperties();
                    EditorUtility.SetDirty(existingSsao);
                    rData.SetDirty();
                    EditorUtility.SetDirty(rData);
                }
            }
        }

        private static int AuditAndLowerRoadBuildingSmoothness()
        {
            int count = 0;
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { "Assets" });
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string lower = path.ToLowerInvariant();
                if (!lower.Contains("road") && !lower.Contains("building") && !lower.Contains("asphalt") && !lower.Contains("grass") && !lower.Contains("city"))
                    continue;
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || !mat.HasProperty("_Smoothness")) continue;
                if (mat.GetFloat("_Smoothness") > 0.30f)
                {
                    mat.SetFloat("_Smoothness", 0.15f);
                    EditorUtility.SetDirty(mat);
                    count++;
                }
            }
            return count;
        }

        private static void SetPropIfExists(SerializedObject so, string name, float val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = val;
        }

        private static void SetPropIfExists(SerializedObject so, string name, int val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = val;
        }

        private static void SetChildIfExists(SerializedProperty parent, string childName, float val)
        {
            var p = parent.FindPropertyRelative(childName);
            if (p != null) p.floatValue = val;
        }

        private static void SetChildIfExists(SerializedProperty parent, string childName, int val)
        {
            var p = parent.FindPropertyRelative(childName);
            if (p != null) p.intValue = val;
        }
    }
}
#endif
