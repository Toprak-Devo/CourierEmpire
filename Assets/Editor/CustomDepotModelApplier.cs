using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CourierEmpire.Warehouse;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// Blender'dan gelen kurye_deposu_level_1.fbx modelinin materyallerini URP/Lit'e uyarlar
    /// ve 02_Game sahnesindeki Ana Depo bloguna (Block_1_2) dogru olcekte yerlestirir.
    /// </summary>
    public static class CustomDepotModelApplier
    {
        public const string DepotFbxPath = "Assets/Blenders/depolar/kurye_deposu_level_1.fbx";
        public const string DepotLevel10FbxPath = "Assets/Blenders/depolar/kurye_deposu_level_10.fbx";
        private const string MaterialsDir = "Assets/Blenders/depolar/Materials";
        private const string TexturesDir = "Assets/Blenders/depolar/Textures";
        private const string DepotBlockPath = "City_Blocks_36/Block_1_2";
        private const string DepotInstanceName = "AnaDepo_CustomModel";
        private const float TargetFootprint = 7.6f;
        private const float TargetFootprintLv10 = 8.0f;
        private const float GroundY = 0.02f;

        [MenuItem("Courier Empire/Binalar & Sahne/Ana Depo Modelini Uygula", priority = 11)]
        public static void ApplyToActiveGameScene()
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(DepotFbxPath);
            if (fbx == null)
            {
                Debug.LogError($"[CustomDepotModelApplier] Model bulunamadi: {DepotFbxPath}");
                return;
            }

            int matCount = PrepareUrpMaterials();
            fbx = AssetDatabase.LoadAssetAtPath<GameObject>(DepotFbxPath);

            GameObject cityRoot = GameObject.Find("SimplePoly_City_Root");
            if (cityRoot == null)
            {
                Debug.LogError("[CustomDepotModelApplier] 02_Game sahnesinde 'SimplePoly_City_Root' bulunamadi. Once 02_Game sahnesini acin.");
                return;
            }

            Transform depotBlock = cityRoot.transform.Find(DepotBlockPath);
            if (depotBlock == null)
            {
                Debug.LogError($"[CustomDepotModelApplier] 'SimplePoly_City_Root/{DepotBlockPath}' bulunamadi.");
                return;
            }

            RemoveOldDepotBuildings(depotBlock);

            Vector3 blockCenter = new Vector3(-18f, 0f, -6f);
            GameObject placed = PlaceCustomDepotBuilding(
                depotBlock,
                blockCenter,
                270f,
                TargetFootprint,
                GroundY);

            if (placed == null) return;

            Bounds finalBounds = CalculateWorldBounds(placed);
            EditorSceneManager.MarkSceneDirty(placed.scene);
            EditorSceneManager.SaveScene(placed.scene);

            Debug.Log(
                $"[CustomDepotModelApplier] Ana Depo guncellendi! Materyal: {matCount} (URP/Lit), " +
                $"Olcek: {placed.transform.localScale.x:F3}, Boyut: {finalBounds.size}, Tavan Y: {finalBounds.max.y:F2}");
        }

        public static GameObject PlaceCustomDepotBuilding(
            Transform parent,
            Vector3 targetCenter,
            float rotY,
            float targetFootprint,
            float baseY)
        {
            GameObject fbxLv1 = AssetDatabase.LoadAssetAtPath<GameObject>(DepotFbxPath);
            if (fbxLv1 == null) return null;

            GameObject container = new GameObject(DepotInstanceName);
            container.transform.SetParent(parent, false);
            container.transform.position = Vector3.zero;
            container.transform.rotation = Quaternion.identity;
            container.transform.localScale = Vector3.one;

            GameObject goLv1 = InstantiateNormalizedFbx(fbxLv1, container.transform, "AnaDepo_Level1", targetCenter, rotY, targetFootprint, baseY);

            GameObject goLv10 = null;
            GameObject fbxLv10 = AssetDatabase.LoadAssetAtPath<GameObject>(DepotLevel10FbxPath);
            if (fbxLv10 != null)
            {
                goLv10 = InstantiateNormalizedFbx(fbxLv10, container.transform, "AnaDepo_Level10", targetCenter, rotY, TargetFootprintLv10, baseY);
                goLv10.SetActive(false);
            }

            DepotVisualStageController stageCtrl = container.AddComponent<DepotVisualStageController>();
            stageCtrl.Configure(goLv1, goLv10, 10);

            return container;
        }

        private static GameObject InstantiateNormalizedFbx(
            GameObject fbx,
            Transform parent,
            string instanceName,
            Vector3 targetCenter,
            float rotY,
            float targetFootprint,
            float baseY)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(fbx, parent);
            go.name = instanceName;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one;

            Bounds rawBounds = CalculateWorldBounds(go);
            float maxSide = Mathf.Max(rawBounds.size.x, rawBounds.size.z);
            if (maxSide > 0.0001f)
            {
                float scaleFactor = targetFootprint / maxSide;
                go.transform.localScale = Vector3.one * scaleFactor;
            }

            Bounds scaledBounds = CalculateWorldBounds(go);
            go.transform.position += new Vector3(
                targetCenter.x - scaledBounds.center.x,
                baseY - scaledBounds.min.y,
                targetCenter.z - scaledBounds.center.z);

            go.isStatic = false;
            return go;
        }

        public static int PrepareUrpMaterials()
        {
            int count = PrepareUrpMaterialsForFbx(DepotFbxPath);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(DepotLevel10FbxPath) != null)
            {
                count += PrepareUrpMaterialsForFbx(DepotLevel10FbxPath);
            }
            return count;
        }

        private static int PrepareUrpMaterialsForFbx(string fbxPath)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return 0;

            EnsureFolder(MaterialsDir);
            EnsureFolder(TexturesDir);

            importer.ExtractTextures(TexturesDir);

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogWarning("[CustomDepotModelApplier] 'Universal Render Pipeline/Lit' shader bulunamadi.");
                return 0;
            }

            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            int converted = 0;

            for (int i = 0; i < subAssets.Length; i++)
            {
                Material srcMat = subAssets[i] as Material;
                if (srcMat == null) continue;

                string safeName = SanitizeFileName(srcMat.name);
                string matPath = $"{MaterialsDir}/{safeName}.mat";
                Material targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

                if (targetMat == null)
                {
                    targetMat = new Material(urpLit);
                    CopyPropertiesToUrp(srcMat, targetMat);
                    ApplyToyCityPaletteByName(safeName, targetMat);
                    AssetDatabase.CreateAsset(targetMat, matPath);
                }
                else if (targetMat.shader != urpLit)
                {
                    targetMat.shader = urpLit;
                    CopyPropertiesToUrp(srcMat, targetMat);
                    ApplyToyCityPaletteByName(safeName, targetMat);
                    EditorUtility.SetDirty(targetMat);
                }

                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(srcMat), targetMat);
                converted++;
            }

            if (converted > 0)
            {
                AssetDatabase.SaveAssets();
                importer.SaveAndReimport();
            }

            return converted;
        }

        private static void ApplyToyCityPaletteByName(string matName, Material mat)
        {
            string lower = matName.ToLowerInvariant();
            Color col;
            float sm = 0.22f;
            float mt = 0f;

            if (lower.Contains("roof") || lower.Contains("cati")) { col = new Color(0.118f, 0.306f, 0.475f, 1f); sm = 0.25f; mt = 0.05f; }
            else if (lower.Contains("ivory") || lower.Contains("wall") || lower.Contains("duvar") || lower.Contains("cream")) { col = new Color(0.961f, 0.937f, 0.886f, 1f); sm = 0.15f; }
            else if (lower.Contains("orange") || lower.Contains("turuncu")) { col = new Color(0.949f, 0.420f, 0.114f, 1f); sm = 0.30f; }
            else if (lower.Contains("bright") && lower.Contains("blue")) { col = new Color(0.114f, 0.608f, 0.941f, 1f); sm = 0.30f; }
            else if (lower.Contains("glass") || lower.Contains("cam") || lower.Contains("window")) { col = new Color(0.106f, 0.227f, 0.361f, 1f); sm = 0.82f; mt = 0.25f; }
            else if (lower.Contains("charcoal") || lower.Contains("dark") || lower.Contains("metal") || lower.Contains("steel")) { col = new Color(0.169f, 0.188f, 0.227f, 1f); sm = 0.25f; mt = 0.15f; }
            else if (lower.Contains("parcel") || lower.Contains("box") || lower.Contains("koli") || lower.Contains("wood")) { col = new Color(0.761f, 0.545f, 0.306f, 1f); sm = 0.10f; }
            else if (lower.Contains("pavement") || lower.Contains("concrete") || lower.Contains("sidewalk")) { col = new Color(0.788f, 0.804f, 0.824f, 1f); sm = 0.08f; }
            else if (lower.Contains("asphalt") || lower.Contains("road")) { col = new Color(0.220f, 0.239f, 0.275f, 1f); sm = 0.10f; }
            else if (lower.Contains("tree") || lower.Contains("leaf") || lower.Contains("leaves") || lower.Contains("green") || lower.Contains("grass")) { col = new Color(0.231f, 0.561f, 0.306f, 1f); sm = 0.12f; }
            else if (lower.Contains("white") || lower.Contains("marking")) { col = new Color(0.980f, 0.984f, 0.992f, 1f); sm = 0.18f; }
            else if (lower.Contains("yellow") || lower.Contains("gold")) { col = new Color(0.950f, 0.740f, 0.140f, 1f); sm = 0.28f; }
            else if (lower.Contains("red")) { col = new Color(0.840f, 0.200f, 0.180f, 1f); sm = 0.25f; }
            else if (lower.Contains("blue")) { col = new Color(0.145f, 0.440f, 0.780f, 1f); sm = 0.28f; }
            else return;

            mat.SetColor("_BaseColor", col);
            mat.SetFloat("_Smoothness", sm);
            mat.SetFloat("_Metallic", mt);
        }

        private static void CopyPropertiesToUrp(Material src, Material dst)
        {
            Color baseColor = src.HasProperty("_BaseColor")
                ? src.GetColor("_BaseColor")
                : (src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white);
            dst.SetColor("_BaseColor", baseColor);

            Texture baseMap = src.HasProperty("_BaseMap")
                ? src.GetTexture("_BaseMap")
                : (src.HasProperty("_MainTex") ? src.GetTexture("_MainTex") : null);
            if (baseMap != null) dst.SetTexture("_BaseMap", baseMap);

            float metallic = src.HasProperty("_Metallic") ? Mathf.Clamp01(src.GetFloat("_Metallic")) : 0f;
            dst.SetFloat("_Metallic", metallic);

            float smoothness = src.HasProperty("_Smoothness")
                ? src.GetFloat("_Smoothness")
                : (src.HasProperty("_Glossiness") ? src.GetFloat("_Glossiness") : 0.25f);
            dst.SetFloat("_Smoothness", Mathf.Clamp(smoothness, 0.05f, 0.40f));

            if (src.HasProperty("_BumpMap") && src.GetTexture("_BumpMap") != null)
            {
                dst.SetTexture("_BumpMap", src.GetTexture("_BumpMap"));
                dst.EnableKeyword("_NORMALMAP");
            }

            if (src.HasProperty("_EmissionColor"))
            {
                Color em = src.GetColor("_EmissionColor");
                if (em.maxColorComponent > 0.01f)
                {
                    dst.SetColor("_EmissionColor", em);
                    dst.EnableKeyword("_EMISSION");
                }
            }
        }

        private static void RemoveOldDepotBuildings(Transform depotBlock)
        {
            for (int i = depotBlock.childCount - 1; i >= 0; i--)
            {
                Transform child = depotBlock.GetChild(i);
                if (child.name == "Building_Factory" || child.name == DepotInstanceName)
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private static Bounds CalculateWorldBounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
                return new Bounds(go.transform.position, Vector3.one);

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string folderName = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "DepotMat";
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < invalid.Length; i++)
                name = name.Replace(invalid[i], '_');
            return name.Trim();
        }
    }
}
