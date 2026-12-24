using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CourierEmpire.World;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// Blender'dan disa aktarilan 4 bina turunun (Galeri, Yikama, Atolye, Merkez)
    /// 1/3/5/7/10 seviye FBX modellerini URP/Lit materyalleriyle hazirlar ve
    /// 02_Game sahnesindeki uygun sehir bloklarina Ana Depo ile ayni yonde (rotY=270) yerlestirir.
    /// </summary>
    public static class CustomBuildingsApplier
    {
        private const float DepotYawDeg = 270f;
        private const float GroundY = 0.02f;
        private const string RuinFbxPath = "Assets/Blenders/insaat/construction_site_ruin.fbx";
        private static readonly int[] StageLevels = { 1, 3, 5, 7, 10 };

        private struct BuildingSpec
        {
            public BuildingStageSource Source;
            public string ContainerName;
            public string MarkerName;
            public string BlockPath;
            public Vector3 BlockCenter;
            public string FolderPath;
            public string FilePrefix;
            public float BaseFootprint;
            public float MaxFootprint;
        }

        private static readonly BuildingSpec[] Specs =
        {
            new BuildingSpec
            {
                Source = BuildingStageSource.Depot,
                ContainerName = "AnaDepo_CustomModel",
                MarkerName = "Marker_Depot",
                BlockPath = "City_Blocks_36/Block_1_2",
                BlockCenter = new Vector3(-18f, 0f, -6f),
                FolderPath = "Assets/Blenders/depolar",
                FilePrefix = "kurye_deposu_level_",
                BaseFootprint = 7.6f,
                MaxFootprint = 8.1f
            },
            new BuildingSpec
            {
                Source = BuildingStageSource.AutoGallery,
                ContainerName = "AutoGallery_CustomModel",
                MarkerName = "Marker_Gallery",
                BlockPath = "City_Blocks_36/Block_1_3",
                BlockCenter = new Vector3(-18f, 0f, 6f),
                FolderPath = "Assets/Blenders/galeri",
                FilePrefix = "gallery_lv",
                BaseFootprint = 7.2f,
                MaxFootprint = 7.9f
            },
            new BuildingSpec
            {
                Source = BuildingStageSource.CarWash,
                ContainerName = "CarWash_CustomModel",
                MarkerName = "Marker_CarWash",
                BlockPath = "City_Blocks_36/Block_2_2",
                BlockCenter = new Vector3(-6f, 0f, -6f),
                FolderPath = "Assets/Blenders/yikama",
                FilePrefix = "carwash_lv",
                BaseFootprint = 7.2f,
                MaxFootprint = 7.9f
            },
            new BuildingSpec
            {
                Source = BuildingStageSource.Workshop,
                ContainerName = "Workshop_CustomModel",
                MarkerName = "Marker_Workshop",
                BlockPath = "City_Blocks_36/Block_2_1",
                BlockCenter = new Vector3(-6f, 0f, -18f),
                FolderPath = "Assets/Blenders/atolyeler",
                FilePrefix = "workshop_lv",
                BaseFootprint = 7.2f,
                MaxFootprint = 7.9f
            },
            new BuildingSpec
            {
                Source = BuildingStageSource.CityHQ,
                ContainerName = "CityHQ_CustomModel",
                MarkerName = "Marker_CityHQ",
                BlockPath = "City_Blocks_36/Block_2_3",
                BlockCenter = new Vector3(-6f, 0f, 6f),
                FolderPath = "Assets/Blenders/merkez",
                FilePrefix = "cityhq_lv",
                BaseFootprint = 7.4f,
                MaxFootprint = 8.1f
            },
            new BuildingSpec
            {
                Source = BuildingStageSource.FuelStation,
                ContainerName = "FuelStation_CustomModel",
                MarkerName = "Marker_FuelStation",
                BlockPath = "City_Blocks_36/Block_1_1",
                BlockCenter = new Vector3(-18f, 0f, -18f),
                FolderPath = "Assets/Blenders/benzinlik",
                FilePrefix = "fuelstation_lv",
                BaseFootprint = 7.2f,
                MaxFootprint = 7.9f
            },
            new BuildingSpec
            {
                Source = BuildingStageSource.HROffice,
                ContainerName = "HROffice_CustomModel",
                MarkerName = "Marker_HROffice",
                BlockPath = "City_Blocks_36/Block_3_3",
                BlockCenter = new Vector3(6f, 0f, 6f),
                FolderPath = "Assets/Blenders/insankaynaklari",
                FilePrefix = "hr_office_lv",
                BaseFootprint = 7.2f,
                MaxFootprint = 7.9f
            }
        };

        [MenuItem("Courier Empire/Binalar & Sahne/Tum Ozel Binalari Sahneye Uygula", priority = 10)]
        public static void ApplyAllCustomBuildings()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[CustomBuildingsApplier] Once Play Mode'u durdurup (Edit Mode) tekrar calistirin.");
                return;
            }

            GameObject cityRoot = GameObject.Find("SimplePoly_City_Root");
            if (cityRoot == null)
            {
                Debug.LogError("[CustomBuildingsApplier] 'SimplePoly_City_Root' bulunamadi. Once 02_Game sahnesini acin.");
                return;
            }

            int placedCount = 0;
            for (int i = 0; i < Specs.Length; i++)
            {
                BuildingSpec sp = Specs[i];
                Transform blockTr = cityRoot.transform.Find(sp.BlockPath);
                if (blockTr == null)
                {
                    Debug.LogWarning($"[CustomBuildingsApplier] Blok bulunamadi: {sp.BlockPath}");
                    continue;
                }

                ClearBlockBuildingsKeepPads(blockTr);
                GameObject placed = PlaceBuildingSpec(blockTr, sp);
                if (placed != null) placedCount++;
            }

            EditorSceneManager.MarkSceneDirty(cityRoot.scene);
            EditorSceneManager.SaveScene(cityRoot.scene);
            Debug.Log($"[CustomBuildingsApplier] {placedCount}/7 ozel bina (35 seviye FBX, rotY={DepotYawDeg}) basariyla sahneye yerlestirildi ve kaydedildi!");
        }

        private static GameObject PlaceBuildingSpec(Transform blockParent, BuildingSpec sp)
        {
            GameObject container = new GameObject(sp.ContainerName);
            container.transform.SetParent(blockParent, false);
            container.transform.position = Vector3.zero;
            container.transform.rotation = Quaternion.identity;
            container.transform.localScale = Vector3.one;

            BuildingStageEntry[] entries = new BuildingStageEntry[StageLevels.Length];
            int loaded = 0;

            for (int i = 0; i < StageLevels.Length; i++)
            {
                int lv = StageLevels[i];
                string fbxPath = $"{sp.FolderPath}/{sp.FilePrefix}{lv}.fbx";
                PrepareUrpMaterialsForFbx(fbxPath, sp.FolderPath + "/Materials");

                GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (fbx == null)
                {
                    Debug.LogWarning($"[CustomBuildingsApplier] FBX bulunamadi: {fbxPath}");
                    continue;
                }

                float t = i / (float)(StageLevels.Length - 1);
                float targetFootprint = Mathf.Lerp(sp.BaseFootprint, sp.MaxFootprint, t);

                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx, container.transform);
                inst.name = $"{sp.FilePrefix}{lv}";
                inst.transform.position = Vector3.zero;
                inst.transform.rotation = Quaternion.Euler(0f, DepotYawDeg, 0f);
                inst.transform.localScale = Vector3.one;

                Bounds rawB = CalculateWorldBounds(inst);
                float maxSide = Mathf.Max(rawB.size.x, rawB.size.z);
                if (maxSide > 0.0001f)
                {
                    inst.transform.localScale = Vector3.one * (targetFootprint / maxSide);
                }

                Bounds scaledB = CalculateWorldBounds(inst);
                inst.transform.position += new Vector3(
                    sp.BlockCenter.x - scaledB.center.x,
                    GroundY - scaledB.min.y,
                    sp.BlockCenter.z - scaledB.center.z);

                inst.SetActive(i == 0);
                entries[i] = new BuildingStageEntry { minLevel = lv, modelRoot = inst };
                loaded++;
            }

            if (loaded == 0)
            {
                Object.DestroyImmediate(container);
                return null;
            }

            BuildingVisualStageController ctrl = container.AddComponent<BuildingVisualStageController>();
            ctrl.Configure(sp.Source, sp.MarkerName, sp.BlockCenter, entries);

            if (sp.Source != BuildingStageSource.Depot && sp.Source != BuildingStageSource.AutoGallery)
            {
                PrepareUrpMaterialsForFbx(RuinFbxPath, "Assets/Blenders/insaat/Materials");
                GameObject ruinFbx = AssetDatabase.LoadAssetAtPath<GameObject>(RuinFbxPath);
                if (ruinFbx != null)
                {
                    GameObject ruinInst = (GameObject)PrefabUtility.InstantiatePrefab(ruinFbx, container.transform);
                    ruinInst.name = "Construction_Site_Ruin";
                    ruinInst.transform.position = Vector3.zero;
                    ruinInst.transform.rotation = Quaternion.Euler(0f, DepotYawDeg, 0f);
                    ruinInst.transform.localScale = Vector3.one;

                    Bounds rawR = CalculateWorldBounds(ruinInst);
                    float maxR = Mathf.Max(rawR.size.x, rawR.size.z);
                    if (maxR > 0.0001f) ruinInst.transform.localScale = Vector3.one * (sp.BaseFootprint / maxR);
                    Bounds scaledR = CalculateWorldBounds(ruinInst);
                    ruinInst.transform.position += new Vector3(
                        sp.BlockCenter.x - scaledR.center.x,
                        GroundY - scaledR.min.y,
                        sp.BlockCenter.z - scaledR.center.z);
                    ruinInst.SetActive(false);

                    ConstructionSitePlot plot = container.AddComponent<ConstructionSitePlot>();
                    plot.Configure(ToKind(sp.Source), sp.MarkerName, sp.BlockCenter, ruinInst, entries[0].modelRoot);
                }
            }

            return container;
        }

        private static WorldBuildingKind ToKind(BuildingStageSource src)
        {
            switch (src)
            {
                case BuildingStageSource.Depot: return WorldBuildingKind.Depot;
                case BuildingStageSource.AutoGallery: return WorldBuildingKind.AutoGallery;
                case BuildingStageSource.CarWash: return WorldBuildingKind.CarWash;
                case BuildingStageSource.Workshop: return WorldBuildingKind.Workshop;
                case BuildingStageSource.FuelStation: return WorldBuildingKind.FuelStation;
                case BuildingStageSource.HROffice: return WorldBuildingKind.HROffice;
                default: return WorldBuildingKind.CityHQ;
            }
        }

        private static void ClearBlockBuildingsKeepPads(Transform blockTr)
        {
            for (int i = blockTr.childCount - 1; i >= 0; i--)
            {
                Transform child = blockTr.GetChild(i);
                if (child.name.Contains("Park_Pad")) continue;
                Object.DestroyImmediate(child.gameObject);
            }
        }

        private static void PrepareUrpMaterialsForFbx(string fbxPath, string matFolder)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return;

            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null) return;

            EnsureFolder(matFolder);
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            bool anyRemapped = false;

            for (int i = 0; i < subAssets.Length; i++)
            {
                Material srcMat = subAssets[i] as Material;
                if (srcMat == null) continue;

                string safeName = SanitizeFileName(srcMat.name);
                string matPath = $"{matFolder}/{safeName}.mat";
                Material targetMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);

                if (targetMat == null)
                {
                    targetMat = new Material(urpLit);
                    CopyMaterialToUrp(srcMat, targetMat);
                    ApplyFallbackPaletteIfNeutral(safeName, targetMat);
                    AssetDatabase.CreateAsset(targetMat, matPath);
                }
                else if (targetMat.shader != urpLit)
                {
                    targetMat.shader = urpLit;
                    CopyMaterialToUrp(srcMat, targetMat);
                    ApplyFallbackPaletteIfNeutral(safeName, targetMat);
                    EditorUtility.SetDirty(targetMat);
                }

                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(srcMat), targetMat);
                anyRemapped = true;
            }

            if (anyRemapped)
            {
                AssetDatabase.SaveAssets();
                importer.SaveAndReimport();
            }
        }

        private static void CopyMaterialToUrp(Material src, Material dst)
        {
            Color baseCol = src.HasProperty("_BaseColor")
                ? src.GetColor("_BaseColor")
                : (src.HasProperty("_Color") ? src.GetColor("_Color") : Color.white);
            dst.SetColor("_BaseColor", baseCol);

            float metallic = src.HasProperty("_Metallic") ? Mathf.Clamp01(src.GetFloat("_Metallic")) : 0f;
            dst.SetFloat("_Metallic", metallic);

            float smooth = src.HasProperty("_Smoothness")
                ? src.GetFloat("_Smoothness")
                : (src.HasProperty("_Glossiness") ? src.GetFloat("_Glossiness") : 0.25f);
            dst.SetFloat("_Smoothness", Mathf.Clamp01(smooth));

            if (src.HasProperty("_EmissionColor"))
            {
                Color em = src.GetColor("_EmissionColor");
                if (em.maxColorComponent > 0.05f)
                {
                    dst.SetColor("_EmissionColor", em);
                    dst.EnableKeyword("_EMISSION");
                }
            }
        }

        private static void ApplyFallbackPaletteIfNeutral(string matName, Material mat)
        {
            Color c = mat.GetColor("_BaseColor");
            bool isNeutralGray = Mathf.Abs(c.r - c.g) < 0.03f && Mathf.Abs(c.g - c.b) < 0.03f && c.r > 0.72f;
            if (!isNeutralGray) return;

            string lower = matName.ToLowerInvariant();
            Color col;
            float sm = 0.22f;
            float mt = 0f;

            if (lower.Contains("roof") || lower.Contains("cati")) { col = new Color(0.118f, 0.306f, 0.475f, 1f); sm = 0.25f; mt = 0.05f; }
            else if (lower.Contains("ivory") || lower.Contains("wall") || lower.Contains("duvar") || lower.Contains("cream")) { col = new Color(0.961f, 0.937f, 0.886f, 1f); sm = 0.15f; }
            else if (lower.Contains("orange") || lower.Contains("turuncu")) { col = new Color(0.949f, 0.420f, 0.114f, 1f); sm = 0.30f; }
            else if (lower.Contains("bright") && lower.Contains("blue")) { col = new Color(0.114f, 0.608f, 0.941f, 1f); sm = 0.30f; }
            else if (lower.Contains("glass") || lower.Contains("cam")) { col = new Color(0.106f, 0.227f, 0.361f, 1f); sm = 0.82f; mt = 0.25f; }
            else if (lower.Contains("charcoal") || lower.Contains("dark") || lower.Contains("metal")) { col = new Color(0.169f, 0.188f, 0.227f, 1f); sm = 0.25f; mt = 0.15f; }
            else if (lower.Contains("parcel") || lower.Contains("box") || lower.Contains("wood")) { col = new Color(0.761f, 0.545f, 0.306f, 1f); sm = 0.10f; }
            else if (lower.Contains("pavement") || lower.Contains("concrete")) { col = new Color(0.788f, 0.804f, 0.824f, 1f); sm = 0.08f; }
            else if (lower.Contains("asphalt") || lower.Contains("road")) { col = new Color(0.220f, 0.239f, 0.275f, 1f); sm = 0.10f; }
            else if (lower.Contains("tree") || lower.Contains("leaves") || lower.Contains("green")) { col = new Color(0.231f, 0.561f, 0.306f, 1f); sm = 0.12f; }
            else return;

            mat.SetColor("_BaseColor", col);
            mat.SetFloat("_Smoothness", sm);
            mat.SetFloat("_Metallic", mt);
        }

        private static Bounds CalculateWorldBounds(GameObject go)
        {
            Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
            if (rends == null || rends.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            Bounds b = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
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
            if (string.IsNullOrEmpty(name)) return "BuildingMat";
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < invalid.Length; i++) name = name.Replace(invalid[i], '_');
            return name.Trim();
        }
    }
}
