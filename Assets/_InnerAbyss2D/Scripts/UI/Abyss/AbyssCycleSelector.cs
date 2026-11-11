using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>Organic left/right value selector (‹ value ›): click the chevrons or press left/right while selected.</summary>
    public sealed class AbyssCycleSelector : MonoBehaviour, IMoveHandler
    {
        private readonly List<string> options = new List<string>();
        private TextMeshProUGUI valueLabel;
        private Action<int> onChanged;
        public int Index { get; private set; }
        public Selectable Selectable { get; private set; }

        public static AbyssCycleSelector Create(Transform parent, string label, IList<string> values, int index, Action<int> changed, Vector2 position)
        {
            var row = AbyssTheme.Rect(label, parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), position, new Vector2(760, 64));
            AbyssTheme.TextAt("Label", row, label, 24, true, new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(10, 0), new Vector2(330, 40));
            var box = AbyssTheme.Rect("Box", row, new Vector2(1f, .5f), new Vector2(1f, .5f), new Vector2(-10, 0), new Vector2(400, 56));
            var bg = box.gameObject.AddComponent<Image>();
            bg.sprite = AbyssTheme.Sprite("button");
            bg.type = Image.Type.Sliced;
            var selector = row.gameObject.AddComponent<AbyssCycleSelector>();
            var selectable = box.gameObject.AddComponent<Button>();
            selectable.transition = Selectable.Transition.SpriteSwap;
            selectable.spriteState = new SpriteState { highlightedSprite = AbyssTheme.Sprite("button_hover"), selectedSprite = AbyssTheme.Sprite("button_hover") };
            selector.Selectable = selectable;
            box.gameObject.AddComponent<AbyssCycleForward>().Target = selector;
            var left = AbyssTheme.Image("Prev", box, "chevron", new Vector2(0f, .5f), new Vector2(34, 0), new Vector2(34, 34));
            left.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            left.raycastTarget = true;
            left.gameObject.AddComponent<Button>().onClick.AddListener(() => selector.Step(-1));
            var right = AbyssTheme.Image("Next", box, "chevron", new Vector2(1f, .5f), new Vector2(-34, 0), new Vector2(34, 34));
            right.raycastTarget = true;
            right.gameObject.AddComponent<Button>().onClick.AddListener(() => selector.Step(1));
            selector.valueLabel = AbyssTheme.TextAt("Value", box, string.Empty, 22, false, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 40), TextAlignmentOptions.Center);
            selector.options.AddRange(values);
            selector.onChanged = changed;
            selector.Index = Mathf.Clamp(index, 0, Mathf.Max(0, values.Count - 1));
            selector.Refresh();
            box.gameObject.AddComponent<AbyssButtonFeedback>();
            return selector;
        }

        public void Step(int delta)
        {
            if (options.Count == 0) return;
            Index = (Index + delta + options.Count) % options.Count;
            Refresh();
            onChanged?.Invoke(Index);
            Gameplay.Act1ProceduralAudio2D.Instance?.Play(Gameplay.Act1AudioCue2D.Ui);
        }

        private void Refresh() => valueLabel.text = options.Count > 0 ? options[Index] : "—";

        public void OnMove(AxisEventData eventData)
        {
            if (eventData.moveDir == MoveDirection.Left) { Step(-1); eventData.Use(); }
            else if (eventData.moveDir == MoveDirection.Right) { Step(1); eventData.Use(); }
        }
    }
}
