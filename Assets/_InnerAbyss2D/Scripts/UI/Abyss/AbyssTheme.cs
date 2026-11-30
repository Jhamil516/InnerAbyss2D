using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// INNER ABYSS visual language for runtime-built uGUI: organic frames, bone-ivory lines,
    /// warm health orbs, cyan energy, green (Cero) / crimson (Kael) accents, Cinzel titles and
    /// Alegreya Sans body text (both SIL OFL). All sprites are PROVISIONAL generated art in
    /// Resources/UI/Abyss — replaceable by final art with the same names.
    /// </summary>
    public static class AbyssTheme
    {
        public static readonly Color Ivory = new Color32(237, 230, 214, 255);
        public static readonly Color IvoryDim = new Color32(176, 164, 140, 255);
        public static readonly Color Tissue = new Color32(26, 12, 16, 235);
        public static readonly Color CeroAccent = new Color32(80, 236, 150, 255);
        public static readonly Color KaelAccent = new Color32(240, 60, 80, 255);
        public static readonly Color Energy = new Color32(150, 245, 255, 255);
        public static readonly Color Health = new Color32(255, 96, 78, 255);
        public static readonly Color Mutagen = new Color32(110, 245, 210, 255);

        private static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private static TMP_FontAsset titleFont, bodyFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            sprites.Clear();
            titleFont = null;
            bodyFont = null;
        }

        public static Sprite Sprite(string name)
        {
            if (sprites.TryGetValue(name, out var sprite) && sprite != null) return sprite;
            sprite = Resources.Load<Sprite>("UI/Abyss/" + name);
            if (sprite == null)
            {
                var texture = Resources.Load<Texture2D>("UI/Abyss/" + name);
                if (texture != null) sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), 100f);
                else Debug.LogWarning($"[AbyssTheme] Missing provisional UI sprite '{name}'.");
            }
            sprites[name] = sprite;
            return sprite;
        }

        public static TMP_FontAsset TitleFont => titleFont ??= LoadFont("Fonts/Cinzel");
        public static TMP_FontAsset BodyFont => bodyFont ??= LoadFont("Fonts/AlegreyaSans-Regular");

        private static TMP_FontAsset LoadFont(string path)
        {
            var fallback = TMP_Settings.defaultFontAsset;
            var font = Resources.Load<Font>(path);
            if (font == null) return fallback;
            var asset = TMP_FontAsset.CreateFontAsset(font);
            if (asset == null) return fallback;
            asset.name = font.name + " (runtime SDF)";
            if (fallback != null)
            {
                asset.fallbackFontAssetTable ??= new List<TMP_FontAsset>();
                asset.fallbackFontAssetTable.Add(fallback);
            }
            return asset;
        }

        public static Color Accent(bool kael) => kael ? KaelAccent : CeroAccent;

        // ------------------------------------------------------------------ builders
        public static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            go.AddComponent<GraphicRaycaster>();
            EnsureEventSystem();
            return canvas;
        }

        /// <summary>The back gesture of the menus this frame: Esc, or B / circle on a gamepad.</summary>
        public static bool BackPressed(bool keyboard = true)
        {
            var k = UnityEngine.InputSystem.Keyboard.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            return (keyboard && k != null && k.escapeKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame);
        }

        /// <summary>Presses the visible, interactable «VOLVER» (a button named Back) of a panel. False if there is none.</summary>
        public static bool InvokeBack(GameObject panel)
        {
            if (panel == null) return false;
            foreach (var b in panel.GetComponentsInChildren<Button>(false))
            {
                if (b.name != "Back" || !b.IsInteractable() || !b.gameObject.activeInHierarchy) continue;
                b.onClick.Invoke();
                return true;
            }
            return false;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null || Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem (INNER ABYSS)");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(string name, Transform parent, float inset = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image Image(string name, Transform parent, string sprite, Vector2 anchor, Vector2 position, Vector2 size, Color? tint = null)
        {
            var rt = Rect(name, parent, anchor, new Vector2(.5f, .5f), position, size);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = string.IsNullOrEmpty(sprite) ? null : Sprite(sprite);
            image.color = tint ?? Color.white;
            image.raycastTarget = false;
            image.preserveAspect = true;
            if (image.sprite != null && image.sprite.border.sqrMagnitude > 0f)
            {
                image.type = UnityEngine.UI.Image.Type.Sliced;
                image.preserveAspect = false;
            }
            return image;
        }

        public static Image Panel(string name, Transform parent, string sprite = "panel_organic")
        {
            var rt = Stretch(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = Sprite(sprite);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.raycastTarget = true;
            return image;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float size, bool title,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var label = go.AddComponent<TextMeshProUGUI>();
            label.font = title ? TitleFont : BodyFont;
            label.text = text;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = color ?? Ivory;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            if (title) label.characterSpacing = 6f;
            return label;
        }

        public static TextMeshProUGUI TextAt(string name, Transform parent, string text, float size, bool title,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 boxSize, TextAlignmentOptions alignment = TextAlignmentOptions.Left, Color? color = null)
        {
            var label = Text(name, parent, text, size, title, alignment, color);
            var rt = label.rectTransform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = boxSize;
            return label;
        }

        public static Button Button(string name, Transform parent, string label, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var rt = Rect(name, parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, size);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = Sprite("button");
            image.type = UnityEngine.UI.Image.Type.Sliced;
            var button = rt.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.SpriteSwap;
            var states = new SpriteState
            {
                highlightedSprite = Sprite("button_hover"),
                selectedSprite = Sprite("button_hover"),
                pressedSprite = Sprite("button_hover"),
                disabledSprite = Sprite("button")
            };
            button.spriteState = states;
            var text = Text("Label", rt, label, 28f, true, TextAlignmentOptions.Center);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(30, 4);
            text.rectTransform.offsetMax = new Vector2(-30, -4);
            text.characterSpacing = 4f;
            if (onClick != null) button.onClick.AddListener(onClick);
            rt.gameObject.AddComponent<AbyssButtonFeedback>();
            return button;
        }

        public static Slider Slider(string name, Transform parent, float value, Color fillColor, UnityEngine.Events.UnityAction<float> onChange)
        {
            var rt = Rect(name, parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(420, 36));
            var track = Image("Track", rt, "panel_soft", new Vector2(.5f, .5f), Vector2.zero, new Vector2(420, 26));
            track.type = UnityEngine.UI.Image.Type.Sliced;
            var fillArea = Rect("Fill Area", rt, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(384, 10));
            var fill = Image("Fill", fillArea, null, new Vector2(0f, .5f), Vector2.zero, Vector2.zero, fillColor);
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(1f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;
            var handleArea = Rect("Handle Area", rt, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(384, 36));
            var handle = Image("Handle", handleArea, "orb_energy", new Vector2(0f, .5f), Vector2.zero, new Vector2(40, 40));
            handle.raycastTarget = true;
            var slider = rt.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.SetValueWithoutNotify(value);
            if (onChange != null) slider.onValueChanged.AddListener(onChange);
            return slider;
        }

        public static void Divider(Transform parent, Vector2 anchor, Vector2 position, float width)
        {
            Image("Divider", parent, "divider", anchor, position, new Vector2(width, width / 16f));
        }

        public static void FadeIn(CanvasGroup group, float seconds = .22f)
        {
            group.DOKill();
            group.gameObject.SetActive(true);
            group.alpha = 0f;
            group.DOFade(1f, seconds).SetUpdate(true).SetLink(group.gameObject);
            group.interactable = group.blocksRaycasts = true;
        }

        public static void FadeOut(CanvasGroup group, float seconds = .16f)
        {
            group.DOKill();
            group.interactable = group.blocksRaycasts = false;
            group.DOFade(0f, seconds).SetUpdate(true).SetLink(group.gameObject).OnComplete(() => { if (group != null) group.gameObject.SetActive(false); });
        }

        public static void Select(GameObject target)
        {
            if (target == null) return;
            EnsureEventSystem();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(target);
        }
    }

}
