using UnityEngine;

namespace YOLO.Praktikum13
{
    /// <summary>
    /// Interaksi 3: Menampilkan informasi artefak pada HUD sekaligus mengganti
    /// warna Emission & Point Light pendamping pada SciFi Crate / Damaged Helmet.
    /// </summary>
    public class InteractableInspectable : MonoBehaviour, IInteractable
    {
        [Header("Informasi Objek")]
        [SerializeField] private string objectTitle = "SciFi Cargo Crate — Unit YOLO-01";
        [SerializeField, TextArea(3, 6)]
        private string objectDescription =
            "Model hard-surface buatan Kelompok YOLO (Blender -> Unity URP).\n" +
            "PBR Maps: BaseColor, MetallicSmoothness (packed R+A), Normal Map, dan HDR Emission.\n" +
            "Tekan [E] lagi untuk mengganti mode warna indikator Emission.";

        [Header("Feedback Perubahan Warna Emisi")]
        [SerializeField] private bool cycleEmissionColor = true;
        [SerializeField] private Renderer[] emissiveRenderers;
        [SerializeField] private Light accentLight;
        [SerializeField, ColorUsage(true, true)]
        private Color[] emissionPresets = new Color[]
        {
            new Color(0.1f, 1.6f, 2.2f),  // Cyan (Standby)
            new Color(2.2f, 1.3f, 0.1f),  // Amber (Caution)
            new Color(2.4f, 0.2f, 0.2f),  // Red (Alert)
            new Color(0.2f, 2.0f, 0.6f)   // Green (Cleared)
        };

        private int colorIndex = 0;

        public string GetPromptText()
        {
            return cycleEmissionColor
                ? $"Inspeksi {objectTitle} & Ganti Warna Emisi"
                : $"Inspeksi {objectTitle}";
        }

        public void Interact(RuntimeHUD hud)
        {
            string modeLabel = "";
            if (cycleEmissionColor && emissionPresets != null && emissionPresets.Length > 0)
            {
                colorIndex = (colorIndex + 1) % emissionPresets.Length;
                Color chosen = emissionPresets[colorIndex];
                if (emissiveRenderers != null)
                {
                    foreach (var r in emissiveRenderers)
                    {
                        if (r == null) continue;
                        foreach (var m in r.materials)
                        {
                            m.EnableKeyword("_EMISSION");
                            m.SetColor("_EmissionColor", chosen);
                        }
                    }
                }
                if (accentLight != null)
                {
                    accentLight.color = new Color(
                        Mathf.Clamp01(chosen.r * 0.5f),
                        Mathf.Clamp01(chosen.g * 0.5f),
                        Mathf.Clamp01(chosen.b * 0.5f)
                    );
                }
                string[] names = { "CYAN (Standby)", "AMBER (Caution)", "RED (Alert)", "GREEN (Cleared)" };
                modeLabel = $"\nStatus Emisi: {names[colorIndex % names.Length]}";
            }

            if (hud != null)
            {
                hud.ShowInfoPanel(objectTitle, objectDescription + modeLabel);
            }
        }

        public void Configure(string title, string desc, Renderer[] renderers, Light lightRef, bool cycleColor)
        {
            objectTitle = title;
            objectDescription = desc;
            emissiveRenderers = renderers;
            accentLight = lightRef;
            cycleEmissionColor = cycleColor;
        }
    }
}
