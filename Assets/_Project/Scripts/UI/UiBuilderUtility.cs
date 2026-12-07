using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if FAKEWORLD_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace FakeWorld.UI
{
    /// <summary>
    /// On-screen virtual thumbstick supporting Android touch controls and mouse testing.
    /// </summary>
    public sealed class VirtualJoystickWidget : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public event Action<Vector2> OnValueChanged;

        private RectTransform _bgRect;
        private RectTransform _handleRect;
        private float _radius = 68f;

        public void Initialize(RectTransform bgRect, RectTransform handleRect, float radius)
        {
            _bgRect = bgRect;
            _handleRect = handleRect;
            _radius = Mathf.Max(24f, radius);
        }

        public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

        public void OnDrag(PointerEventData eventData)
        {
            if (_bgRect == null || _handleRect == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_bgRect, eventData.position, eventData.pressEventCamera, out Vector2 localPt))
            {
                Vector2 clamped = Vector2.ClampMagnitude(localPt, _radius);
                _handleRect.anchoredPosition = clamped;
                OnValueChanged?.Invoke(clamped / _radius);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (_handleRect != null)
            {
                _handleRect.anchoredPosition = Vector2.zero;
            }

            OnValueChanged?.Invoke(Vector2.zero);
        }
    }

    /// <summary>
    /// Transparent right-half touch surface for smooth camera orbiting on Android devices.
    /// </summary>
    public sealed class TouchLookPadWidget : MonoBehaviour, IDragHandler
    {
        public event Action<Vector2> OnLookDelta;

        public void OnDrag(PointerEventData eventData)
        {
            OnLookDelta?.Invoke(eventData.delta * 0.22f);
        }
    }

    /// <summary>
    /// Clean responsive uGUI factory using Unity 6's LegacyRuntime.ttf and CanvasScaler
    /// so UI renders crisply across Windows PC and Android screens with zero manual TMP setup.
    /// </summary>
    public static class UiBuilderUtility
    {
        private static Font _cachedFont;

        public static Font DefaultFont
        {
            get
            {
                if (_cachedFont == null)
                {
                    _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }

                return _cachedFont;
            }
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
#if FAKEWORLD_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }

        public static Canvas CreateResponsiveCanvas(string name, int sortOrder = 0)
        {
            EnsureEventSystem();

            GameObject canvasGo = new GameObject(name);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static RectTransform CreatePanel(
            Transform parent,
            string name,
            Color backgroundColor,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Image img = go.AddComponent<Image>();
            img.color = backgroundColor;
            return rt;
        }

        public static RectTransform CreateStretchedPanel(Transform parent, string name, Color backgroundColor, float padding = 0f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);

            Image img = go.AddComponent<Image>();
            img.color = backgroundColor;
            return rt;
        }

        public static Text CreateText(
            Transform parent,
            string name,
            string content,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleLeft,
            FontStyle style = FontStyle.Normal)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Text text = go.AddComponent<Text>();
            text.font = DefaultFont;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.fontStyle = style;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color bgColor,
            Color textColor,
            int fontSize,
            Action onClick,
            float preferredHeight = 52f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(220f, preferredHeight);

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = preferredHeight;
            le.preferredHeight = preferredHeight;

            Image img = go.AddComponent<Image>();
            img.color = bgColor;

            Button btn = go.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.7f);
            btn.colors = cb;
            btn.targetGraphic = img;

            if (onClick != null)
            {
                btn.onClick.AddListener(() => onClick());
            }

            Text txt = CreateText(go.transform, "Label", label, fontSize, textColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            txt.rectTransform.offsetMin = new Vector2(14f, 4f);
            txt.rectTransform.offsetMax = new Vector2(-14f, -4f);

            return btn;
        }

        public static InputField CreateInputField(
            Transform parent,
            string name,
            string placeholderText,
            string initialValue,
            int fontSize = 22,
            float height = 48f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(280f, height);

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.14f, 0.22f, 0.96f);

            InputField field = go.AddComponent<InputField>();

            Text placeholder = CreateText(go.transform, "Placeholder", placeholderText, fontSize, new Color(0.60f, 0.66f, 0.78f, 0.75f), TextAnchor.MiddleLeft, FontStyle.Italic);
            placeholder.rectTransform.offsetMin = new Vector2(14f, 4f);
            placeholder.rectTransform.offsetMax = new Vector2(-14f, -4f);

            Text textComp = CreateText(go.transform, "Text", initialValue ?? string.Empty, fontSize, Color.white, TextAnchor.MiddleLeft);
            textComp.supportRichText = false;
            textComp.rectTransform.offsetMin = new Vector2(14f, 4f);
            textComp.rectTransform.offsetMax = new Vector2(-14f, -4f);

            field.textComponent = textComp;
            field.placeholder = placeholder;
            field.text = initialValue ?? string.Empty;
            return field;
        }

        public static Slider CreateSlider(
            Transform parent,
            string name,
            float minValue,
            float maxValue,
            float initialValue,
            Action<float> onValueChanged,
            float height = 34f)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(260f, height);

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            Slider slider = go.AddComponent<Slider>();
            slider.minValue = minValue;
            slider.maxValue = maxValue;
            slider.value = initialValue;

            // Background bar
            RectTransform bg = CreatePanel(go.transform, "Background", new Color(0.16f, 0.20f, 0.30f, 1f),
                new Vector2(0f, 0.32f), new Vector2(1f, 0.68f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            // Fill Area
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            RectTransform fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0f, 0.32f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.68f);
            fillAreaRt.offsetMin = new Vector2(6f, 0f);
            fillAreaRt.offsetMax = new Vector2(-6f, 0f);

            RectTransform fill = CreateStretchedPanel(fillArea.transform, "Fill", new Color(0.24f, 0.72f, 0.98f, 1f));
            slider.fillRect = fill;

            // Handle Area
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(go.transform, false);
            RectTransform handleAreaRt = handleArea.AddComponent<RectTransform>();
            handleAreaRt.anchorMin = Vector2.zero;
            handleAreaRt.anchorMax = Vector2.one;
            handleAreaRt.offsetMin = new Vector2(12f, 0f);
            handleAreaRt.offsetMax = new Vector2(-12f, 0f);

            RectTransform handle = CreatePanel(handleArea.transform, "Handle", new Color(1f, 0.85f, 0.32f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 28f));
            slider.handleRect = handle;
            slider.targetGraphic = handle.GetComponent<Image>();

            if (onValueChanged != null)
            {
                slider.onValueChanged.AddListener(v => onValueChanged(v));
            }

            return slider;
        }

        public static VerticalLayoutGroup AddVerticalLayout(GameObject target, float spacing = 10f, int pad = 16)
        {
            VerticalLayoutGroup vlg = target.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(pad, pad, pad, pad);
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return vlg;
        }

        public static HorizontalLayoutGroup AddHorizontalLayout(GameObject target, float spacing = 10f, int pad = 8)
        {
            HorizontalLayoutGroup hlg = target.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            hlg.padding = new RectOffset(pad, pad, pad, pad);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = false;
            return hlg;
        }
    }
}
