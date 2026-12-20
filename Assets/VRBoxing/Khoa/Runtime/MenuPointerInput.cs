using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VRBoxing.Khoa
{
    // Fallback menu input: mouse on PC, head gaze + A/X on XR controllers.
    // An existing desktop EventSystem input module keeps ownership of mouse input.
    public sealed class MenuPointerInput : MonoBehaviour
    {
        public UIManager ui;
#if ENABLE_INPUT_SYSTEM
        public InputActionReference xrSelectAction;
#endif
        public bool enableGazeDwell;
        [Range(.8f, 3f)] public float dwellSeconds = 1.5f;
        private Button hovered;
        private float hoverSeconds;
        private bool activatedThisHover, wasPrimary;
        private Text reticle;
        private Camera reticleCamera;
        private Button[] buttons;

        private void Start() { buttons = GetComponentsInChildren<Button>(true); }

        private void Update()
        {
            if (ui == null || ui.Canvas == null) return;
            bool xr = ui.IsWorldSpace && XRSettings.isDeviceActive;
            if (reticle != null) reticle.gameObject.SetActive(xr);
            if (!xr && EventSystem.current != null && EventSystem.current.currentInputModule != null)
            {
                SetHovered(null);
                return;
            }

            Button target = null;
            bool click = false;
            if (xr && ui.viewCamera != null)
            {
                EnsureReticle();
                Ray ray = new Ray(ui.viewCamera.transform.position, ui.viewCamera.transform.forward);
                // Reverse order respects the visual order of overlapping panels.
                for (int i = buttons.Length - 1; i >= 0; i--)
                {
                    Button b = buttons[i];
                    if (!Usable(b)) continue;
                    RectTransform rect = b.GetComponent<RectTransform>();
                    float distance;
                    if (new Plane(rect.forward, rect.position).Raycast(ray, out distance) && distance > 0f)
                    {
                        Vector3 local = rect.InverseTransformPoint(ray.GetPoint(distance));
                        if (rect.rect.Contains(new Vector2(local.x, local.y))) { target = b; break; }
                    }
                }
                bool primary = ReadXRSelect();
                click = primary && !wasPrimary;
                wasPrimary = primary;
            }
            else
            {
                wasPrimary = false;
                Vector2 position;
                ReadMouse(out position, out click);
                for (int i = buttons.Length - 1; i >= 0; i--)
                {
                    Button b = buttons[i];
                    if (!Usable(b)) continue;
                    if (RectTransformUtility.RectangleContainsScreenPoint(b.GetComponent<RectTransform>(),
                        position, ui.IsWorldSpace ? ui.viewCamera : null)) { target = b; break; }
                }
            }

            SetHovered(target);
            if (hovered != null)
            {
                hoverSeconds += Time.unscaledDeltaTime;
                bool dwell = xr && enableGazeDwell && hoverSeconds >= dwellSeconds && !activatedThisHover;
                if (click || dwell)
                {
                    Button activated = hovered;
                    activatedThisHover = true;
                    activated.onClick.Invoke();
                    if (!Usable(activated)) SetHovered(null);
                }
            }
            if (reticle != null)
                reticle.color = hovered != null ? new Color(1f, .55f, .2f) : Color.white;
        }

        private static bool Usable(Button b)
        {
            return b != null && b.gameObject.activeInHierarchy && b.IsInteractable();
        }

        private void SetHovered(Button button)
        {
            if (hovered == button) return;
            PointerEventData data = new PointerEventData(EventSystem.current);
            if (hovered != null) hovered.OnPointerExit(data);
            hovered = button;
            if (hovered != null) hovered.OnPointerEnter(data);
            hoverSeconds = 0f;
            activatedThisHover = false;
        }

        private static bool Primary(XRNode node)
        {
            UnityEngine.XR.InputDevice device = InputDevices.GetDeviceAtXRNode(node);
            bool value;
            return device.isValid && device.TryGetFeatureValue(UnityEngine.XR.CommonUsages.primaryButton, out value) && value;
        }

        private bool ReadXRSelect()
        {
#if ENABLE_INPUT_SYSTEM
            if (xrSelectAction != null && xrSelectAction.action != null) return xrSelectAction.action.IsPressed();
#endif
            return Primary(XRNode.RightHand) || Primary(XRNode.LeftHand);
        }

        private static void ReadMouse(out Vector2 position, out bool click)
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            position = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            click = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
            position = Input.mousePosition;
            click = Input.GetMouseButtonDown(0);
#endif
        }

        private void EnsureReticle()
        {
            if (reticle != null && reticleCamera == ui.viewCamera) return;
            if (reticle != null) Destroy(reticle.transform.parent.gameObject);
            reticleCamera = ui.viewCamera;
            GameObject root = new GameObject("Gaze pointer", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(reticleCamera.transform, false);
            root.transform.localPosition = new Vector3(0f, 0f, .9f);
            root.transform.localScale = Vector3.one * .0005f;
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 100;
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(60, 60);
            GameObject textObject = new GameObject("Reticle", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(root.transform, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(60, 60);
            reticle = textObject.GetComponent<Text>();
            reticle.font = ui.font;
            reticle.text = "+";
            reticle.fontSize = 38;
            reticle.alignment = TextAnchor.MiddleCenter;
            reticle.raycastTarget = false;
        }

        private void OnDisable() { SetHovered(null); }
        private void OnDestroy()
        {
            if (reticle != null) Destroy(reticle.transform.parent.gameObject);
        }
    }
}
