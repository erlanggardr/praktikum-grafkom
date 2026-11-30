using UnityEngine;

namespace YOLO.Praktikum13
{
    /// <summary>
    /// Mendeteksi objek IInteractable di depan kamera menggunakan Raycast
    /// dan mengeksekusi interaksi saat pemain menekan tombol interaksi (default: E).
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [Header("Parameter Interaksi (Eksperimen Inspector)")]
        [Tooltip("Jarak maksimum raycast interaksi dalam meter. Coba bandingkan 1.5 vs 4.5.")]
        [SerializeField, Range(0.5f, 10f)] private float interactDistance = 3.5f;

        [Tooltip("Tombol keyboard untuk memicu interaksi.")]
        [SerializeField] private KeyCode interactKey = KeyCode.E;

        [SerializeField] private Camera playerCamera;
        [SerializeField] private RuntimeHUD hud;

        private IInteractable currentTarget;

        private void Awake()
        {
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            if (hud == null) hud = FindFirstObjectByType<RuntimeHUD>();
        }

        private void Update()
        {
            if (playerCamera == null || !playerCamera.enabled)
            {
                if (hud != null) hud.SetPrompt(null);
                return;
            }

            Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
            currentTarget = null;

            if (Physics.Raycast(ray, out RaycastHit hit, interactDistance))
            {
                currentTarget = hit.collider.GetComponentInParent<IInteractable>();
            }

            if (hud != null)
            {
                hud.SetPrompt(currentTarget != null ? $"[{interactKey}] {currentTarget.GetPromptText()}" : null);
            }

            if (currentTarget != null && InputHelper.GetKeyDown(interactKey))
            {
                currentTarget.Interact(hud);
            }
        }
    }
}
