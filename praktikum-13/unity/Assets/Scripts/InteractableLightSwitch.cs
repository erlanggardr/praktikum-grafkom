using UnityEngine;

namespace YOLO.Praktikum13
{
    /// <summary>
    /// Interaksi 1: Menyalakan / mematikan lampu inspeksi & lampu overhead,
    /// sekaligus mengubah warna emisi indikator sakelar sebagai feedback visual.
    /// </summary>
    public class InteractableLightSwitch : MonoBehaviour, IInteractable
    {
        [Header("Pengaturan Lampu Target")]
        [SerializeField] private string switchLabel = "Lampu Inspeksi Hangar";
        [SerializeField] private Light[] targetLights;
        [SerializeField] private bool isOn = true;

        [Header("Feedback Visual Indikator")]
        [SerializeField] private Renderer indicatorRenderer;
        [SerializeField, ColorUsage(true, true)] private Color onEmissionColor = new Color(0.15f, 1.8f, 0.55f);
        [SerializeField, ColorUsage(true, true)] private Color offEmissionColor = new Color(1.8f, 0.2f, 0.15f);

        private Material indicatorMat;
        public bool IsOn => isOn;

        private void Start()
        {
            if (indicatorRenderer != null)
            {
                indicatorMat = indicatorRenderer.material;
            }
            ApplyState();
        }

        public string GetPromptText()
        {
            return isOn ? $"Matikan {switchLabel}" : $"Nyalakan {switchLabel}";
        }

        public void Interact(RuntimeHUD hud)
        {
            isOn = !isOn;
            ApplyState();
            if (hud != null)
            {
                hud.ShowToast(isOn ? $"{switchLabel}: AKTIF" : $"{switchLabel}: NONAKTIF");
            }
        }

        public void Configure(Light[] lights, Renderer indicator, bool initialState)
        {
            targetLights = lights;
            indicatorRenderer = indicator;
            isOn = initialState;
        }

        public void RestoreState(bool on)
        {
            isOn = on;
            ApplyState();
        }

        private void ApplyState()
        {
            if (targetLights != null)
            {
                foreach (var l in targetLights)
                {
                    if (l != null) l.enabled = isOn;
                }
            }

            if (indicatorMat != null)
            {
                indicatorMat.EnableKeyword("_EMISSION");
                indicatorMat.SetColor("_EmissionColor", isOn ? onEmissionColor : offEmissionColor);
                indicatorMat.SetColor("_BaseColor", isOn ? new Color(0.1f, 0.85f, 0.35f) : new Color(0.85f, 0.15f, 0.12f));
            }
        }
    }
}
