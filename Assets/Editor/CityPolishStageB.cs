#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CourierEmpire.EditorTools
{
    public static class CityPolishStageB
    {
        private const string PROPS_SRC = "Assets/Blenders/Props";
        private const string PROPS_PREFAB_DIR = "Assets/Prefabs/Props";
        private const string GROUP_NAME = "City_Polish_Props";

        [MenuItem("Courier Empire/Apply City Design Polish (1, 2, 3, 5)")]
        public static void ApplyAll()
        {
            AssetDatabase.Refresh();
            var lamp = BuildPrefab("Street_Lamp");
            var bench = BuildPrefab("Park_Bench");
            var cone = BuildPrefab("Traffic_Cone");
            var bush = AssetDatabase.LoadAssetAtPath<GameObject>($"{PROPS_PREFAB_DIR}/Bush_Cluster_A.prefab");
            var curb = AssetDatabase.LoadAssetAtPath<GameObject>($"{PROPS_PREFAB_DIR}/Curb_Straight_2m.prefab");

            GameObject old = GameObject.Find(GROUP_NAME);
            if (old != null) Undo.DestroyObjectImmediate(old);

            GameObject root = new GameObject(GROUP_NAME);
            Transform grpLamps = NewGroup(root.transform, "Street_Lamps");
            Transform grpBench = NewGroup(root.transform, "Park_Furniture");
            Transform grpCones = NewGroup(root.transform, "Road_Details");
            Transform grpCross = NewGroup(root.transform, "Crosswalks");
            Transform grpIslands = NewGroup(root.transform, "Building_Islands");

            int total = 0;

            // 1. Sokak Lambalari (ana yol kenarlari & kavsaklar)
            Vector3[] lampSpots =
            {
                new Vector3(-7.5f, 0f, -3.5f), new Vector3(7.5f, 0f, -3.5f),
                new Vector3(-7.5f, 0f, 3.5f),  new Vector3(7.5f, 0f, 3.5f),
                new Vector3(-15f, 0f, 3.5f),   new Vector3(15f, 0f, 3.5f),
                new Vector3(-15f, 0f, -3.5f),  new Vector3(15f, 0f, -3.5f),
            };
            if (lamp != null)
            {
                for (int i = 0; i < lampSpots.Length; i++)
                {
                    float ry = lampSpots[i].z > 0 ? 180f : 0f;
                    Spawn(lamp, grpLamps, lampSpots[i], Quaternion.Euler(0f, ry, 0f), Vector3.one);
                    total++;
                }
            }

            // 1b. Park Banklari
            Vector3[] benchSpots =
            {
                new Vector3(-11.0f, 0f, 6.2f), new Vector3(-9.5f, 0f, 6.2f),
                new Vector3(10.5f, 0f, 6.4f),  new Vector3(12.2f, 0f, 6.4f),
            };
            if (bench != null)
            {
                for (int i = 0; i < benchSpots.Length; i++)
                {
                    Spawn(bench, grpBench, benchSpots[i], Quaternion.Euler(0f, i % 2 == 0 ? 0f : 180f, 0f), Vector3.one);
                    total++;
                }
            }

            // 1c. Trafik Konileri (Atolye & Benzinlik girisi)
            if (cone != null)
            {
                string[] hazardTargets = { "Workshop_CustomModel", "FuelStation_CustomModel" };
                foreach (var nm in hazardTargets)
                {
                    GameObject b = GameObject.Find(nm);
                    if (b == null) continue;
                    Vector3 p = b.transform.position;
                    Spawn(cone, grpCones, p + new Vector3(-2.6f, 0f, -3.1f), Quaternion.identity, Vector3.one);
                    Spawn(cone, grpCones, p + new Vector3(2.6f, 0f, -3.1f), Quaternion.identity, Vector3.one);
                    total += 2;
                }
            }

            // 3. Yaya Gecitleri (Zebra stripes)
            Material stripeMat = GetOrCreateFlatMat("Mat_Crosswalk_Stripe", new Color(0.95f, 0.96f, 0.97f, 0.92f));
            Vector3[] crossCenters =
            {
                new Vector3(0f, 0.025f, 4.2f),
                new Vector3(0f, 0.025f, -4.2f),
                new Vector3(8.2f, 0.025f, 0f),
                new Vector3(-8.2f, 0.025f, 0f),
            };
            for (int c = 0; c < crossCenters.Length; c++)
            {
                bool alongZ = c >= 2;
                for (int s = -2; s <= 2; s++)
                {
                    GameObject st = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    st.name = $"Stripe_{c}_{s}";
                    st.transform.SetParent(grpCross, false);
                    var col = st.GetComponent<Collider>();
                    if (col != null) UnityEngine.Object.DestroyImmediate(col);
                    Vector3 offset = alongZ ? new Vector3(0f, 0f, s * 0.65f) : new Vector3(s * 0.65f, 0f, 0f);
                    st.transform.position = crossCenters[c] + offset;
                    st.transform.localScale = alongZ ? new Vector3(2.2f, 0.02f, 0.34f) : new Vector3(0.34f, 0.02f, 2.2f);
                    var mr = st.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        mr.sharedMaterial = stripeMat;
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        mr.receiveShadows = true;
                    }
                    total++;
                }
            }

            // 5. Bina Taban Cercevesi (Ada Vurgusu)
            string[] mains = { "Main_Warehouse", "Workshop_CustomModel", "CarWash_CustomModel", "AutoGallery_CustomModel", "FuelStation_CustomModel", "CityHQ_CustomModel" };
            Material islandMat = GetOrCreateFlatMat("Mat_Building_Island", new Color(0.82f, 0.84f, 0.82f, 1f));
            foreach (var nm in mains)
            {
                GameObject b = GameObject.Find(nm);
                if (b == null) continue;
                Vector3 c = b.transform.position;

                GameObject pad = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pad.name = $"Island_{nm}";
                pad.transform.SetParent(grpIslands, false);
                var col = pad.GetComponent<Collider>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                pad.transform.position = new Vector3(c.x, 0.01f, c.z);
                pad.transform.localScale = new Vector3(6.8f, 0.04f, 6.2f);
                var mr = pad.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = islandMat;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                }
                total++;

                if (curb != null)
                {
                    Spawn(curb, grpIslands, new Vector3(c.x - 2.1f, 0f, c.z - 3.1f), Quaternion.identity, Vector3.one);
                    Spawn(curb, grpIslands, new Vector3(c.x + 2.1f, 0f, c.z - 3.1f), Quaternion.identity, Vector3.one);
                    total += 2;
                }
                if (bush != null)
                {
                    Spawn(bush, grpIslands, new Vector3(c.x - 3.0f, 0f, c.z + 2.7f), Quaternion.Euler(0, 35, 0), Vector3.one * 0.72f);
                    total++;
                }
            }

            // 2. Dekoratif binalarda pastel yumusatma & hafif yukseklik cesitliligi
            int softenedMats = SoftenDecorativeBuildings();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            Debug.Log($"[CityPolishStageB] DONE! PlacedObjects={total}, SoftenedDecoMats={softenedMats}");
        }

        private static int SoftenDecorativeBuildings()
        {
            int count = 0;
            var allRend = UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            var visitedMats = new HashSet<Material>();
            int idx = 0;
            foreach (var r in allRend)
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if (!(n.Contains("building") || n.Contains("block") || n.Contains("apt"))) continue;
                if (n.Contains("custommodel") || n.Contains("warehouse") || n.Contains("depot") || n.Contains("carwash") || n.Contains("workshop") || n.Contains("fuel") || n.Contains("gallery") || n.Contains("cityhq"))
                    continue;

                // Subtle height variety (±8%)
                if (r.transform.localScale.y > 0.5f && r.transform.childCount == 0 && idx < 24)
                {
                    float factor = 1f + ((idx % 5) - 2) * 0.04f;
                    Vector3 s = r.transform.localScale;
                    r.transform.localScale = new Vector3(s.x, s.y * factor, s.z);
                    EditorUtility.SetDirty(r.transform);
                    idx++;
                }

                foreach (var mat in r.sharedMaterials)
                {
                    if (mat == null || visitedMats.Contains(mat)) continue;
                    visitedMats.Add(mat);
                    if (mat.HasProperty("_Smoothness") && mat.GetFloat("_Smoothness") > 0.18f)
                    {
                        mat.SetFloat("_Smoothness", 0.15f);
                        EditorUtility.SetDirty(mat);
                        count++;
                    }
                }
            }
            return count;
        }

        private static Material GetOrCreateFlatMat(string name, Color col)
        {
            Directory.CreateDirectory("Assets/Art/Materials");
            string path = $"Assets/Art/Materials/{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                m = new Material(sh);
                m.SetColor("_BaseColor", col);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
                AssetDatabase.CreateAsset(m, path);
            }
            return m;
        }

        private static GameObject BuildPrefab(string propName)
        {
            Directory.CreateDirectory(PROPS_PREFAB_DIR);
            string fbxPath = $"{PROPS_SRC}/{propName}.fbx";
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (model == null) return null;

            GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(model);
            if (temp == null) return null;
            temp.name = propName;

            foreach (var col in temp.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var r in temp.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                r.receiveShadows = true;
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat == null) continue;
                    if (urpLit != null && mat.shader != urpLit) mat.shader = urpLit;
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
                    EditorUtility.SetDirty(mat);
                }
            }

            string prefabPath = $"{PROPS_PREFAB_DIR}/{propName}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, prefabPath);
            UnityEngine.Object.DestroyImmediate(temp);
            return prefab;
        }

        private static void Spawn(GameObject prefab, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            if (inst == null) return;
            inst.transform.position = pos;
            inst.transform.rotation = rot;
            inst.transform.localScale = scale;
        }

        private static Transform NewGroup(Transform parent, string name)
        {
            GameObject g = new GameObject(name);
            g.transform.SetParent(parent, false);
            return g.transform;
        }
    }
}
#endif
