#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YOLO.Praktikum13;

namespace YOLO.Praktikum13.Editor
{
    /// <summary>
    /// Tool otomatis di Unity Editor (Menu: YOLO -> P13 ...) untuk:
    /// 1. Mengonfigurasi Texture Importer (Normal Map & Linear MetallicSmoothness)
    /// 2. Membuat 7 Material URP/Lit dengan karakter permukaan berbeda (Logam, Beton, Kayu, Baja, Kaca, Emisi)
    /// 3. Membangun Prefab SciFi Crate & lingkungan Sci-Fi Cargo Bay lengkap dengan Collider & Static GI
    /// 4. Menyimpan 2 versi pencahayaan: P13_SciFiBay_Day.unity & P13_SciFiBay_Night.unity
    /// 5. Memasang Global Volume (ACES, Bloom, Color Adjustments, Depth of Field) & 4 Kamera Showcase
    /// </summary>
    public static class YOLO_P13_SceneBuilder
    {
        private const string TexRoot = "Assets/Textures";
        private const string MatRoot = "Assets/Materials";
        private const string ModelRoot = "Assets/Models";
        private const string PrefabRoot = "Assets/Prefabs";
        private const string SceneRoot = "Assets/Scenes";
        private const string SettingsRoot = "Assets/Settings";

        [MenuItem("YOLO/P13 - 1. Setup Textures & URP Materials", priority = 10)]
        public static void SetupTexturesAndMaterials()
        {
            EnsureFolders();
            ConfigureTextureImporters();
            BuildAllMaterials();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[YOLO P13] Semua tekstur & material URP/Lit berhasil dikonfigurasi.");
        }

        [MenuItem("YOLO/P13 - 2. Build Complete Day & Night Scenes", priority = 11)]
        private static void BuildBothScenesFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                BuildBothScenes();
        }

        public static void BuildBothScenes()
        {
            EnsureFolders();
            ConfigureTextureImporters();
            var mats = BuildAllMaterials();
            if (AssetImporter.GetAtPath($"{ModelRoot}/SciFi_Crate.fbx") is ModelImporter crateImporter &&
                !crateImporter.generateSecondaryUV)
            {
                crateImporter.generateSecondaryUV = true;
                crateImporter.SaveAndReimport();
            }
            var cratePrefab = BuildOrUpdateCratePrefab(mats.crateMat, mats.emissiveCyanMat);

            BuildScene(isNight: false, mats, cratePrefab, $"{SceneRoot}/P13_SciFiBay_Day.unity");
            BuildScene(isNight: true, mats, cratePrefab, $"{SceneRoot}/P13_SciFiBay_Night.unity");

            // Buka kembali scene Day sebagai default dan tambahkan keduanya ke Build Settings
            EditorSceneManager.OpenScene($"{SceneRoot}/P13_SciFiBay_Day.unity", OpenSceneMode.Single);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{SceneRoot}/P13_SciFiBay_Day.unity", true),
                new EditorBuildSettingsScene($"{SceneRoot}/P13_SciFiBay_Night.unity", true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[YOLO P13] Scene Day dan Night berhasil dibuat.");
        }

        [MenuItem("YOLO/P13 - 3. Bake Lighting Current Scene (Mixed GI)", priority = 12)]
        public static void BakeCurrentScene()
        {
            if (!Lightmapping.BakeAsync())
            {
                Debug.LogError("[YOLO P13] Lightmap baking gagal dimulai.");
                return;
            }
            Debug.Log("[YOLO P13] Memulai Lightmap Baking (Mixed GI) untuk scene aktif. Pantau progress di pojok kanan bawah Unity Editor.");
        }

        private static void EnsureFolders()
        {
            string[] dirs = { TexRoot, MatRoot, ModelRoot, PrefabRoot, SceneRoot, SettingsRoot };
            foreach (var d in dirs)
            {
                if (!AssetDatabase.IsValidFolder(d))
                {
                    string parent = Path.GetDirectoryName(d).Replace("\\", "/");
                    string name = Path.GetFileName(d);
                    AssetDatabase.CreateFolder(parent, name);
                }
            }
        }

        private static void ConfigureTextureImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { TexRoot });
            foreach (string g in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(g);
                string file = Path.GetFileName(path).ToLowerInvariant();
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (file.Contains("normal"))
                {
                    if (importer.textureType != TextureImporterType.NormalMap)
                    {
                        importer.textureType = TextureImporterType.NormalMap;
                        changed = true;
                    }
                }
                else if (file.Contains("metallic") || file.Contains("smoothness") || file.Contains("occlusion") || file.Contains("roughness"))
                {
                    if (importer.sRGBTexture)
                    {
                        importer.sRGBTexture = false;
                        changed = true;
                    }
                }

                if (changed) importer.SaveAndReimport();
            }
        }

        private struct MaterialSet
        {
            public Material crateMat;
            public Material helmetMat;
            public Material concreteMat;
            public Material steelWallMat;
            public Material woodPalletMat;
            public Material glassConsoleMat;
            public Material emissiveCyanMat;
            public Material emissiveWarmMat;
            public Material darkTrimMat;
        }

        private static MaterialSet BuildAllMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                Debug.LogError("[YOLO P13] Shader 'Universal Render Pipeline/Lit' tidak ditemukan! Pastikan proyek memakai template Unity URP.");
                urpLit = Shader.Find("Standard");
            }

            var set = new MaterialSet();

            // 1. Logam/Cat Metalik: SciFi Crate (Aset Kelompok P10)
            set.crateMat = CreateOrUpdateURPMaterial(
                $"{MatRoot}/MAT_SciFiCrate.mat", urpLit,
                baseMap: LoadTex("crate_base_color.png"),
                metallicMap: LoadTex("crate_metallic_smoothness.png"),
                normalMap: LoadTex("crate_normal.png"),
                emissionMap: LoadTex("crate_emission.png"),
                occlusionMap: null,
                baseColor: Color.white,
                metallic: 1.0f,
                smoothness: 0.85f,
                normalScale: 1.0f,
                tiling: Vector2.one,
                emissionColor: new Color(0.25f, 1.85f, 2.35f)
            );

            // 2. Logam Tempur: Damaged Helmet (Aset Eksternal PBR)
            set.helmetMat = CreateOrUpdateURPMaterial(
                $"{MatRoot}/MAT_DamagedHelmet.mat", urpLit,
                baseMap: LoadTex("helmet_base_color.png"),
                metallicMap: LoadTex("helmet_metallic_smoothness.png"),
                normalMap: LoadTex("helmet_normal.png"),
                emissionMap: LoadTex("helmet_emission.png"),
                occlusionMap: LoadTex("helmet_occlusion.png"),
                baseColor: Color.white,
                metallic: 1.0f,
                smoothness: 0.90f,
                normalScale: 1.0f,
                tiling: Vector2.one,
                emissionColor: new Color(1.9f, 1.15f, 0.35f)
            );

            // 3. Beton / Batu Kasar: Lantai Hangar
            set.concreteMat = CreateOrUpdateURPMaterial(
                $"{MatRoot}/MAT_ConcreteFloor.mat", urpLit,
                baseMap: LoadTex("concrete_base.png"),
                metallicMap: LoadTex("concrete_metallic_smoothness.png"),
                normalMap: LoadTex("concrete_normal.png"),
                emissionMap: null,
                occlusionMap: null,
                baseColor: new Color(0.88f, 0.90f, 0.94f),
                metallic: 0.0f,
                smoothness: 0.25f,
                normalScale: 1.15f,
                tiling: new Vector2(6f, 6f),
                emissionColor: null
            );

            // 4. Baja Industri: Dinding, Pilar & Pintu
            set.steelWallMat = CreateOrUpdateURPMaterial(
                $"{MatRoot}/MAT_SteelWall.mat", urpLit,
                baseMap: LoadTex("steel_base.png"),
                metallicMap: LoadTex("steel_metallic_smoothness.png"),
                normalMap: LoadTex("steel_normal.png"),
                emissionMap: null,
                occlusionMap: null,
                baseColor: new Color(0.82f, 0.86f, 0.92f),
                metallic: 0.85f,
                smoothness: 0.62f,
                normalScale: 1.0f,
                tiling: new Vector2(3f, 1.5f),
                emissionColor: null
            );

            // 5. Kayu Palet / Meja Kerja
            set.woodPalletMat = CreateOrUpdateURPMaterial(
                $"{MatRoot}/MAT_WoodPallet.mat", urpLit,
                baseMap: LoadTex("wood_base.png"),
                metallicMap: LoadTex("wood_metallic_smoothness.png"),
                normalMap: LoadTex("wood_normal.png"),
                emissionMap: null,
                occlusionMap: null,
                baseColor: Color.white,
                metallic: 0.0f,
                smoothness: 0.32f,
                normalScale: 1.0f,
                tiling: new Vector2(1.5f, 1.5f),
                emissionColor: null
            );

            // 6. Kaca Konsol Transparan
            set.glassConsoleMat = CreateOrUpdateURPMaterial(
                $"{MatRoot}/MAT_GlassConsole.mat", urpLit,
                baseMap: null, metallicMap: null, normalMap: null, emissionMap: null, occlusionMap: null,
                baseColor: new Color(0.45f, 0.78f, 0.95f, 0.32f),
                metallic: 0.1f,
                smoothness: 0.92f,
                normalScale: 1.0f,
                tiling: Vector2.one,
                emissionColor: new Color(0.08f, 0.35f, 0.55f)
            );
            set.glassConsoleMat.SetFloat("_Surface", 1f); // Transparent
            set.glassConsoleMat.SetOverrideTag("RenderType", "Transparent");
            set.glassConsoleMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            set.glassConsoleMat.SetShaderPassEnabled("ShadowCaster", false);
            set.glassConsoleMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            set.glassConsoleMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            set.glassConsoleMat.SetInt("_ZWrite", 0);
            set.glassConsoleMat.renderQueue = 3000;

            // 7. Emissive Strip & Dark Frame
            set.emissiveCyanMat = CreateOrUpdateURPMaterial(
                $"{MatRoot}/MAT_EmissiveCyan.mat", urpLit,
                null, null, null, null, null,
                new Color(0.15f, 0.75f, 0.95f), 0.1f, 0.8f, 1f, Vector2.one,
                new Color(0.25f, 2.1f, 2.8f)
            );

            set.emissiveWarmMat = CreateOrUpdateURPMaterial(
                $"{MatRoot}/MAT_EmissiveWarm.mat", urpLit,
                null, null, null, null, null,
                new Color(1.0f, 0.94f, 0.85f), 0.0f, 0.5f, 1f, Vector2.one,
                new Color(2.4f, 2.25f, 1.95f)
            );

            set.darkTrimMat = CreateOrUpdateURPMaterial(
                $"{MatRoot}/MAT_DarkTrim.mat", urpLit,
                null, null, null, null, null,
                new Color(0.12f, 0.14f, 0.18f), 0.75f, 0.45f, 1f, Vector2.one, null
            );

            return set;
        }

        private static Texture2D LoadTex(string filename)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexRoot}/{filename}");
        }

        private static Material CreateOrUpdateURPMaterial(
            string assetPath, Shader shader,
            Texture2D baseMap, Texture2D metallicMap, Texture2D normalMap,
            Texture2D emissionMap, Texture2D occlusionMap,
            Color baseColor, float metallic, float smoothness,
            float normalScale, Vector2 tiling, Color? emissionColor)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", baseColor);
            if (baseMap != null) mat.SetTexture("_BaseMap", baseMap);
            mat.SetTextureScale("_BaseMap", tiling);

            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            if (metallicMap != null)
            {
                mat.SetTexture("_MetallicGlossMap", metallicMap);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }

            if (normalMap != null)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetFloat("_BumpScale", normalScale);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (occlusionMap != null)
            {
                mat.SetTexture("_OcclusionMap", occlusionMap);
                mat.SetFloat("_OcclusionStrength", 1.0f);
            }

            if (emissionColor.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor.Value);
                if (emissionMap != null) mat.SetTexture("_EmissionMap", emissionMap);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildOrUpdateCratePrefab(Material crateMat, Material emissiveMat)
        {
            string prefabPath = $"{PrefabRoot}/PF_SciFiCrate.prefab";

            // Cek apakah model FBX/GLB hasil ekspor Blender sudah ada di Assets/Models/
            GameObject importedCrate =
                AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelRoot}/SciFi_Crate.fbx") ??
                AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelRoot}/P10_YOLO_SciFiCrate.fbx") ??
                AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelRoot}/P10_YOLO_Scene.glb");

            GameObject root = new GameObject("PF_SciFiCrate");

            if (importedCrate != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(importedCrate);
                instance.name = "Mesh_SciFiCrate";
                instance.transform.SetParent(root.transform, false);
                foreach (var r in instance.GetComponentsInChildren<MeshRenderer>())
                {
                    r.sharedMaterial = crateMat;
                }
                // Pastikan ada BoxCollider rapi sesuai bounds
                Bounds b = FitModel(instance, 1.35f);
                var col = root.AddComponent<BoxCollider>();
                col.center = b.center;
                col.size = b.size;
            }
            else
            {
                // Fallback prosedural hard-surface SciFi Crate jika FBX belum diekspor
                var body = CreatePrimitiveChild(root.transform, "Crate_Body", PrimitiveType.Cube,
                    new Vector3(0, 0.45f, 0), new Vector3(1.25f, 0.90f, 0.92f), crateMat, false);
                CreatePrimitiveChild(root.transform, "Crate_Lid", PrimitiveType.Cube,
                    new Vector3(0, 0.94f, 0), new Vector3(1.30f, 0.10f, 0.97f), crateMat, false);
                CreatePrimitiveChild(root.transform, "Crate_LED_Front", PrimitiveType.Cube,
                    new Vector3(0, 0.72f, 0.468f), new Vector3(0.46f, 0.06f, 0.02f), emissiveMat, false);
                CreatePrimitiveChild(root.transform, "Crate_LED_Back", PrimitiveType.Cube,
                    new Vector3(0, 0.72f, -0.468f), new Vector3(0.46f, 0.06f, 0.02f), emissiveMat, false);

                var col = root.AddComponent<BoxCollider>();
                col.center = new Vector3(0, 0.50f, 0);
                col.size = new Vector3(1.32f, 1.00f, 0.98f);
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static void BuildScene(bool isNight, MaterialSet mats, GameObject cratePrefab, string savePath)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>($"{SettingsRoot}/Lighting_P13.lighting");
            if (lighting == null)
            {
                lighting = new LightingSettings
                {
                    bakedGI = true,
                    lightmapper = LightingSettings.Lightmapper.ProgressiveCPU,
                    mixedBakeMode = MixedLightingMode.IndirectOnly,
                    lightmapResolution = 12,
                    lightmapMaxSize = 1024,
                    directSampleCount = 16,
                    indirectSampleCount = 64,
                    environmentSampleCount = 32
                };
                AssetDatabase.CreateAsset(lighting, $"{SettingsRoot}/Lighting_P13.lighting");
            }
            Lightmapping.lightingSettings = lighting;

            // Hierarchy Groups (Rubric #1: Rapikan Hierarchy)
            Transform envRoot = new GameObject("--Environment--").transform;
            Transform propsRoot = new GameObject("--Props--").transform;
            Transform interactRoot = new GameObject("--Interactables--").transform;
            Transform lightRoot = new GameObject("--Lighting--").transform;
            Transform postRoot = new GameObject("--PostProcessing--").transform;
            Transform camRoot = new GameObject("--ShowcaseCameras--").transform;
            Transform playerRoot = new GameObject("--Player--").transform;
            Transform uiRoot = new GameObject("--UI--").transform;

            // =========================================================================
            // 1. ARCHITECTURE (Walkable Sci-Fi Cargo Bay 16m x 14m x 5.4m + Annex Room)
            // =========================================================================
            // Main Floor & Side Storage Annex Floor (Beton Kasar)
            CreatePrimitiveChild(envRoot, "Floor_MainBay", PrimitiveType.Cube,
                new Vector3(0f, -0.1f, 0f), new Vector3(16f, 0.2f, 14f), mats.concreteMat, true);
            CreatePrimitiveChild(envRoot, "Floor_AnnexRoom", PrimitiveType.Cube,
                new Vector3(0f, -0.1f, 10f), new Vector3(10f, 0.2f, 6f), mats.concreteMat, true);

            // Outer Walls (Baja Panel + Collider)
            CreatePrimitiveChild(envRoot, "Wall_South", PrimitiveType.Cube,
                new Vector3(0f, 2.7f, -7f), new Vector3(16f, 5.4f, 0.35f), mats.steelWallMat, true);
            CreatePrimitiveChild(envRoot, "Wall_West", PrimitiveType.Cube,
                new Vector3(-8f, 2.7f, 0f), new Vector3(0.35f, 5.4f, 14f), mats.steelWallMat, true);
            CreatePrimitiveChild(envRoot, "Wall_East", PrimitiveType.Cube,
                new Vector3(8f, 2.7f, 0f), new Vector3(0.35f, 5.4f, 14f), mats.steelWallMat, true);

            // North Partition Wall with Door Opening (3m wide x 3.1m tall)
            CreatePrimitiveChild(envRoot, "Wall_North_Left", PrimitiveType.Cube,
                new Vector3(-4.75f, 2.7f, 7f), new Vector3(6.5f, 5.4f, 0.35f), mats.steelWallMat, true);
            CreatePrimitiveChild(envRoot, "Wall_North_Right", PrimitiveType.Cube,
                new Vector3(4.75f, 2.7f, 7f), new Vector3(6.5f, 5.4f, 0.35f), mats.steelWallMat, true);
            CreatePrimitiveChild(envRoot, "Wall_North_Lintel", PrimitiveType.Cube,
                new Vector3(0f, 4.25f, 7f), new Vector3(3.0f, 2.3f, 0.35f), mats.darkTrimMat, true);

            // Annex Back/Side Walls
            CreatePrimitiveChild(envRoot, "Wall_Annex_North", PrimitiveType.Cube,
                new Vector3(0f, 2.7f, 13f), new Vector3(10f, 5.4f, 0.35f), mats.steelWallMat, true);
            CreatePrimitiveChild(envRoot, "Wall_Annex_West", PrimitiveType.Cube,
                new Vector3(-5f, 2.7f, 10f), new Vector3(0.35f, 5.4f, 6f), mats.steelWallMat, true);
            CreatePrimitiveChild(envRoot, "Wall_Annex_East", PrimitiveType.Cube,
                new Vector3(5f, 2.7f, 10f), new Vector3(0.35f, 5.4f, 6f), mats.steelWallMat, true);

            // Ceiling with Skylight Opening so Directional Light casts dramatic beams!
            CreatePrimitiveChild(envRoot, "Ceiling_West", PrimitiveType.Cube,
                new Vector3(-5.25f, 5.4f, 0f), new Vector3(5.5f, 0.3f, 14f), mats.darkTrimMat, true);
            CreatePrimitiveChild(envRoot, "Ceiling_East", PrimitiveType.Cube,
                new Vector3(5.25f, 5.4f, 0f), new Vector3(5.5f, 0.3f, 14f), mats.darkTrimMat, true);
            CreatePrimitiveChild(envRoot, "Ceiling_South", PrimitiveType.Cube,
                new Vector3(0f, 5.4f, -4.5f), new Vector3(5.0f, 0.3f, 5.0f), mats.darkTrimMat, true);
            CreatePrimitiveChild(envRoot, "Ceiling_North", PrimitiveType.Cube,
                new Vector3(0f, 5.4f, 4.5f), new Vector3(5.0f, 0.3f, 5.0f), mats.darkTrimMat, true);
            CreatePrimitiveChild(envRoot, "Ceiling_Annex", PrimitiveType.Cube,
                new Vector3(0f, 5.4f, 10f), new Vector3(10f, 0.3f, 6f), mats.darkTrimMat, true);

            // Skylight Structural Louvers (gives crisp shadows on floor!)
            for (int i = -1; i <= 1; i++)
            {
                CreatePrimitiveChild(envRoot, $"Skylight_Beam_{i + 2}", PrimitiveType.Cube,
                    new Vector3(0f, 5.38f, i * 1.4f), new Vector3(5.2f, 0.22f, 0.22f), mats.darkTrimMat, true);
            }

            // 4 Structural Pillars + Emissive Floor Guide Strips
            Vector3[] pillarPos =
            {
                new Vector3(-6.2f, 2.7f, -4.5f), new Vector3(6.2f, 2.7f, -4.5f),
                new Vector3(-6.2f, 2.7f, 4.5f),  new Vector3(6.2f, 2.7f, 4.5f)
            };
            for (int i = 0; i < pillarPos.Length; i++)
            {
                CreatePrimitiveChild(envRoot, $"Pillar_{i + 1}", PrimitiveType.Cube,
                    pillarPos[i], new Vector3(0.75f, 5.4f, 0.75f), mats.darkTrimMat, true);
            }

            CreatePrimitiveChild(envRoot, "FloorStrip_Left", PrimitiveType.Cube,
                new Vector3(-1.8f, 0.01f, 0.5f), new Vector3(0.08f, 0.02f, 11.5f), mats.emissiveCyanMat, true);
            CreatePrimitiveChild(envRoot, "FloorStrip_Right", PrimitiveType.Cube,
                new Vector3(1.8f, 0.01f, 0.5f), new Vector3(0.08f, 0.02f, 11.5f), mats.emissiveCyanMat, true);

            // =========================================================================
            // 2. PROPS, WOODEN PALLETS, PREFAB CRATES & DAMAGED HELMET FOCAL POINT
            // =========================================================================
            // Wooden Cargo Pallets (Material Kayu)
            CreateWoodPallet(propsRoot, "WoodPallet_West", new Vector3(-4.2f, 0f, -0.5f), mats.woodPalletMat);
            CreateWoodPallet(propsRoot, "WoodPallet_East", new Vector3(4.3f, 0f, 1.4f), mats.woodPalletMat);
            CreateWoodPallet(propsRoot, "WoodPallet_Annex", new Vector3(-2.0f, 0f, 10.2f), mats.woodPalletMat);

            // Prefab SciFi Crate Instances (Static for GI + 1 Hero Interactive Crate)
            SpawnCratePrefab(cratePrefab, propsRoot, "SciFiCrate_Stack_A", new Vector3(-4.2f, 0.18f, -0.5f), Quaternion.Euler(0, 12f, 0), true);
            SpawnCratePrefab(cratePrefab, propsRoot, "SciFiCrate_Stack_B", new Vector3(-4.15f, 0.18f + cratePrefab.GetComponent<BoxCollider>().size.y, -0.48f), Quaternion.Euler(0, -8f, 0), true);
            SpawnCratePrefab(cratePrefab, propsRoot, "SciFiCrate_East_1", new Vector3(4.3f, 0.18f, 1.4f), Quaternion.Euler(0, -24f, 0), true);
            SpawnCratePrefab(cratePrefab, propsRoot, "SciFiCrate_Annex_1", new Vector3(-2.0f, 0.18f, 10.2f), Quaternion.Euler(0, 35f, 0), true);

            // Hero Interactive SciFi Crate near Center-Left + Accent Point Light
            GameObject heroCrate = SpawnCratePrefab(cratePrefab, interactRoot, "SciFiCrate_Hero_Interactive",
                new Vector3(-2.3f, 0.0f, 2.2f), Quaternion.Euler(0, 28f, 0), false);
            Light crateAccentLight = CreateLight(heroCrate.transform, "Crate_EmissionBounceLight", LightType.Point,
                new Vector3(0f, 0.85f, 0.85f), Vector3.zero, new Color(0.25f, 0.85f, 1.0f),
                isNight ? 3.2f : 1.4f, 4.5f, 0f, LightShadows.None, LightmapBakeType.Realtime);
            var crateInspect = heroCrate.AddComponent<InteractableInspectable>();
            crateInspect.Configure(
                "SciFi Cargo Crate (Kelompok YOLO)",
                "Model hard-surface buatan kelompok di Blender (Praktikum 9-10), dikonversi ke Unity URP.\n" +
                "Tekstur: BaseColor, MetallicSmoothness (R+A packed), Normal Map, dan HDR Emission.\n" +
                "Tekan [E] kembali untuk mengganti warna indikator emisi.",
                heroCrate.GetComponentsInChildren<Renderer>(),
                crateAccentLight,
                true
            );

            // Center-Right Inspection Workbench (Kayu + Baja + Kaca + Damaged Helmet)
            Transform bench = new GameObject("Inspection_Workbench").transform;
            bench.SetParent(propsRoot, false);
            bench.position = new Vector3(2.4f, 0f, -1.6f);
            CreatePrimitiveChild(bench, "Bench_Base", PrimitiveType.Cube,
                new Vector3(0f, 0.42f, 0f), new Vector3(1.8f, 0.84f, 1.1f), mats.darkTrimMat, true);
            CreatePrimitiveChild(bench, "Bench_WoodTop", PrimitiveType.Cube,
                new Vector3(0f, 0.88f, 0f), new Vector3(1.92f, 0.08f, 1.22f), mats.woodPalletMat, true);
            CreatePrimitiveChild(bench, "Bench_GlassDisplay", PrimitiveType.Cube,
                new Vector3(0f, 1.25f, -0.48f), new Vector3(1.4f, 0.65f, 0.04f), mats.glassConsoleMat, false);

            // Damaged Helmet Focal Point on Workbench (Interactive #3b)
            GameObject helmetObj = SpawnHelmetOrFallback(interactRoot, new Vector3(2.4f, 0.92f, -1.6f), mats.helmetMat);
            Light helmetGlow = CreateLight(helmetObj.transform, "Helmet_EmissionFill", LightType.Point,
                new Vector3(0f, 0.1f, 0.55f), Vector3.zero, new Color(1.0f, 0.68f, 0.25f),
                isNight ? 2.4f : 0.9f, 3.5f, 0f, LightShadows.None, LightmapBakeType.Realtime);
            var helmetInspect = helmetObj.AddComponent<InteractableInspectable>();
            helmetInspect.Configure(
                "Damaged Sci-Fi Helmet (Aset Eksternal PBR)",
                "Model PBR eksternal (Khronos glTF Sample) sebagai pembanding karakter permukaan logam aus.\n" +
                "Menggunakan peta Albedo, MetallicSmoothness, Normal, Ambient Occlusion, dan Emission.\n" +
                "Diterangi Spot Light inspeksi agar bayangan kontak & specular terlihat tajam.",
                helmetObj.GetComponentsInChildren<Renderer>(),
                helmetGlow,
                false
            );

            // =========================================================================
            // 3. INTERACTABLE #1 (LIGHT SWITCH CONSOLE) & #2 (SLIDING SECURITY DOOR)
            // =========================================================================
            // Sliding Door at North Opening (z = 7)
            GameObject doorRoot = new GameObject("SecurityDoor_Interactive");
            doorRoot.transform.SetParent(interactRoot, false);
            doorRoot.transform.position = new Vector3(0f, 0f, 7f);

            GameObject doorPanel = CreatePrimitiveChild(doorRoot.transform, "Door_SlidingPanel", PrimitiveType.Cube,
                new Vector3(0f, 1.55f, 0f), new Vector3(2.96f, 3.08f, 0.22f), mats.steelWallMat, false);
            GameObject doorBeacon = CreatePrimitiveChild(doorRoot.transform, "Door_StatusBeacon", PrimitiveType.Cube,
                new Vector3(0f, 3.22f, -0.22f), new Vector3(0.95f, 0.14f, 0.08f), mats.emissiveWarmMat, false);
            Light doorLight = CreateLight(doorRoot.transform, "Door_StatusLight", LightType.Point,
                new Vector3(0f, 3.05f, -0.65f), Vector3.zero, new Color(1.0f, 0.45f, 0.1f),
                isNight ? 2.6f : 1.0f, 4.5f, 0f, LightShadows.None, LightmapBakeType.Realtime);
            // Panel kontrol terjangkau dari kedua sisi saat panel pintu masuk ke dinding.
            foreach (float side in new[] { -1f, 1f })
                CreatePrimitiveChild(doorRoot.transform, side < 0f ? "Door_Control_Bay" : "Door_Control_Annex",
                    PrimitiveType.Cube, new Vector3(-1.75f, 1.45f, side * 0.25f),
                    new Vector3(0.22f, 0.28f, 0.16f), mats.emissiveCyanMat, false);
            var doorScript = doorRoot.AddComponent<InteractableDoor>();
            doorScript.Configure(doorPanel.transform, doorBeacon.GetComponent<Renderer>(), doorLight);

            // =========================================================================
            // 4. LIGHTING SETUP (DAY vs NIGHT + MIXED LIGHTING + SHADOWS)
            // =========================================================================
            // Main Directional Light (Skylight Sun / Moonlight)
            Light mainDirLight = CreateLight(
                lightRoot, isNight ? "MainLight_Moon_Night" : "MainLight_Sun_Day",
                LightType.Directional,
                new Vector3(0f, 8f, 0f),
                isNight ? new Vector3(48f, -145f, 0f) : new Vector3(54f, -32f, 0f),
                isNight ? new Color(0.32f, 0.46f, 0.78f) : new Color(1.0f, 0.96f, 0.89f),
                isNight ? 0.35f : 2.35f,
                0f, 0f,
                LightShadows.Soft,
                LightmapBakeType.Mixed
            );
            mainDirLight.shadowStrength = isNight ? 0.85f : 0.78f;

            // Inspection Spot Light pointing directly at Damaged Helmet Workbench
            Light inspectionSpot = CreateLight(
                lightRoot, "SpotLight_HelmetInspection",
                LightType.Spot,
                new Vector3(2.4f, 4.4f, -1.1f),
                new Vector3(82f, 180f, 0f),
                isNight ? new Color(0.95f, 0.82f, 0.62f) : new Color(1.0f, 0.97f, 0.92f),
                isNight ? 28.0f : 14.0f,
                10.0f,
                52f,
                LightShadows.Soft,
                LightmapBakeType.Realtime
            );
            inspectionSpot.innerSpotAngle = 24f;

            // Overhead Bay Point Lights (Mixed / Toggleable)
            Light bayLightLeft = CreateLight(
                lightRoot, "PointLight_BayWest",
                LightType.Point,
                new Vector3(-3.8f, 4.6f, 0.5f),
                Vector3.zero,
                isNight ? new Color(0.28f, 0.68f, 1.0f) : new Color(0.96f, 0.98f, 1.0f),
                isNight ? 8.5f : 10.5f,
                11.5f, 0f,
                LightShadows.Soft,
                LightmapBakeType.Realtime
            );

            Light bayLightAnnex = CreateLight(
                lightRoot, "PointLight_AnnexRoom",
                LightType.Point,
                new Vector3(0f, 4.5f, 10.2f),
                Vector3.zero,
                isNight ? new Color(1.0f, 0.35f, 0.22f) : new Color(1.0f, 0.95f, 0.88f),
                isNight ? 9.5f : 8.5f,
                9.5f, 0f,
                LightShadows.Soft,
                LightmapBakeType.Mixed
            );

            // Overhead Emissive Light Bars (Visual Fixture)
            CreatePrimitiveChild(envRoot, "CeilingFixture_West", PrimitiveType.Cube,
                new Vector3(-3.8f, 5.20f, 0.5f), new Vector3(0.35f, 0.08f, 3.2f),
                isNight ? mats.emissiveCyanMat : mats.emissiveWarmMat, true);
            CreatePrimitiveChild(envRoot, "CeilingFixture_East", PrimitiveType.Cube,
                new Vector3(2.4f, 5.20f, -1.1f), new Vector3(0.35f, 0.08f, 3.2f),
                mats.emissiveWarmMat, true);

            // Wall Light Switch Console (Interactable #1)
            GameObject switchConsole = new GameObject("LightSwitchConsole_Interactive");
            switchConsole.transform.SetParent(interactRoot, false);
            switchConsole.transform.position = new Vector3(2.2f, 0f, 6.45f);
            CreatePrimitiveChild(switchConsole.transform, "Console_Body", PrimitiveType.Cube,
                new Vector3(0f, 0.65f, 0f), new Vector3(0.55f, 1.3f, 0.42f), mats.darkTrimMat, false);
            GameObject switchButton = CreatePrimitiveChild(switchConsole.transform, "Console_IndicatorButton", PrimitiveType.Cube,
                new Vector3(0f, 1.15f, -0.22f), new Vector3(0.28f, 0.16f, 0.06f), mats.emissiveCyanMat, false);
            var switchScript = switchConsole.AddComponent<InteractableLightSwitch>();
            switchScript.Configure(new[] { inspectionSpot, bayLightLeft }, switchButton.GetComponent<Renderer>(), true);

            // Environment Ambient & Fog
            RenderSettings.ambientMode = AmbientMode.Trilight;
            if (isNight)
            {
                RenderSettings.ambientSkyColor = new Color(0.05f, 0.09f, 0.16f);
                RenderSettings.ambientEquatorColor = new Color(0.04f, 0.06f, 0.10f);
                RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.03f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.03f, 0.05f, 0.09f);
                RenderSettings.fogDensity = 0.022f;
            }
            else
            {
                RenderSettings.ambientSkyColor = new Color(0.45f, 0.54f, 0.66f);
                RenderSettings.ambientEquatorColor = new Color(0.32f, 0.35f, 0.38f);
                RenderSettings.ambientGroundColor = new Color(0.18f, 0.18f, 0.20f);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.55f, 0.62f, 0.72f);
                RenderSettings.fogDensity = 0.008f;
            }

            // =========================================================================
            // 5. GLOBAL VOLUME POST-PROCESSING (ACES + BLOOM + COLOR + DOF)
            // =========================================================================
            VolumeProfile volProfile = CreateVolumeProfile(
                isNight ? $"{SettingsRoot}/VolumeProfile_Night.asset" : $"{SettingsRoot}/VolumeProfile_Day.asset",
                isNight
            );
            GameObject volGo = new GameObject("GlobalVolume_PostProcessing");
            volGo.transform.SetParent(postRoot, false);
            Volume globalVolume = volGo.AddComponent<Volume>();
            globalVolume.isGlobal = true;
            globalVolume.priority = 1;
            globalVolume.sharedProfile = volProfile;

            // =========================================================================
            // 6. RUNTIME HUD, FPS PLAYER & 4 SHOWCASE CAMERAS
            // =========================================================================
            GameObject hudGo = new GameObject("RuntimeHUD_Manager");
            hudGo.transform.SetParent(uiRoot, false);
            RuntimeHUD hud = hudGo.AddComponent<RuntimeHUD>();

            // First-Person Player
            GameObject playerGo = new GameObject("Player_FPS");
            playerGo.transform.SetParent(playerRoot, false);
            playerGo.transform.position = new Vector3(0f, 1.05f, -4.8f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.36f;
            cc.center = new Vector3(0f, 0f, 0f);

            GameObject fpsCamGo = new GameObject("Main Camera");
            fpsCamGo.tag = "MainCamera";
            fpsCamGo.transform.SetParent(playerGo.transform, false);
            fpsCamGo.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            Camera fpsCam = fpsCamGo.AddComponent<Camera>();
            fpsCam.fieldOfView = 62f;
            fpsCam.nearClipPlane = 0.1f;
            fpsCamGo.AddComponent<AudioListener>();
            fpsCam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var fpsController = playerGo.AddComponent<FirstPersonController>();
            playerGo.AddComponent<PlayerInteractor>();

            // 4 Showcase Cameras (Rubric #4: beberapa sudut kamera + ON/OFF comparison)
            Camera[] showcaseCams =
            {
                CreateShowcaseCamera(camRoot, "Cam1_BayOverview", new Vector3(-5.8f, 3.2f, -5.6f), new Vector3(0.5f, 1.0f, 1.2f), 55f),
                CreateShowcaseCamera(camRoot, "Cam2_HeroSciFiCrate", new Vector3(-0.35f, 1.45f, 0.25f), new Vector3(-2.3f, 0.65f, 2.2f), 46f),
                CreateShowcaseCamera(camRoot, "Cam3_DamagedHelmet", new Vector3(0.95f, 1.65f, -0.35f), new Vector3(2.4f, 1.25f, -1.6f), 40f),
                CreateShowcaseCamera(camRoot, "Cam4_DoorAndConsole", new Vector3(-1.4f, 1.85f, 2.2f), new Vector3(0.6f, 1.55f, 7.0f), 52f)
            };

            foreach (var camera in new[] { fpsCam, showcaseCams[0], showcaseCams[1], showcaseCams[2], showcaseCams[3] })
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = isNight ? new Color(0.04f, 0.065f, 0.13f) : new Color(0.58f, 0.73f, 0.9f);
            }

            if (isNight)
            {
                // Lapisan volume close-up hanya dibaca kamera helm.
                const int focusLayer = 8;
                Volume focus = new GameObject("Volume_HelmetCloseUp").AddComponent<Volume>();
                focus.transform.SetParent(postRoot, false);
                focus.gameObject.layer = focusLayer;
                focus.isGlobal = true;
                focus.priority = 2;
                focus.sharedProfile = GetOrCreateProfile($"{SettingsRoot}/VolumeProfile_HelmetCloseUp.asset");
                var dof = GetOrAddOverride<DepthOfField>(focus.sharedProfile);
                dof.mode.Override(DepthOfFieldMode.Bokeh);
                dof.focusDistance.Override(Vector3.Distance(showcaseCams[2].transform.position, new Vector3(2.4f, 1.25f, -1.6f)));
                dof.aperture.Override(2.8f);
                dof.focalLength.Override(75f);
                EditorUtility.SetDirty(focus.sharedProfile);
                showcaseCams[2].GetUniversalAdditionalCameraData().volumeLayerMask |= 1 << focusLayer;
            }

            GameObject switcherGo = new GameObject("CameraAndPostFX_Controller");
            switcherGo.transform.SetParent(camRoot, false);
            var switcher = switcherGo.AddComponent<ShowcaseCameraAndPostFX>();
            switcher.Configure(fpsCam, fpsController, showcaseCams, globalVolume, hud);

            P13FinalScene.Install();
            EditorSceneManager.SaveScene(scene, savePath);
        }

        private static VolumeProfile CreateVolumeProfile(string assetPath, bool isNight)
        {
            VolumeProfile profile = GetOrCreateProfile(assetPath);
            var tone = GetOrAddOverride<Tonemapping>(profile);
            tone.mode.Override(TonemappingMode.ACES);

            var bloom = GetOrAddOverride<Bloom>(profile);
            bloom.threshold.Override(isNight ? 0.85f : 1.05f);
            bloom.intensity.Override(isNight ? 0.72f : 0.42f);
            bloom.scatter.Override(0.66f);

            var colorAdj = GetOrAddOverride<ColorAdjustments>(profile);
            colorAdj.postExposure.Override(isNight ? 0.15f : 0.05f);
            colorAdj.contrast.Override(isNight ? 14f : 8f);
            colorAdj.saturation.Override(isNight ? 10f : 6f);
            colorAdj.colorFilter.Override(isNight ? new Color(0.92f, 0.96f, 1.0f) : Color.white);

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static VolumeProfile GetOrCreateProfile(string assetPath)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(assetPath);
            if (profile != null) return profile;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, assetPath);
            return profile;
        }

        private static T GetOrAddOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var component)) return component;

            component = profile.Add<T>(false);
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static Bounds FitModel(GameObject instance, float longestSide)
        {
            Bounds bounds = CalculateBounds(instance);
            float largest = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            instance.transform.localScale *= longestSide / largest;
            bounds = CalculateBounds(instance);
            instance.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            return CalculateBounds(instance);
        }

        private static GameObject CreatePrimitiveChild(
            Transform parent, string name, PrimitiveType type,
            Vector3 localPos, Vector3 scale, Material mat, bool isStatic)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            if (isStatic)
            {
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI);
            }
            return go;
        }

        private static void CreateWoodPallet(Transform parent, string name, Vector3 pos, Material woodMat)
        {
            Transform pallet = new GameObject(name).transform;
            pallet.SetParent(parent, false);
            pallet.position = pos;

            for (int i = -1; i <= 1; i++)
            {
                CreatePrimitiveChild(pallet, $"Runner_{i + 2}", PrimitiveType.Cube,
                    new Vector3(i * 0.62f, 0.06f, 0f), new Vector3(0.14f, 0.12f, 1.35f), woodMat, true);
            }
            for (int j = -2; j <= 2; j++)
            {
                CreatePrimitiveChild(pallet, $"Plank_{j + 3}", PrimitiveType.Cube,
                    new Vector3(0f, 0.15f, j * 0.28f), new Vector3(1.50f, 0.06f, 0.21f), woodMat, true);
            }
        }

        private static GameObject SpawnCratePrefab(GameObject prefab, Transform parent, string name, Vector3 pos, Quaternion rot, bool isStatic)
        {
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = name;
            go.transform.position = pos;
            go.transform.rotation = rot;
            if (isStatic)
            {
                foreach (var t in go.GetComponentsInChildren<Transform>())
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.ContributeGI);
            }
            return go;
        }

        private static GameObject SpawnHelmetOrFallback(Transform parent, Vector3 pos, Material helmetMat)
        {
            GameObject imported =
                AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelRoot}/DamagedHelmet.fbx") ??
                AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelRoot}/DamagedHelmet.glb");

            GameObject root = new GameObject("DamagedHelmet_Hero");
            root.transform.SetParent(parent, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0f, -145f, 0f);

            if (imported != null)
            {
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(imported);
                Bounds bounds = FitModel(inst, 0.62f);
                inst.transform.SetParent(root.transform, false);
                var hitbox = root.AddComponent<BoxCollider>();
                hitbox.center = bounds.center;
                hitbox.size = bounds.size;
                foreach (var r in inst.GetComponentsInChildren<MeshRenderer>())
                    r.sharedMaterial = helmetMat;
            }
            else
            {
                CreatePrimitiveChild(root.transform, "Helmet_DomeFallback", PrimitiveType.Sphere,
                    new Vector3(0f, 0.28f, 0f), new Vector3(0.52f, 0.56f, 0.58f), helmetMat, false);
            }

            return root;
        }

        private static Light CreateLight(
            Transform parent, string name, LightType type,
            Vector3 pos, Vector3 eulerRot, Color color,
            float intensity, float range, float spotAngle,
            LightShadows shadows, LightmapBakeType bakeType)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = eulerRot;
            Light l = go.AddComponent<Light>();
            l.type = type;
            l.color = color;
            l.intensity = intensity;
            if (type != LightType.Directional) l.range = range;
            if (type == LightType.Spot) l.spotAngle = spotAngle;
            l.shadows = shadows;
            l.lightmapBakeType = bakeType;
            return l;
        }

        private static Camera CreateShowcaseCamera(Transform parent, string name, Vector3 pos, Vector3 lookTarget, float fov)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.LookAt(lookTarget);
            Camera cam = go.AddComponent<Camera>();
            cam.fieldOfView = fov;
            cam.enabled = false;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return cam;
        }

        private static Bounds CalculateBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(Vector3.up * 0.5f, Vector3.one);
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }
    }
}
#endif
