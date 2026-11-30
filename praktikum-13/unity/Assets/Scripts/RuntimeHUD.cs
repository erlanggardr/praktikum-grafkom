using UnityEngine;
using UnityEngine.UI;

namespace YOLO.Praktikum13
{
    /// <summary>
    /// Membangun HUD petunjuk kontrol, crosshair, prompt interaksi [E],
    /// badge kamera / Post-FX, dan panel informasi inspeksi secara otomatis.
    /// </summary>
    public class RuntimeHUD : MonoBehaviour
    {
        [SerializeField] private bool showHUD = true;

        private Canvas canvas;
        private GameObject hudRoot;
        private Text promptText;
        private GameObject promptBg;
        private Text toastText;
        private GameObject toastBg;
        private Text badgeText;
        private GameObject infoPanel;
        private Text infoTitleText;
        private Text infoBodyText;

        private float toastTimer;
        private float infoTimer;

        private void Awake()
        {
            BuildUI();
        }

        private void Update()
        {
            if (InputHelper.GetKeyDown(KeyCode.H))
            {
                showHUD = !showHUD;
                if (hudRoot != null) hudRoot.SetActive(showHUD);
            }

            if (toastTimer > 0f)
            {
                toastTimer -= Time.deltaTime;
                if (toastTimer <= 0f && toastBg != null) toastBg.SetActive(false);
            }

            if (infoTimer > 0f)
            {
                infoTimer -= Time.deltaTime;
                if (infoTimer <= 0f && infoPanel != null) infoPanel.SetActive(false);
            }
        }

        public void SetPrompt(string text)
        {
            if (promptBg == null || promptText == null) return;
            bool visible = !string.IsNullOrEmpty(text);
            promptBg.SetActive(visible);
            if (visible) promptText.text = text;
        }

        public void ShowToast(string message, float duration = 2.6f)
        {
            if (toastBg == null || toastText == null) return;
            toastText.text = message;
            toastBg.SetActive(true);
            toastTimer = duration;
        }

        public void SetCameraBadge(string camName, bool postFxOn, string lightingMode)
        {
            if (badgeText == null) return;
            badgeText.text = $"{lightingMode}  |  {camName}  |  POST-FX: {(postFxOn ? "ON" : "OFF")}";
        }

        public void ShowInfoPanel(string title, string body, float duration = 6.0f)
        {
            if (infoPanel == null) return;
            infoTitleText.text = title;
            infoBodyText.text = body;
            infoPanel.SetActive(true);
            infoTimer = duration;
        }

        private void BuildUI()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject canvasGo = new GameObject("YOLO_RuntimeHUD_Canvas");
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            hudRoot = new GameObject("HUD_Root");
            hudRoot.transform.SetParent(canvasGo.transform, false);
            var rootRt = hudRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // 1. Crosshair (Center)
            var cross = CreatePanel(hudRoot.transform, "Crosshair", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(8, 8), new Color(1f, 1f, 1f, 0.85f));
            cross.raycastTarget = false;

            // 2. Top-Left Controls Hint
            var controlsPanel = CreatePanel(hudRoot.transform, "ControlsHint", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24, -24), new Vector2(560, 118), new Color(0.05f, 0.07f, 0.11f, 0.78f));
            controlsPanel.rectTransform.pivot = new Vector2(0f, 1f);
            CreateText(controlsPanel.transform, font,
                "KELOMPOK YOLO — SCI-FI CARGO BAY (URP)\n" +
                "[WASD] Gerak   [Shift] Sprint   [Space] Lompat   [Mouse] Lihat\n" +
                "[E] Interaksi   [L] Day/Night   [P] Post-FX   [0–4] Kamera\n" +
                "[F12] Screenshot   [H] Sembunyikan HUD   [Esc] Kunci/Buka Kursor",
                16, TextAnchor.UpperLeft, new Color(0.92f, 0.95f, 1f), new Vector2(14, -12), new Vector2(-14, 12));

            // 3. Top-Right Status Badge
            var badgePanel = CreatePanel(hudRoot.transform, "StatusBadge", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-24, -24), new Vector2(440, 44), new Color(0.05f, 0.07f, 0.11f, 0.78f));
            badgePanel.rectTransform.pivot = new Vector2(1f, 1f);
            badgeText = CreateText(badgePanel.transform, font, "KAMERA: FPS Player  |  POST-FX: ON",
                16, TextAnchor.MiddleCenter, new Color(0.35f, 0.88f, 1f), Vector2.zero, Vector2.zero);

            // 4. Bottom-Center Interaction Prompt
            var promptImg = CreatePanel(hudRoot.transform, "InteractPrompt", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 88), new Vector2(520, 48), new Color(0.06f, 0.12f, 0.22f, 0.88f));
            promptBg = promptImg.gameObject;
            promptText = CreateText(promptImg.transform, font, "[E] Interaksi",
                19, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.45f), Vector2.zero, Vector2.zero);
            promptBg.SetActive(false);

            // 5. Toast Feedback
            var toastImg = CreatePanel(hudRoot.transform, "ToastFeedback", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0, 32), new Vector2(560, 40), new Color(0.08f, 0.35f, 0.22f, 0.88f));
            toastBg = toastImg.gameObject;
            toastText = CreateText(toastImg.transform, font, "",
                16, TextAnchor.MiddleCenter, Color.white, Vector2.zero, Vector2.zero);
            toastBg.SetActive(false);

            // 6. Right-Side Inspection Info Modal
            var infoImg = CreatePanel(hudRoot.transform, "InfoPanel", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-24, 0), new Vector2(430, 210), new Color(0.04f, 0.06f, 0.10f, 0.88f));
            infoImg.rectTransform.pivot = new Vector2(1f, 0.5f);
            infoPanel = infoImg.gameObject;
            infoTitleText = CreateText(infoImg.transform, font, "Info Objek",
                19, TextAnchor.UpperLeft, new Color(0.35f, 0.88f, 1f), new Vector2(16, -16), new Vector2(-16, -150));
            infoBodyText = CreateText(infoImg.transform, font, "",
                15, TextAnchor.UpperLeft, new Color(0.92f, 0.94f, 0.98f), new Vector2(16, -54), new Vector2(-16, 16));
            infoPanel.SetActive(false);
        }

        private static Image CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 sizeDelta, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            var rt = img.rectTransform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return img;
        }

        private static Text CreateText(Transform parent, Font font, string content, int fontSize,
            TextAnchor align, Color color, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = txt.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(offsetMin.x, offsetMax.y);
            rt.offsetMax = new Vector2(offsetMax.x, offsetMin.y);
            return txt;
        }
    }
}
