using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace YOLO.Praktikum13.Editor
{
    internal static class P13FinalScene
    {
        [MenuItem("YOLO/P13 - 4. Tambahkan Shader Graph dan VFX")]
        private static void UpgradeSavedScenes()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string original = SceneManager.GetActiveScene().path;
            foreach (string mode in new[] { "Day", "Night" })
            {
                var scene = EditorSceneManager.OpenScene($"Assets/Scenes/P13_SciFiBay_{mode}.unity");
                Install();
                if (!EditorSceneManager.SaveScene(scene))
                    throw new System.InvalidOperationException($"Gagal menyimpan {scene.path}");
            }
            AssetDatabase.SaveAssets();
            if (!string.IsNullOrEmpty(original)) EditorSceneManager.OpenScene(original);
        }

        internal static void Install()
        {
            var door = Object.FindFirstObjectByType<InteractableDoor>();
            if (door == null || door.transform.Find("FinalProject_DoorFX") != null) return;

            var pulse = MakeMaterial("MAT_DoorSignalPulse",
                AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/SG_DoorSignalPulse.shadergraph"));
            var scan = MakeMaterial("MAT_AnnexScanlines",
                AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/SG_AnnexScanlines.shadergraph"));
            var particles = MakeMaterial("MAT_CargoParticles", Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            particles.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/vfx_soft_particle.png"));
            particles.SetFloat("_Surface", 1);
            particles.SetFloat("_ZWrite", 0);
            particles.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            particles.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            particles.SetOverrideTag("RenderType", "Transparent");
            particles.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            particles.SetShaderPassEnabled("DepthOnly", false);
            particles.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(particles);

            Transform doorFx = new GameObject("FinalProject_DoorFX").transform;
            doorFx.SetParent(door.transform, false);
            var signal = Panel(doorFx, "SG_Pulse_StatusBar", new Vector3(0, 3.22f, -.263f),
                new Vector3(.87f, .105f, 1), pulse);
            var burst = MakeParticles(doorFx, "VFX_UnlockSparkBurst", new Vector3(0, 2.95f, -.32f), particles, false);
            door.ConfigureEffects(signal, burst);
            EditorUtility.SetDirty(door);

            Transform effects = new GameObject("--FinalProjectFX--").transform;
            var trim = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MAT_DarkTrim.mat");
            if (trim != null)
            {
                var bezel = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bezel.name = "Annex_ScannerBezel";
                bezel.transform.SetParent(effects, false);
                bezel.transform.localPosition = new Vector3(2.65f, 2.28f, 6.77f);
                bezel.transform.localScale = new Vector3(1.48f, .58f, .12f);
                bezel.GetComponent<Renderer>().sharedMaterial = trim;
                Object.DestroyImmediate(bezel.GetComponent<Collider>());
            }
            Panel(effects, "SG_AnnexScanner", new Vector3(2.65f, 2.28f, 6.704f),
                new Vector3(1.30f, .44f, 1), scan);
            MakeParticles(effects, "VFX_SkylightDust", new Vector3(0, 2.65f, .1f), particles, true);
        }

        private static Material MakeMaterial(string name, Shader shader)
        {
            if (shader == null) throw new System.InvalidOperationException("Shader diperlukan untuk " + name);
            string path = $"Assets/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Renderer Panel(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = name;
            panel.transform.SetParent(parent, false);
            panel.transform.localPosition = position;
            panel.transform.localScale = scale;
            Object.DestroyImmediate(panel.GetComponent<Collider>());
            var renderer = panel.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        private static ParticleSystem MakeParticles(Transform parent, string name, Vector3 position, Material material, bool ambient)
        {
            var gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = position;
            var system = gameObject.AddComponent<ParticleSystem>();
            system.useAutoRandomSeed = false;
            system.randomSeed = ambient ? 13u : 19u;
            var main = system.main;
            main.loop = ambient;
            main.playOnAwake = ambient;
            main.duration = ambient ? 5f : 1.15f;
            main.startLifetime = ambient ? new ParticleSystem.MinMaxCurve(2f, 4f) : new ParticleSystem.MinMaxCurve(.36f, .96f);
            main.startSpeed = ambient ? new ParticleSystem.MinMaxCurve(.04f, .16f) : new ParticleSystem.MinMaxCurve(.9f, 2.6f);
            main.startSize = ambient ? new ParticleSystem.MinMaxCurve(.027f, .065f) : new ParticleSystem.MinMaxCurve(.055f, .13f);
            main.startColor = ambient
                ? new ParticleSystem.MinMaxGradient(new Color(.52f, .73f, .87f, .65f), new Color(.9f, .98f, 1f, .95f))
                : new ParticleSystem.MinMaxGradient(new Color(.11f, .9f, .54f), new Color(.86f, 1f, .72f));
            main.gravityModifier = ambient ? 0f : .36f;
            main.maxParticles = ambient ? 48 : 36;
            var shape = system.shape;
            shape.shapeType = ambient ? ParticleSystemShapeType.Box : ParticleSystemShapeType.Sphere;
            shape.scale = ambient ? new Vector3(3f, 2.6f, 3f) : new Vector3(.26f, .10f, .14f);
            shape.radius = .45f;

            var emission = system.emission;
            emission.rateOverTime = ambient ? 11f : 0f;
            if (!ambient) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var lifetime = new Gradient();
            lifetime.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, ambient ? .24f : .06f), new GradientAlphaKey(0, 1) });
            fade.color = lifetime;

            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }
    }
}
