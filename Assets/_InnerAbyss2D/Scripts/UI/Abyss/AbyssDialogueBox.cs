using System;
using DG.Tweening;
using InnerAbyss2D.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Brief dialogue box with speaker portrait and typewriter text. Advance with E, Space, J,
    /// Enter or click. Movement and switching are locked by the director while it is open.
    /// </summary>
    public sealed class AbyssDialogueBox : AbyssScreen
    {
        public override bool PausesTime => false;
        public override bool ClosableByBack => false;

        private Image portrait, frame;
        private TextMeshProUGUI speaker, body, hint;
        private DialogueLine2D[] lines;
        private Action onComplete;
        private int index;
        private float openedAt;
        private Tween typing;

        protected override void Build()
        {
            var box = AbyssTheme.Rect("Box", transform, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0, 40), new Vector2(1500, 260));
            AbyssTheme.Panel("Panel", box);
            portrait = AbyssTheme.Image("Portrait", box, "portrait_cero", new Vector2(0f, .5f), new Vector2(150, 0), new Vector2(190, 190));
            frame = AbyssTheme.Image("Frame", box, "frame_portrait_cero", new Vector2(0f, .5f), new Vector2(150, 0), new Vector2(226, 226));
            speaker = AbyssTheme.TextAt("Speaker", box, "CERO", 34, true, new Vector2(0f, 1f), new Vector2(0f, .5f), new Vector2(290, -52), new Vector2(900, 44));
            AbyssTheme.Image("Vine", box, "divider", new Vector2(0f, 1f), new Vector2(480, -82), new Vector2(380, 22), new Color(1, 1, 1, .7f));
            body = AbyssTheme.TextAt("Body", box, string.Empty, 30, false, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(290, -100), new Vector2(1150, 130));
            hint = AbyssTheme.TextAt("Hint", box, "E · continuar", 20, true, new Vector2(1f, 0f), new Vector2(1f, .5f), new Vector2(-50, 30), new Vector2(300, 30), TextAlignmentOptions.Right, AbyssTheme.IvoryDim);
        }

        public void Play(DialogueLine2D[] dialogueLines, Action done)
        {
            lines = dialogueLines;
            onComplete = done;
            index = 0;
            openedAt = Time.unscaledTime;
            Open();
            ShowLine();
        }

        private void ShowLine()
        {
            var line = lines[index];
            string who = string.IsNullOrEmpty(line.speaker) ? string.Empty : line.speaker;
            speaker.text = who.ToUpperInvariant();
            bool kael = who.StartsWith("Kael", StringComparison.OrdinalIgnoreCase);
            bool cero = who.StartsWith("Cero", StringComparison.OrdinalIgnoreCase);
            portrait.gameObject.SetActive(kael || cero);
            frame.gameObject.SetActive(true);
            if (kael || cero)
            {
                portrait.sprite = AbyssTheme.Sprite(kael ? "portrait_kael" : "portrait_cero");
                frame.sprite = AbyssTheme.Sprite(kael ? "frame_portrait_kael" : "frame_portrait_cero");
            }
            else frame.sprite = AbyssTheme.Sprite("frame_power_cero");
            speaker.color = kael ? AbyssTheme.KaelAccent : cero ? AbyssTheme.CeroAccent : AbyssTheme.Ivory;
            body.text = line.text;
            body.fontSize = 30f * AccessibilitySettings.TextScale;
            body.maxVisibleCharacters = 0;
            typing?.Kill();
            int total = line.text.Length;
            typing = DOTween.To(() => body.maxVisibleCharacters, v => body.maxVisibleCharacters = v, total, Mathf.Clamp(total * .022f, .2f, 2.5f))
                .SetEase(Ease.Linear).SetUpdate(true);
            hint.text = index < lines.Length - 1 ? "E · continuar" : "E · cerrar";
        }

        /// <summary>Ends the whole conversation immediately (skip / automated tests).</summary>
        public void Skip()
        {
            if (!IsOpen) return;
            typing?.Kill();
            Close();
            var done = onComplete;
            onComplete = null;
            done?.Invoke();
        }

        private void Update()
        {
            if (!IsOpen || Time.unscaledTime - openedAt < .2f) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            bool advance = (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame ||
                                                 keyboard.jKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                           || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                           || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (!advance) return;
            if (typing != null && typing.IsActive() && typing.IsPlaying())
            {
                typing.Complete();
                return;
            }
            index++;
            if (index < lines.Length)
            {
                ShowLine();
                return;
            }
            Close();
            var done = onComplete;
            onComplete = null;
            done?.Invoke();
        }
    }
}
