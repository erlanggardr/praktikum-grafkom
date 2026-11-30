using UnityEngine;

namespace YOLO.Praktikum13
{
    /// <summary>
    /// Interaksi 2: Membuka dan menutup pintu keamanan Cargo Bay secara halus
    /// (lengkap dengan collider yang ikut bergeser + lampu status pintu).
    /// </summary>
    public class InteractableDoor : MonoBehaviour, IInteractable
    {
        [Header("Parameter Gerak Pintu (Eksperimen Inspector)")]
        [SerializeField] private Transform doorPanel;
        [SerializeField] private Vector3 openLocalOffset = new Vector3(2.35f, 0f, 0f);
        [SerializeField, Range(0.5f, 10f)] private float slideSpeed = 3.2f;
        [SerializeField] private bool isOpen = false;

        [Header("Feedback Visual Indikator Pintu")]
        [SerializeField] private Renderer statusBeaconRenderer;
        [SerializeField] private Light statusPointLight;

        [SerializeField] private Renderer pulseRenderer;
        [SerializeField] private ParticleSystem unlockBurst;

        private static readonly int SignalColor = Shader.PropertyToID("_SignalColor");
        private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        private Vector3 closedLocalPos;
        private MaterialPropertyBlock beaconProperties;
        public bool IsOpen => isOpen;

        private void Start() => EnsureInitialized();

        private void EnsureInitialized()
        {
            if (beaconProperties != null) return;
            if (doorPanel == null) doorPanel = transform;
            closedLocalPos = doorPanel.localPosition;
            beaconProperties = new MaterialPropertyBlock();
            UpdateBeacon();
        }

        private void Update()
        {
            Vector3 target = isOpen ? closedLocalPos + openLocalOffset : closedLocalPos;
            doorPanel.localPosition = Vector3.MoveTowards(doorPanel.localPosition, target, slideSpeed * Time.deltaTime);
        }

        public string GetPromptText()
        {
            return isOpen ? "Tutup Pintu Cargo Bay" : "Buka Pintu Cargo Bay";
        }

        public void Interact(RuntimeHUD hud)
        {
            EnsureInitialized();
            isOpen = !isOpen;
            UpdateBeacon();
            if (isOpen && unlockBurst != null) unlockBurst.Play();
            if (hud != null)
            {
                hud.ShowToast(isOpen ? "Pintu Cargo Bay: TERBUKA" : "Pintu Cargo Bay: TERTUTUP");
            }
        }

        public void Configure(Transform panel, Renderer beacon, Light lightRef)
        {
            doorPanel = panel;
            statusBeaconRenderer = beacon;
            statusPointLight = lightRef;
        }

        public void ConfigureEffects(Renderer pulse, ParticleSystem burst)
        {
            pulseRenderer = pulse;
            unlockBurst = burst;
        }

        public void RestoreState(bool open)
        {
            EnsureInitialized();
            isOpen = open;
            doorPanel.localPosition = closedLocalPos + (isOpen ? openLocalOffset : Vector3.zero);
            UpdateBeacon();
        }

        private void UpdateBeacon()
        {
            Color c = isOpen ? new Color(0.15f, 1.0f, 0.55f) : new Color(1.0f, 0.45f, 0.1f);
            if (statusBeaconRenderer != null)
            {
                statusBeaconRenderer.GetPropertyBlock(beaconProperties);
                beaconProperties.SetColor(EmissionColor, c * 2.2f);
                statusBeaconRenderer.SetPropertyBlock(beaconProperties);
            }
            if (pulseRenderer != null)
            {
                pulseRenderer.GetPropertyBlock(beaconProperties);
                beaconProperties.SetColor(SignalColor, c);
                pulseRenderer.SetPropertyBlock(beaconProperties);
            }
            if (statusPointLight != null)
            {
                statusPointLight.color = c;
            }
        }
    }
}
