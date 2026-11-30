using UnityEngine;

namespace YOLO.Praktikum13
{
    /// <summary>
    /// Kontrol pergerakan First-Person (WASD + Mouse Look + Sprint + Jump)
    /// dengan parameter [SerializeField] untuk eksperimen langsung di Inspector.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Parameter Pergerakan (Eksperimen Inspector)")]
        [Tooltip("Kecepatan berjalan player (m/s). Coba bandingkan 3.0 vs 6.0 di Inspector.")]
        [SerializeField, Range(1f, 12f)] private float moveSpeed = 4.2f;

        [Tooltip("Pengali kecepatan saat menahan Left Shift.")]
        [SerializeField, Range(1f, 2.5f)] private float sprintMultiplier = 1.6f;

        [Tooltip("Tinggi lompatan player dalam meter.")]
        [SerializeField, Range(0.2f, 3.0f)] private float jumpHeight = 1.15f;

        [Tooltip("Percepatan gravitasi.")]
        [SerializeField] private float gravity = -18.0f;

        [Header("Parameter Kamera Mouse (Eksperimen Inspector)")]
        [Tooltip("Sensitivitas rotasi kamera mouse. Coba bandingkan 1.0 vs 3.5.")]
        [SerializeField, Range(0.2f, 6.0f)] private float mouseSensitivity = 2.0f;

        [SerializeField] private float maxPitchAngle = 82f;
        [SerializeField] private Transform cameraPivot;

        private CharacterController controller;
        private float verticalVelocity;
        private float pitch;
        private bool cursorLocked = true;

        public bool ControlsEnabled { get; set; } = true;
        public float MoveSpeed => moveSpeed;
        public float MouseSensitivity => mouseSensitivity;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (cameraPivot == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraPivot = cam.transform;
            }
        }

        private void Start()
        {
            SetCursorLock(true);
        }

        private void Update()
        {
            if (InputHelper.GetKeyDown(KeyCode.Escape))
            {
                SetCursorLock(!cursorLocked);
            }
            else if (!cursorLocked && ControlsEnabled && InputHelper.GetLeftClickDown())
            {
                SetCursorLock(true);
            }

            if (!ControlsEnabled) return;

            HandleMouseLook();
            HandleMovement();
        }

        private void HandleMouseLook()
        {
            if (!cursorLocked || cameraPivot == null) return;

            Vector2 delta = InputHelper.GetMouseDelta() * mouseSensitivity;
            transform.Rotate(Vector3.up * delta.x);

            pitch = Mathf.Clamp(pitch - delta.y, -maxPitchAngle, maxPitchAngle);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            bool isGrounded = controller.isGrounded;
            if (isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }

            Vector2 input = InputHelper.GetMoveAxis();
            Vector3 moveDir = (transform.right * input.x + transform.forward * input.y);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();

            float currentSpeed = InputHelper.IsSprintHeld() ? moveSpeed * sprintMultiplier : moveSpeed;
            controller.Move(moveDir * (currentSpeed * Time.deltaTime));

            if (isGrounded && InputHelper.GetJumpDown())
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }

            verticalVelocity += gravity * Time.deltaTime;
            controller.Move(Vector3.up * (verticalVelocity * Time.deltaTime));
        }

        public void RestorePose(Vector3 position, Quaternion rotation, float lookPitch)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            pitch = lookPitch;
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        public float LookPitch => pitch;

        public void SetCursorLock(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
