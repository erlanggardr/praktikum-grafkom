using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace YOLO.Praktikum13
{
    /// <summary>
    /// Mengelola perpindahan sudut kamera showcase (tombol 1-4, tombol 0 kembali ke FPS),
    /// toggle Post-Processing ON/OFF (tombol P) dari sudut kamera yang persis sama,
    /// serta tangkapan layar PNG (tombol F12) untuk dokumentasi Pekan 13.
    /// </summary>
    public class ShowcaseCameraAndPostFX : MonoBehaviour
    {
        [Header("Referensi Kamera & Post-Processing")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private Camera[] showcaseCameras;
        [SerializeField] private Volume globalVolume;
        [SerializeField] private RuntimeHUD hud;

        [Header("Status Awal")]
        [SerializeField] private bool postProcessingEnabled = true;

        private int activeCamIndex = 0; // 0 = FPS Player, 1..N = Showcase Cameras

        private const string DayScene = "P13_SciFiBay_Day";
        private const string NightScene = "P13_SciFiBay_Night";

        private struct SceneTransfer
        {
            public string Target;
            public Vector3 Position;
            public Quaternion Rotation;
            public float Pitch;
            public int CameraIndex;
            public bool PostFx, DoorOpen, LightOn;
        }

        private static SceneTransfer? pendingTransfer;
        private AsyncOperation lightingLoad;
        private string LightingMode => SceneManager.GetActiveScene().name == NightScene ? "NIGHT" : "DAY";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTransfer() => pendingTransfer = null;

        private void Start()
        {
            if (hud == null) hud = FindFirstObjectByType<RuntimeHUD>();
            SceneTransfer? transfer = pendingTransfer;
            pendingTransfer = null;
            if (transfer is SceneTransfer state && state.Target == SceneManager.GetActiveScene().name)
            {
                playerController.RestorePose(state.Position, state.Rotation, state.Pitch);
                FindFirstObjectByType<InteractableDoor>()?.RestoreState(state.DoorOpen);
                FindFirstObjectByType<InteractableLightSwitch>()?.RestoreState(state.LightOn);
                postProcessingEnabled = state.PostFx;
                SwitchToCamera(state.CameraIndex);
                hud?.ShowToast($"Suasana {LightingMode} aktif");
            }
            else
            {
                SwitchToCamera(0);
            }
            ApplyPostProcessingState();
        }

        private void Update()
        {
            if (lightingLoad != null) return;
            if (InputHelper.GetKeyDown(KeyCode.L))
            {
                SwitchLighting();
                return;
            }

            if (InputHelper.GetKeyDown(KeyCode.Alpha0)) SwitchToCamera(0);
            if (InputHelper.GetKeyDown(KeyCode.Alpha1)) SwitchToCamera(1);
            if (InputHelper.GetKeyDown(KeyCode.Alpha2)) SwitchToCamera(2);
            if (InputHelper.GetKeyDown(KeyCode.Alpha3)) SwitchToCamera(3);
            if (InputHelper.GetKeyDown(KeyCode.Alpha4)) SwitchToCamera(4);

            if (InputHelper.GetKeyDown(KeyCode.P))
            {
                postProcessingEnabled = !postProcessingEnabled;
                ApplyPostProcessingState();
                if (hud != null)
                {
                    hud.ShowToast(postProcessingEnabled
                        ? "Post-Processing: ON (ACES + Bloom + Color Grading)"
                        : "Post-Processing: OFF (Raw URP Render)");
                }
            }

            if (InputHelper.GetKeyDown(KeyCode.F12))
            {
                CaptureScreenshot();
            }
        }

        private void SwitchLighting()
        {
            string target = SceneManager.GetActiveScene().name == NightScene ? DayScene : NightScene;
            if (!Application.CanStreamedLevelBeLoaded(target))
            {
                hud?.ShowToast("Scene Day/Night perlu terdaftar di Build Settings.");
                return;
            }

            Transform player = playerController.transform;
            pendingTransfer = new SceneTransfer
            {
                Target = target,
                Position = player.position,
                Rotation = player.rotation,
                Pitch = playerController.LookPitch,
                CameraIndex = activeCamIndex,
                PostFx = postProcessingEnabled,
                DoorOpen = FindFirstObjectByType<InteractableDoor>()?.IsOpen ?? false,
                LightOn = FindFirstObjectByType<InteractableLightSwitch>()?.IsOn ?? true
            };
            lightingLoad = SceneManager.LoadSceneAsync(target, LoadSceneMode.Single);
            hud?.ShowToast("Memuat lighting dan lightmap...");
        }

        public void Configure(Camera fpsCam, FirstPersonController fpsCtrl, Camera[] cams, Volume vol, RuntimeHUD runtimeHud)
        {
            playerCamera = fpsCam;
            playerController = fpsCtrl;
            showcaseCameras = cams;
            globalVolume = vol;
            hud = runtimeHud;
        }

        public void SwitchToCamera(int index)
        {
            if (index > 0 && (showcaseCameras == null || index > showcaseCameras.Length))
                return;

            activeCamIndex = index;
            bool isFps = (index == 0);

            if (playerCamera != null) playerCamera.enabled = isFps;
            if (playerController != null) playerController.ControlsEnabled = isFps;

            if (showcaseCameras != null)
            {
                for (int i = 0; i < showcaseCameras.Length; i++)
                {
                    if (showcaseCameras[i] != null)
                        showcaseCameras[i].enabled = (!isFps && i == index - 1);
                }
            }

            if (hud != null)
            {
                string camName = isFps ? "FPS Player" : showcaseCameras[index - 1].name;
                hud.SetCameraBadge(camName, postProcessingEnabled, LightingMode);
            }
        }

        private void ApplyPostProcessingState()
        {
            if (globalVolume != null)
            {
                globalVolume.enabled = postProcessingEnabled;
            }

            SetCameraPostFX(playerCamera, postProcessingEnabled);
            if (showcaseCameras != null)
            {
                foreach (var c in showcaseCameras)
                {
                    SetCameraPostFX(c, postProcessingEnabled);
                }
            }

            if (hud != null)
            {
                string camName = activeCamIndex == 0 ? "FPS Player" :
                    (showcaseCameras != null && activeCamIndex - 1 < showcaseCameras.Length ? showcaseCameras[activeCamIndex - 1].name : "Camera");
                hud.SetCameraBadge(camName, postProcessingEnabled, LightingMode);
            }
        }

        private static void SetCameraPostFX(Camera cam, bool enabled)
        {
            if (cam == null) return;
            var urpData = cam.GetUniversalAdditionalCameraData();
            if (urpData != null) urpData.renderPostProcessing = enabled;
        }

        private void CaptureScreenshot()
        {
            string dir = Application.isEditor
                ? Path.Combine(Application.dataPath, "..", "..", "screenshots")
                : Path.Combine(Application.persistentDataPath, "screenshots");
            Directory.CreateDirectory(dir);
            string tag = postProcessingEnabled ? "PostFX_ON" : "PostFX_OFF";
            string camTag = activeCamIndex == 0 ? "FPS" : $"Cam{activeCamIndex}";
            string file = Path.Combine(dir, $"P13_{camTag}_{tag}_{DateTime.Now:HHmmss}.png");
            ScreenCapture.CaptureScreenshot(file, 1);
            if (hud != null) hud.ShowToast($"Screenshot disimpan: {Path.GetFileName(file)}");
            Debug.Log($"[YOLO P13] Screenshot saved to: {file}");
        }
    }
}
