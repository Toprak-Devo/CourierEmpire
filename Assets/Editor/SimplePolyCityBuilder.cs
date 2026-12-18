using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CourierEmpire.EditorTools
{
    /// <summary>
    /// Simple Poly City paketini URP'ye uyarlar ve 02_Game.unity icindeki mevcut 7x7 teslimat
    /// izgarasina (-36..+36, adim 12) tam oturan 36 blokluk 4 bolgeli sehri kurar.
    /// Otomatik calismaz ([InitializeOnLoad] yoktur); yalnizca Tools > Courier Empire menusuyle calisir.
    /// Mevcut UI, Manager, Waypoint ve A* sistemlerine zarar vermez (eski primitifleri sadece kapatir).
    /// </summary>
    public static class SimplePolyCityBuilder
    {
        private const string PackRoot = "Assets/SimplePoly City - Low Poly Assets";
        private const string MaterialsDir = PackRoot + "/Materials";
        private const string PrefabBuildingsDir = PackRoot + "/Prefab/Buildings";
        private const string PrefabRoadsDir = PackRoot + "/Prefab/Roads";
        private const string PrefabNaturesDir = PackRoot + "/Prefab/Natures";
        private const string PrefabPropsDir = PackRoot + "/Prefab/Props";
        private const string PrefabVehiclesStaticDir = PackRoot + "/Prefab/Vehicles/Vehicle with Static Wheels";

        private const string MainGameScenePath = "Assets/Scenes/02_Game/02_Game.unity";
        private const string NewCityRootName = "SimplePoly_City_Root";

        // 02_Game.unity Expanded_Delivery_Waypoints izgarasi: {-36, -24, -12, 0, 12, 24, 36}
        // SimplePoly dogal parca boyutu = 20 birim -> 0.20 olceginde tam 4.0 birim:
        // 1 kavsak (4) + 2 duz yol (4 + 4) = 12.0 birim! Blok ici = tam 8.0 x 8.0 birim (2x2 karo).
        private const float NativeScale = 0.20f;
        private const float TileSize = 4.0f;
        private const float GridStep = 12.0f;
        private static readonly float[] RoadCoords = { -36f, -24f, -12f, 0f, 12f, 24f, 36f };
        private static readonly float[] BlockCoords = { -30f, -18f, -6f, 6f, 18f, 30f };

        private static readonly string[] LegacyCityGroups =
        {
            "Buildings",
            "Roads",
            "City_Decorations",
            "Metropolis_Expansion",
            "Expanded_City_Districts"
        };

        private static readonly Dictionary<string, GameObject> PrefabCache = new Dictionary<string, GameObject>();

        // ------------------------------------------------------------------
        // MENU 1: URP MATERYAL YUKSELTICI
        // ------------------------------------------------------------------
        [MenuItem("Tools/Courier Empire/Simple Poly City/1. Upgrade Materials to URP", priority = 10)]
        public static void UpgradeMaterialsToURPMenu()
        {
            int count = UpgradeAllSimplePolyMaterialsToURP();
            EditorUtility.DisplayDialog(
                "Simple Poly City — URP Materyal",
                $"{count} adet Simple Poly City materyali URP/Lit shader'ina yukseltildi ve GPU Instancing acildi.",
                "Tamam");
        }

        public static int UpgradeAllSimplePolyMaterialsToURP()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[SimplePolyCityBuilder] 'Universal Render Pipeline/Lit' shader bulunamadi!");
                return 0;
            }

            if (!AssetDatabase.IsValidFolder(MaterialsDir))
            {
                Debug.LogError($"[SimplePolyCityBuilder] Klasor bulunamadi: {MaterialsDir}");
                return 0;
            }

            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { MaterialsDir });
            int upgraded = 0;

            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                Texture mainTex = mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null
                    ? mat.GetTexture("_BaseMap")
                    : (mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null);

                Color baseCol = mat.HasProperty("_BaseColor")
                    ? mat.GetColor("_BaseColor")
                    : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);

                bool changed = false;
                if (mat.shader != urpLit)
                {
                    mat.shader = urpLit;
                    changed = true;
                }

                if (mainTex != null && mat.GetTexture("_BaseMap") != mainTex)
                {
                    mat.SetTexture("_BaseMap", mainTex);
                    changed = true;
                }

                mat.SetColor("_BaseColor", baseCol);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.0f);
                if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0.25f);
                if (!mat.enableInstancing)
                {
                    mat.enableInstancing = true;
                    changed = true;
                }

                if (changed)
                {
                    EditorUtility.SetDirty(mat);
                    upgraded++;
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[SimplePolyCityBuilder] {upgraded}/{guids.Length} Simple Poly materyali URP/Lit'e yukseltildi.");
            return upgraded;
        }

        // ------------------------------------------------------------------
        // MENU 2: 02_Game.unity ICINE 36 BLOKLUK SEHRI KUR (NON-DESTRUCTIVE)
        // ------------------------------------------------------------------
        [MenuItem("Tools/Courier Empire/Simple Poly City/2. Build City in 02_Game (Non-Destructive)", priority = 20)]
        public static void BuildCityInMainScene()
        {
            if (!AssetDatabase.IsValidFolder(PackRoot))
            {
                EditorUtility.DisplayDialog(
                    "Paket Bulunamadi",
                    $"Simple Poly City paketi bulunamadi:\n{PackRoot}",
                    "Tamam");
                return;
            }

            // 1. Once materyalleri URP'ye cevir (pembe materyal riskini sifirla)
            UpgradeAllSimplePolyMaterialsToURP();

            // 2. 02_Game.unity sahnesinin acik oldugundan emin ol
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.path != MainGameScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                activeScene = EditorSceneManager.OpenScene(MainGameScenePath, OpenSceneMode.Single);
            }

            GameObject cityWorld = GameObject.Find("--- CITY_WORLD ---");
            if (cityWorld == null)
            {
                EditorUtility.DisplayDialog("Hata", "02_Game.unity icinde '--- CITY_WORLD ---' bulunamadi!", "Tamam");
                return;
            }

            PrefabCache.Clear();

            // 3. Eski primitif sehir gruplarini silmeden pasife al (geri alinabilir)
            ToggleLegacyVisuals(cityWorld.transform, active: false);

            // City_Ground'u yumusak dogal yesil zemin tonuna cek (sehir disi cimenlik)
            StyleOuterGround(cityWorld.transform);

            // Varsa onceki SimplePoly_City_Root'u temizle ve yeniden kur
            Transform existingNew = cityWorld.transform.Find(NewCityRootName);
            if (existingNew != null)
            {
                Object.DestroyImmediate(existingNew.gameObject);
            }

            GameObject root = new GameObject(NewCityRootName);
            root.transform.SetParent(cityWorld.transform, false);
            root.transform.localPosition = Vector3.zero;

            GameObject roadsRoot = CreateGroup(root.transform, "Roads_Network");
            GameObject blocksRoot = CreateGroup(root.transform, "City_Blocks_36");
            GameObject streetPropsRoot = CreateGroup(root.transform, "Street_Furniture");
            GameObject perimeterRoot = CreateGroup(root.transform, "Outer_Forest_Border");

            // 4. 7x7 Asfalt Yol Agi (-36..+36, her 12 birimde kavsak + 2 duz yol)
            BuildRoadNetwork(roadsRoot.transform);

            // 5. 36 Sehir Blogu (6x6): 4 Bolge + Merkez Kargo Deposu + Oto Yikama + Merkez Park
            BuildAll36Blocks(blocksRoot.transform, streetPropsRoot.transform);

            // 6. Dis Cevre Orman / Yesil Kusak (zoom-out yapinca sehir boslukta yuzmesin)
            BuildOuterPerimeter(perimeterRoot.transform);

            // 7. Gun isigi ve atmosfer ayari (net, sicak izometrik sehir)
            PolishDaylight();

            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);

            Debug.Log("[SimplePolyCityBuilder] 02_Game.unity icinde 36 blokluk Simple Poly City basariyla kuruldu ve kaydedildi!");
            EditorUtility.DisplayDialog(
                "Sehir Kuruldu!",
                "36 blokluk Simple Poly City (7x7 yol agi, Merkez Kargo Deposu, Oto Yikama, Merkez Park, 4 bolge ve sokak detaylari) 02_Game.unity icine kuruldu ve kaydedildi.\n\nSimdi Play'e basip kuryelerin yeni yollarda dolasmasini test edebilirsin!",
                "Harika");
        }

        // ------------------------------------------------------------------
        // MENU 3: 5 KURYE ARACI PREFABINI SIMPLE POLY ARACLARIYLA YENILE
        // ------------------------------------------------------------------
        [MenuItem("Tools/Courier Empire/Simple Poly City/3. Upgrade 5 Courier Vehicle Prefabs", priority = 30)]
        public static void UpgradeCourierVehiclePrefabs()
        {
            UpgradeAllSimplePolyMaterialsToURP();
            PrefabCache.Clear();

            var mappings = new (string courierPrefabPath, string spVehicleName, float targetLength)[]
            {
                ("Assets/Prefabs/Vehicles/CourierUnit_Motorcycle.prefab",       "Vehicle_Car_color02",           1.45f),
                ("Assets/Prefabs/Vehicles/CourierUnit_EScooter.prefab",         "Vehicle_SUV_color01",           1.60f),
                ("Assets/Prefabs/Vehicles/CourierUnit_DeliveryVan.prefab",      "Vehicle_Pick up Truck_color01", 1.85f),
                ("Assets/Prefabs/Vehicles/CourierUnit_CargoTruck.prefab",       "Vehicle_Truck_color01",         2.15f),
                ("Assets/Prefabs/Vehicles/CourierUnit_MegaLogisticsTIR.prefab", "Vehicle_Container_color01",     2.55f),
            };

            int updated = 0;
            foreach (var m in mappings)
            {
                if (!File.Exists(m.courierPrefabPath))
                {
                    Debug.LogWarning($"[SimplePolyCityBuilder] Kurye prefabi bulunamadi: {m.courierPrefabPath}");
                    continue;
                }

                GameObject spVehicle = LoadPrefab(PrefabVehiclesStaticDir, m.spVehicleName);
                if (spVehicle == null)
                {
                    Debug.LogWarning($"[SimplePolyCityBuilder] SimplePoly arac bulunamadi: {m.spVehicleName}");
                    continue;
                }

                GameObject prefabContents = PrefabUtility.LoadPrefabContents(m.courierPrefabPath);
                try
                {
                    // Eski primitif cocuklari silmeden kapat (geri alinabilir)
                    for (int i = 0; i < prefabContents.transform.childCount; i++)
                    {
                        Transform child = prefabContents.transform.GetChild(i);
                        if (child.name == "SimplePoly_Visual")
                        {
                            Object.DestroyImmediate(child.gameObject);
                            i--;
                        }
                        else
                        {
                            child.gameObject.SetActive(false);
                        }
                    }

                    // Kok uzerinde eski MeshRenderer varsa gizle (CourierController ve Collider kalir)
                    MeshRenderer rootMr = prefabContents.GetComponent<MeshRenderer>();
                    if (rootMr != null) rootMr.enabled = false;

                    GameObject visualHolder = new GameObject("SimplePoly_Visual");
                    visualHolder.transform.SetParent(prefabContents.transform, false);

                    GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(spVehicle, visualHolder.transform);
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.identity;
                    inst.transform.localScale = Vector3.one;

                    Bounds rawBounds = CalculateWorldBounds(inst);
                    float rawLen = Mathf.Max(rawBounds.size.x, rawBounds.size.z, 0.01f);
                    float scaleFactor = m.targetLength / rawLen;
                    inst.transform.localScale = Vector3.one * scaleFactor;

                    // Arac uzun ekseni X ise +Z'ye dondur
                    Bounds scaledBounds = CalculateWorldBounds(inst);
                    if (scaledBounds.size.x > scaledBounds.size.z * 1.15f)
                    {
                        inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                        scaledBounds = CalculateWorldBounds(inst);
                    }

                    // Tabani Y = 0.05'e, merkezi X=0, Z=0'a hizala
                    inst.transform.position += new Vector3(
                        -scaledBounds.center.x,
                        0.05f - scaledBounds.min.y,
                        -scaledBounds.center.z);

                    PrefabUtility.SaveAsPrefabAsset(prefabContents, m.courierPrefabPath);
                    updated++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(prefabContents);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[SimplePolyCityBuilder] {updated}/5 kurye araci prefabi Simple Poly City modelleriyle yenilendi.");
            EditorUtility.DisplayDialog(
                "Araclar Yenilendi!",
                $"{updated}/5 kurye araci prefabi (Moto/Kompakt, SUV, Pickup Van, Kargo Kamyonu, Konteyner TIR) Simple Poly City 3D modelleriyle guncellendi.",
                "Tamam");
        }

        // ------------------------------------------------------------------
        // MENU 4: GERI AL (ESKI PRIMITIF SEHRE DON)
        // ------------------------------------------------------------------
        [MenuItem("Tools/Courier Empire/Simple Poly City/4. Restore Old Primitive City (Undo)", priority = 40)]
        public static void RestoreOldPrimitiveCity()
        {
            GameObject cityWorld = GameObject.Find("--- CITY_WORLD ---");
            if (cityWorld == null) return;

            Transform newRoot = cityWorld.transform.Find(NewCityRootName);
            if (newRoot != null) newRoot.gameObject.SetActive(false);

            ToggleLegacyVisuals(cityWorld.transform, active: true);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[SimplePolyCityBuilder] Eski primitif sehir gorunumu geri acildi.");
        }

        // ==================================================================
        // YOL AGI KURULUMU (7x7 IZGARA: -36..+36, ADIM 12)
        // ==================================================================
        private static void BuildRoadNetwork(Transform parent)
        {
            GameObject intersectionPrefab = LoadPrefab(PrefabRoadsDir, "Road Intersection_01");
            GameObject lanePrefab1 = LoadPrefab(PrefabRoadsDir, "Road Lane_01");
            GameObject lanePrefab2 = LoadPrefab(PrefabRoadsDir, "Road Lane_02");
            GameObject laneBusPrefab = LoadPrefab(PrefabRoadsDir, "Road Lane Bus Stop");

            // 1. 49 Kavsak (7x7)
            for (int ix = 0; ix < RoadCoords.Length; ix++)
            {
                for (int iz = 0; iz < RoadCoords.Length; iz++)
                {
                    Vector3 pos = new Vector3(RoadCoords[ix], 0f, RoadCoords[iz]);
                    GameObject tile = PlaceTileExact(
                        intersectionPrefab, parent, $"Road_Intersection_{ix}_{iz}",
                        pos, 0f, TileSize, TileSize, 0f, disableShadows: true);
                    if (tile != null) tile.isStatic = true;
                }
            }

            // 2. Kuzey-Guney (Z ekseni, rotY = 0) duz yollar: her aralikta 2 adet 4x4 parca
            for (int ix = 0; ix < RoadCoords.Length; ix++)
            {
                float x = RoadCoords[ix];
                for (int iz = 0; iz < RoadCoords.Length - 1; iz++)
                {
                    float zStart = RoadCoords[iz];
                    for (int seg = 0; seg < 2; seg++)
                    {
                        float zCenter = zStart + 4f + seg * 4f;
                        GameObject lane = ((ix + iz + seg) % 5 == 0 && lanePrefab2 != null) ? lanePrefab2 : lanePrefab1;
                        GameObject tile = PlaceTileExact(
                            lane, parent, $"Road_NS_{ix}_{iz}_{seg}",
                            new Vector3(x, 0f, zCenter), 0f, TileSize, TileSize, 0f, disableShadows: true);
                        if (tile != null) tile.isStatic = true;
                    }
                }
            }

            // 3. Dogu-Bati (X ekseni, rotY = 90) duz yollar: her aralikta 2 adet 4x4 parca
            for (int iz = 0; iz < RoadCoords.Length; iz++)
            {
                float z = RoadCoords[iz];
                for (int ix = 0; ix < RoadCoords.Length - 1; ix++)
                {
                    float xStart = RoadCoords[ix];
                    for (int seg = 0; seg < 2; seg++)
                    {
                        float xCenter = xStart + 4f + seg * 4f;
                        GameObject lane = (z == 0f && ix == 3 && seg == 0 && laneBusPrefab != null)
                            ? laneBusPrefab
                            : (((ix + iz + seg) % 4 == 0 && lanePrefab2 != null) ? lanePrefab2 : lanePrefab1);

                        GameObject tile = PlaceTileExact(
                            lane, parent, $"Road_EW_{ix}_{iz}_{seg}",
                            new Vector3(xCenter, 0f, z), 90f, TileSize, TileSize, 0f, disableShadows: true);
                        if (tile != null) tile.isStatic = true;
                    }
                }
            }
        }

        // ==================================================================
        // 36 SEHIR BLOGU (6x6): 4 BOLGE + OZEL BINALAR + MERKEZ PARK
        // ==================================================================
        private static void BuildAll36Blocks(Transform blocksParent, Transform propsParent)
        {
            GameObject concreteTile = LoadPrefab(PrefabRoadsDir, "Road Concrete Tile");
            GameObject grassTile = LoadPrefab(PrefabNaturesDir, "Natures_Grass Tile");

            // gx: 0..5 -> {-30, -18, -6, 6, 18, 30}
            // gz: 0..5 -> {-30, -18, -6, 6, 18, 30}
            for (int gx = 0; gx < 6; gx++)
            {
                for (int gz = 0; gz < 6; gz++)
                {
                    Vector3 center = new Vector3(BlockCoords[gx], 0f, BlockCoords[gz]);
                    GameObject blockGo = CreateGroup(blocksParent, $"Block_{gx}_{gz}");

                    bool isParkBlock = (gx == 3 && gz == 2) || (gx == 1 && gz == 0) || (gx == 4 && gz == 4);
                    bool isResidential = (gz <= 1 && gx <= 3) || (gx == 0 && gz <= 3);
                    bool useGrassPad = isParkBlock || isResidential;

                    // 2x2 Blok Zemini (7.4 x 7.4 iceride kalir -> yollar daima %100 acik!)
                    // NOT: Adi 'Park_Pad' icerir ki CourierController A* kuryeleri blok icine sokmasin!
                    PlaceBlockFoundation(blockGo.transform, useGrassPad ? grassTile : concreteTile, center);

                    // Sokak lambasi & kose prop (yol kenarinda, blok siniri icinde)
                    PlaceCornerStreetFurniture(propsParent, center, gx, gz);

                    // --- OZEL IKONIK BLOKLAR ---
                    if (gx == 1 && gz == 2)
                    {
                        // (-18, -6): ANA KARGO DEPOSU (Main_Warehouse yaninda, x=-12 yoluna bakar)
                        BuildDepotBlock(blockGo.transform, center);
                    }
                    else if (gx == 2 && gz == 2)
                    {
                        // (-6, -6): OTO YIKAMA & SERVIS ISTASYONU (Deponun tam karsisinda!)
                        BuildCarWashBlock(blockGo.transform, center);
                    }
                    else if (gx == 3 && gz == 2)
                    {
                        // (+6, -6): SEHIR MERKEZ PARKI
                        BuildCentralParkBlock(blockGo.transform, center);
                    }
                    else if (gx == 2 && gz == 3)
                    {
                        // (-6, +6): MERKEZ SUPERMARKET & KAFE CADDESI
                        BuildTwinCommercialBlock(blockGo.transform, center,
                            "Building_Super Market", "Building_Coffee Shop", "Building_Bakery", 180f);
                    }
                    else if (gx == 3 && gz == 3)
                    {
                        // (+6, +6): LEZZET SOKAGI (Restoran, Pizza, Fast Food)
                        BuildQuadShopBlock(blockGo.transform, center,
                            "Building_Restaurant", "Building_Pizza", "Building_Fast Food", "Building_Chicken Shop");
                    }
                    else if (gx == 1 && gz == 3)
                    {
                        // (-18, +6): ALISVERIS & BUTIK CADDESI
                        BuildQuadShopBlock(blockGo.transform, center,
                            "Building_Clothing", "Building_Books Shop", "Building_Gift Shop", "Building_Drug Store");
                    }
                    else if (gx == 5 && gz == 3)
                    {
                        // (+30, +6): STADYUM (Buyuk Landmark)
                        PlaceScaledBuilding(blockGo.transform, "Building_Stadium", center, 270f, 7.2f, 0.02f);
                        PlacePropAt(blockGo.transform, PrefabNaturesDir, "Natures_Big Tree", center + new Vector3(-3.2f, 0f, -3.2f), 0f, 0.16f);
                        PlacePropAt(blockGo.transform, PrefabNaturesDir, "Natures_Big Tree", center + new Vector3(-3.2f, 0f, 3.2f), 45f, 0.16f);
                    }
                    else if (isParkBlock)
                    {
                        BuildNeighborhoodParkBlock(blockGo.transform, center, gx + gz);
                    }
                    else if (gx <= 1 && gz >= 4)
                    {
                        // KUZEY-BATI: SANAYI & LOJISTIK BOLGESI
                        BuildIndustrialBlock(blockGo.transform, center, gx, gz);
                    }
                    else if (gx >= 4)
                    {
                        // DOGU & KUZEY-DOGU: GOKDELEN & PLAZA BOLGESI
                        BuildSkyscraperPlazaBlock(blockGo.transform, center, gx, gz);
                    }
                    else if (gz >= 4 && gx >= 2 && gx <= 3)
                    {
                        // KUZEY MERKEZ: TICARET & YASAM BLOKLARI
                        BuildDowntownMixedBlock(blockGo.transform, center, gx, gz);
                    }
                    else
                    {
                        // GUNEY & BATI: KONUT MAHALLESI
                        BuildResidentialBlock(blockGo.transform, center, gx, gz);
                    }
                }
            }
        }

        private static void PlaceBlockFoundation(Transform parent, GameObject tilePrefab, Vector3 center)
        {
            if (tilePrefab == null) return;
            float subSize = 3.70f; // 2 x 3.70 = 7.40 birim (8.0 blok icinde 0.30 kaldirim nefes payi)
            float off = subSize * 0.5f;
            Vector3[] offsets =
            {
                new Vector3(-off, 0f, -off),
                new Vector3( off, 0f, -off),
                new Vector3(-off, 0f,  off),
                new Vector3( off, 0f,  off)
            };

            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject pad = PlaceTileExact(
                    tilePrefab, parent, $"Block_Park_Pad_{i}",
                    center + offsets[i], 0f, subSize, subSize, 0.01f, disableShadows: true);
                if (pad != null) pad.isStatic = true;
            }
        }

        private static void BuildDepotBlock(Transform parent, Vector3 center)
        {
            // Ana Kargo Deposu (Ozel Blender modeli varsa onu kullan, yoksa Building_Factory yedek)
            CustomDepotModelApplier.PrepareUrpMaterials();
            GameObject customDepot = CustomDepotModelApplier.PlaceCustomDepotBuilding(
                parent, center, 270f, 7.6f, 0.02f);
            if (customDepot == null)
            {
                PlaceScaledBuilding(parent, "Building_Factory", center + new Vector3(-0.4f, 0f, 0.2f), 90f, 6.2f, 0.02f);
            }

            // Depo onunde bekleyen lojistik kamyon + trafik bariyeri + agaclar
            PlacePropAt(parent, PrefabVehiclesStaticDir, "Vehicle_Truck_color02", center + new Vector3(2.3f, 0.02f, -2.2f), 0f, 0.17f);
            PlacePropAt(parent, PrefabPropsDir, "Props_Traffic Control Barrier Fence", center + new Vector3(2.8f, 0.02f, 2.4f), 90f, 0.20f);
            PlacePropAt(parent, PrefabPropsDir, "Props_Traffic cone", center + new Vector3(2.8f, 0.02f, 1.3f), 0f, 0.22f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Cube Tree", center + new Vector3(-3.0f, 0.02f, -2.9f), 0f, 0.18f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Cube Tree", center + new Vector3(-3.0f, 0.02f, 2.9f), 0f, 0.18f);
        }

        private static void BuildCarWashBlock(Transform parent, Vector3 center)
        {
            // Oto Yikama & Servis Istasyonu (Kuzeye, z=0 ana bulvara bakar!)
            PlaceScaledBuilding(parent, "Building_Auto Service", center + new Vector3(0f, 0f, -0.5f), 0f, 6.0f, 0.02f);

            // On bahcede bekleyen arac + sus bitkileri + koniler
            PlacePropAt(parent, PrefabVehiclesStaticDir, "Vehicle_Car_color01", center + new Vector3(-1.8f, 0.02f, 2.4f), 90f, 0.17f);
            PlacePropAt(parent, PrefabPropsDir, "Props_Traffic cone", center + new Vector3(2.4f, 0.02f, 2.5f), 0f, 0.22f);
            PlacePropAt(parent, PrefabPropsDir, "Props_Hydrant", center + new Vector3(3.0f, 0.02f, 2.9f), 0f, 0.22f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Pot Bush_big", center + new Vector3(-3.0f, 0.02f, 2.8f), 0f, 0.20f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Fir Tree", center + new Vector3(2.9f, 0.02f, -2.9f), 0f, 0.18f);
        }

        private static void BuildCentralParkBlock(Transform parent, Vector3 center)
        {
            // Yesil Merkez Park: buyuk golgeli agaclar, calilar, banklar, kayalar
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Big Tree", center + new Vector3(0f, 0.02f, 0f), 15f, 0.24f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Fir Tree", center + new Vector3(-2.3f, 0.02f, -2.2f), 0f, 0.20f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Fir Tree", center + new Vector3(2.3f, 0.02f, 2.2f), 40f, 0.21f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Cube Tree", center + new Vector3(-2.2f, 0.02f, 2.1f), 0f, 0.18f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Cube Tree", center + new Vector3(2.2f, 0.02f, -2.1f), 90f, 0.18f);

            PlacePropAt(parent, PrefabNaturesDir, "Natures_Bush_01", center + new Vector3(-1.2f, 0.02f, 0.2f), 0f, 0.20f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Bush_02", center + new Vector3(1.4f, 0.02f, -0.4f), 60f, 0.20f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Bush_03", center + new Vector3(0.3f, 0.02f, 2.3f), 30f, 0.20f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Rock_small", center + new Vector3(-1.4f, 0.02f, -1.5f), 25f, 0.20f);

            PlacePropAt(parent, PrefabPropsDir, "Props_Bench_1", center + new Vector3(0f, 0.02f, -2.5f), 0f, 0.22f);
            PlacePropAt(parent, PrefabPropsDir, "Props_Bench_2", center + new Vector3(-2.5f, 0.02f, 0f), 90f, 0.22f);
            PlacePropAt(parent, PrefabPropsDir, "Props_Dustbin", center + new Vector3(1.1f, 0.02f, -2.6f), 0f, 0.22f);
        }

        private static void BuildNeighborhoodParkBlock(Transform parent, Vector3 center, int seed)
        {
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Big Tree", center + new Vector3(-1.5f, 0.02f, 1.4f), seed * 37f, 0.22f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Fir Tree", center + new Vector3(1.8f, 0.02f, -1.6f), seed * 23f, 0.20f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Cube Tree", center + new Vector3(1.6f, 0.02f, 1.7f), 0f, 0.18f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Bush_01", center + new Vector3(-1.6f, 0.02f, -1.5f), 0f, 0.22f);
            PlacePropAt(parent, PrefabNaturesDir, "Natures_Rock_Big", center + new Vector3(-0.3f, 0.02f, -2.1f), 45f, 0.16f);
            PlacePropAt(parent, PrefabPropsDir, "Props_Bench_1", center + new Vector3(0f, 0.02f, 0.3f), 0f, 0.22f);
        }

        private static void BuildTwinCommercialBlock(Transform parent, Vector3 center, string mainBuilding, string shopA, string shopB, float mainRot)
        {
            PlaceScaledBuilding(parent, mainBuilding, center + new Vector3(0f, 0f, 1.5f), mainRot, 5.2f, 0.02f);
            PlaceScaledBuilding(parent, shopA, center + new Vector3(-1.75f, 0f, -1.75f), 180f, 3.1f, 0.02f);
            PlaceScaledBuilding(parent, shopB, center + new Vector3(1.75f, 0f, -1.75f), 180f, 3.1f, 0.02f);
        }

        private static void BuildQuadShopBlock(Transform parent, Vector3 center, string b1, string b2, string b3, string b4)
        {
            PlaceScaledBuilding(parent, b1, center + new Vector3(-1.75f, 0f, -1.75f), 180f, 3.1f, 0.02f);
            PlaceScaledBuilding(parent, b2, center + new Vector3( 1.75f, 0f, -1.75f), 180f, 3.1f, 0.02f);
            PlaceScaledBuilding(parent, b3, center + new Vector3(-1.75f, 0f,  1.75f),   0f, 3.1f, 0.02f);
            PlaceScaledBuilding(parent, b4, center + new Vector3( 1.75f, 0f,  1.75f),   0f, 3.1f, 0.02f);
        }

        private static void BuildResidentialBlock(Transform parent, Vector3 center, int gx, int gz)
        {
            // Kose blokta Benzin Istasyonu
            if (gx == 2 && gz == 1)
            {
                PlaceScaledBuilding(parent, "Building_Gas Station", center, 0f, 6.2f, 0.02f);
                PlacePropAt(parent, PrefabVehiclesStaticDir, "Vehicle_Taxi", center + new Vector3(1.8f, 0.02f, 2.3f), 90f, 0.17f);
                return;
            }

            // Apartman + 2 Ev veya 4 Villa karmasi
            int hash = gx * 7 + gz * 13;
            string[] resColors = { "Building_Residential_color01", "Building_Residential_color02", "Building_Residential_color03" };
            string[] houses =
            {
                "Building_House_01_color01", "Building_House_01_color02", "Building_House_01_color03",
                "Building_House_02_color01", "Building_House_02_color02", "Building_House_02_color03",
                "Building_House_03_color01", "Building_House_03_color02", "Building_House_03_color03",
                "Building_House_04_color01", "Building_House_04_color02", "Building_House_04_color03"
            };

            if ((gx + gz) % 2 == 0)
            {
                PlaceScaledBuilding(parent, resColors[hash % resColors.Length], center + new Vector3(-1.6f, 0f, 1.5f), 0f, 3.4f, 0.02f);
                PlaceScaledBuilding(parent, houses[(hash + 1) % houses.Length], center + new Vector3(1.8f, 0f, 1.6f), 90f, 2.9f, 0.02f);
                PlaceScaledBuilding(parent, houses[(hash + 4) % houses.Length], center + new Vector3(-1.7f, 0f, -1.7f), 180f, 2.9f, 0.02f);
                PlacePropAt(parent, PrefabNaturesDir, "Natures_Fir Tree", center + new Vector3(1.8f, 0.02f, -1.6f), 0f, 0.20f);
                PlacePropAt(parent, PrefabNaturesDir, "Natures_Bush_02", center + new Vector3(0.7f, 0.02f, -2.3f), 0f, 0.20f);
            }
            else
            {
                PlaceScaledBuilding(parent, houses[(hash + 0) % houses.Length], center + new Vector3(-1.75f, 0f, -1.75f), 180f, 2.95f, 0.02f);
                PlaceScaledBuilding(parent, houses[(hash + 3) % houses.Length], center + new Vector3( 1.75f, 0f, -1.75f), 180f, 2.95f, 0.02f);
                PlaceScaledBuilding(parent, houses[(hash + 6) % houses.Length], center + new Vector3(-1.75f, 0f,  1.75f),   0f, 2.95f, 0.02f);
                PlaceScaledBuilding(parent, houses[(hash + 9) % houses.Length], center + new Vector3( 1.75f, 0f,  1.75f),   0f, 2.95f, 0.02f);
            }
        }

        private static void BuildIndustrialBlock(Transform parent, Vector3 center, int gx, int gz)
        {
            int idx = gx + gz * 2;
            if (gx == 0 && gz == 5)
            {
                PlaceScaledBuilding(parent, "Building_Factory", center + new Vector3(-0.4f, 0f, -0.4f), 90f, 5.8f, 0.02f);
                PlacePropAt(parent, PrefabPropsDir, "Props_Windmill", center + new Vector3(2.4f, 0.02f, 2.4f), 30f, 0.18f);
            }
            else if (gx == 1 && gz == 4)
            {
                PlaceScaledBuilding(parent, "Building_Gas Station", center + new Vector3(0f, 0f, -0.8f), 180f, 5.4f, 0.02f);
                PlacePropAt(parent, PrefabVehiclesStaticDir, "Vehicle_Container_color02", center + new Vector3(-0.4f, 0.02f, 2.2f), 90f, 0.16f);
            }
            else
            {
                string bName = (idx % 2 == 0) ? "Building_Factory" : "Building_Auto Service";
                PlaceScaledBuilding(parent, bName, center + new Vector3(0f, 0f, 0f), (idx % 4) * 90f, 5.8f, 0.02f);
                PlacePropAt(parent, PrefabPropsDir, "Props_BillBoard_large", center + new Vector3(2.6f, 0.02f, -2.6f), 45f, 0.16f);
            }
        }

        private static void BuildSkyscraperPlazaBlock(Transform parent, Vector3 center, int gx, int gz)
        {
            string[] skyBig = { "Building Sky_big_color01", "Building Sky_big_color02", "Building Sky_big_color03" };
            string[] skySmall = { "Building Sky_small_color01", "Building Sky_small_color02", "Building Sky_small_color03" };
            int hash = gx * 5 + gz * 11;

            if ((gx + gz) % 2 == 0)
            {
                // 1 Buyuk Gokdelen + 1 Kucuk Kule + yesil kose
                PlaceScaledBuilding(parent, skyBig[hash % 3], center + new Vector3(-1.3f, 0f, 1.3f), 90f * (hash % 4), 4.0f, 0.02f);
                PlaceScaledBuilding(parent, skySmall[(hash + 1) % 3], center + new Vector3(1.8f, 0f, -1.6f), 90f * ((hash + 1) % 4), 3.3f, 0.02f);
                PlacePropAt(parent, PrefabNaturesDir, "Natures_Cube Tree", center + new Vector3(-2.3f, 0.02f, -2.2f), 0f, 0.18f);
                PlacePropAt(parent, PrefabPropsDir, "Props_BillBoard_medium", center + new Vector3(2.4f, 0.02f, 2.2f), 225f, 0.17f);
            }
            else
            {
                PlaceScaledBuilding(parent, skySmall[hash % 3], center + new Vector3(-1.65f, 0f, -1.65f), 0f, 3.3f, 0.02f);
                PlaceScaledBuilding(parent, skySmall[(hash + 2) % 3], center + new Vector3(1.65f, 0f, 1.65f), 180f, 3.3f, 0.02f);
                PlaceScaledBuilding(parent, (hash % 2 == 0) ? "Building_Bar" : "Building_Music Store", center + new Vector3(1.7f, 0f, -1.7f), 270f, 3.0f, 0.02f);
                PlacePropAt(parent, PrefabNaturesDir, "Natures_Big Tree", center + new Vector3(-1.8f, 0.02f, 1.8f), 20f, 0.18f);
            }
        }

        private static void BuildDowntownMixedBlock(Transform parent, Vector3 center, int gx, int gz)
        {
            if (gx == 2 && gz == 4)
            {
                BuildQuadShopBlock(parent, center,
                    "Building_Shoes Shop", "Building_Fruits  Shop", "Building_Music Store", "Building_Bar");
            }
            else if (gx == 3 && gz == 4)
            {
                BuildTwinCommercialBlock(parent, center,
                    "Building_Super Market", "Building_Coffee Shop", "Building_Gift Shop", 0f);
            }
            else
            {
                PlaceScaledBuilding(parent, "Building Sky_small_color02", center + new Vector3(-1.5f, 0f, 1.4f), 0f, 3.4f, 0.02f);
                PlaceScaledBuilding(parent, "Building_Residential_color01", center + new Vector3(1.7f, 0f, -1.5f), 180f, 3.3f, 0.02f);
                PlacePropAt(parent, PrefabNaturesDir, "Natures_Big Tree", center + new Vector3(-1.8f, 0.02f, -1.8f), 0f, 0.18f);
                PlacePropAt(parent, PrefabPropsDir, "Props_Bus Stop", center + new Vector3(2.2f, 0.02f, 2.3f), 0f, 0.20f);
            }
        }

        private static void PlaceCornerStreetFurniture(Transform propsParent, Vector3 blockCenter, int gx, int gz)
        {
            // Sokak lambasi: her blogun iki capraz kosesinde (blok icinde ±3.45, yolu hic kapatmaz)
            PlacePropAt(propsParent, PrefabPropsDir, "Props_Street Light",
                blockCenter + new Vector3(-3.45f, 0.02f, -3.45f), 45f, 0.20f);
            PlacePropAt(propsParent, PrefabPropsDir, "Props_Street Light",
                blockCenter + new Vector3(3.45f, 0.02f, 3.45f), 225f, 0.20f);

            // Ana bulvar (z=0 / x=0) kavsaklarina trafik isigi
            if ((gx == 2 || gx == 3) && (gz == 2 || gz == 3))
            {
                PlacePropAt(propsParent, PrefabPropsDir, "Props_Traffic Signal_small",
                    blockCenter + new Vector3(3.40f, 0.02f, -3.40f), 0f, 0.20f);
            }
        }

        private static void BuildOuterPerimeter(Transform parent)
        {
            // Sehir siniri (-42..+42) disinda hafif orman / tepe cercevesi
            float[] ringPositions = { -42f, -32f, -22f, -12f, -2f, 8f, 18f, 28f, 38f };
            string[] trees = { "Natures_Big Tree", "Natures_Fir Tree", "Natures_Cube Tree" };

            for (int i = 0; i < ringPositions.Length; i++)
            {
                float p = ringPositions[i];
                string tA = trees[i % trees.Length];
                string tB = trees[(i + 1) % trees.Length];
                string tC = trees[(i + 2) % trees.Length];

                // Guney & Kuzey dis serit
                PlacePropAt(parent, PrefabNaturesDir, tA, new Vector3(p, 0f, -43.5f - (i % 2) * 3f), i * 31f, 0.25f);
                PlacePropAt(parent, PrefabNaturesDir, tB, new Vector3(p, 0f,  43.5f + (i % 2) * 3f), i * 47f, 0.25f);
                // Bati & Dogu dis serit
                PlacePropAt(parent, PrefabNaturesDir, tC, new Vector3(-43.5f - (i % 2) * 3f, 0f, p), i * 29f, 0.25f);
                PlacePropAt(parent, PrefabNaturesDir, tA, new Vector3( 43.5f + (i % 2) * 3f, 0f, p), i * 53f, 0.25f);
            }
        }

        // ==================================================================
        // YARDIMCI YERLESTIRME & BOUNDS HIZALAMA METOTLARI
        // ==================================================================
        private static GameObject PlaceTileExact(
            GameObject prefab,
            Transform parent,
            string instanceName,
            Vector3 targetCenter,
            float rotY,
            float targetWidthX,
            float targetLengthZ,
            float targetMinY,
            bool disableShadows)
        {
            if (prefab == null) return null;

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = instanceName;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one * NativeScale;

            Bounds b = CalculateWorldBounds(go);
            if (b.size.x > 0.001f && b.size.z > 0.001f)
            {
                float sx = targetWidthX / b.size.x;
                float sz = targetLengthZ / b.size.z;
                // Lokal X/Z eksenleri rotY=90 ise yer degistirir
                bool swapped = Mathf.Abs(Mathf.DeltaAngle(rotY, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(rotY, 270f)) < 1f;
                Vector3 ls = go.transform.localScale;
                go.transform.localScale = new Vector3(
                    ls.x * (swapped ? sz : sx),
                    ls.y,
                    ls.z * (swapped ? sx : sz));
                b = CalculateWorldBounds(go);
            }

            go.transform.position += new Vector3(
                targetCenter.x - b.center.x,
                targetMinY - b.min.y,
                targetCenter.z - b.center.z);

            if (disableShadows)
            {
                foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
                    mr.shadowCastingMode = ShadowCastingMode.Off;
            }

            return go;
        }

        private static GameObject PlaceScaledBuilding(
            Transform parent,
            string prefabName,
            Vector3 targetCenter,
            float rotY,
            float maxFootprint,
            float baseY)
        {
            GameObject prefab = LoadPrefab(PrefabBuildingsDir, prefabName);
            if (prefab == null) return null;

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = prefabName;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one * NativeScale;

            Bounds b = CalculateWorldBounds(go);
            float maxSide = Mathf.Max(b.size.x, b.size.z);
            if (maxSide > maxFootprint && maxSide > 0.001f)
            {
                float shrink = maxFootprint / maxSide;
                go.transform.localScale *= shrink;
                b = CalculateWorldBounds(go);
            }

            go.transform.position += new Vector3(
                targetCenter.x - b.center.x,
                baseY - b.min.y,
                targetCenter.z - b.center.z);

            go.isStatic = true;
            return go;
        }

        private static GameObject PlacePropAt(
            Transform parent,
            string folder,
            string prefabName,
            Vector3 targetPos,
            float rotY,
            float scale)
        {
            GameObject prefab = LoadPrefab(folder, prefabName);
            if (prefab == null) return null;

            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = prefabName;
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            go.transform.localScale = Vector3.one * scale;

            Bounds b = CalculateWorldBounds(go);
            go.transform.position += new Vector3(
                targetPos.x - b.center.x,
                targetPos.y - b.min.y,
                targetPos.z - b.center.z);

            go.isStatic = true;
            return go;
        }

        private static Bounds CalculateWorldBounds(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0)
                return new Bounds(go.transform.position, Vector3.one * 0.1f);

            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static GameObject LoadPrefab(string folder, string prefabName)
        {
            string fullPath = $"{folder}/{prefabName}.prefab";
            if (PrefabCache.TryGetValue(fullPath, out GameObject cached))
                return cached;

            GameObject loaded = AssetDatabase.LoadAssetAtPath<GameObject>(fullPath);
            if (loaded == null)
                Debug.LogWarning($"[SimplePolyCityBuilder] Prefab yuklenemedi: {fullPath}");

            PrefabCache[fullPath] = loaded;
            return loaded;
        }

        private static GameObject CreateGroup(Transform parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void ToggleLegacyVisuals(Transform cityWorld, bool active)
        {
            for (int i = 0; i < LegacyCityGroups.Length; i++)
            {
                Transform t = cityWorld.Find(LegacyCityGroups[i]);
                if (t != null) t.gameObject.SetActive(active);
            }

            // Main_Warehouse kendisi aktif kalir (referans korunur), sadece eski primitif cocuklari gizlenir
            Transform mainWh = cityWorld.Find("Main_Warehouse");
            if (mainWh != null)
            {
                for (int i = 0; i < mainWh.childCount; i++)
                {
                    mainWh.GetChild(i).gameObject.SetActive(active);
                }
            }
        }

        private static void StyleOuterGround(Transform cityWorld)
        {
            Transform ground = cityWorld.Find("City_Ground");
            if (ground == null) return;

            ground.localPosition = new Vector3(0f, -0.55f, 0f);
            ground.localScale = new Vector3(160f, 1f, 160f);

            MeshRenderer mr = ground.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
                if (urpLit != null)
                {
                    string matPath = "Assets/Art/Materials/Mat_CityOuterGrass_URP.mat";
                    Material grassMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (grassMat == null)
                    {
                        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
                        if (!AssetDatabase.IsValidFolder("Assets/Art/Materials")) AssetDatabase.CreateFolder("Assets/Art", "Materials");
                        grassMat = new Material(urpLit);
                        AssetDatabase.CreateAsset(grassMat, matPath);
                    }
                    grassMat.shader = urpLit;
                    grassMat.SetColor("_BaseColor", new Color(0.45f, 0.67f, 0.36f, 1f));
                    if (grassMat.HasProperty("_Smoothness")) grassMat.SetFloat("_Smoothness", 0.05f);
                    EditorUtility.SetDirty(grassMat);
                    mr.sharedMaterial = grassMat;
                }
            }
        }

        private static void PolishDaylight()
        {
            GameObject lightGo = GameObject.Find("Directional Light");
            if (lightGo != null)
            {
                lightGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                Light l = lightGo.GetComponent<Light>();
                if (l != null)
                {
                    l.color = new Color(1.0f, 0.96f, 0.89f, 1f);
                    l.intensity = 1.25f;
                    l.shadowStrength = 0.45f;
                }
            }
        }
    }
}
