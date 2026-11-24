using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Themed yes/no confirmation over a dark veil (Acto IV: the decision D2). The safe answer («Volver») is selected when
    /// it opens, Esc answers no, nothing is chosen by walking past: an irreversible step needs an explicit «Cruzar».
    /// </summary>
    public sealed class AbyssConfirmDialog : AbyssScreen
    {
        private TextMeshProUGUI title, body, yesLabel, noLabel;
        private Button yes, no;
        private Action<bool> answered;

        public override bool PausesTime => true;
        public string Title => title != null ? title.text : string.Empty;
        public string Body => body != null ? body.text : string.Empty;

        protected override void Build()
        {
            var veil = AbyssTheme.Image("Veil", transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.03f, .01f, .03f, .78f));
            veil.rectTransform.anchorMin = Vector2.zero; veil.rectTransform.anchorMax = Vector2.one; veil.rectTransform.sizeDelta = Vector2.zero;
            veil.raycastTarget = true;
            var panel = AbyssTheme.Rect("Panel", transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1100, 460));
            AbyssTheme.Image("Leaf", panel, "icon_leaf", new Vector2(.5f, 1f), new Vector2(0, -34), new Vector2(46, 46));
            title = AbyssTheme.TextAt("Title", panel, string.Empty, 40, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -96), new Vector2(1060, 56), TextAlignmentOptions.Center);
            title.outlineWidth = .15f;
            body = AbyssTheme.TextAt("Body", panel, string.Empty, 26, false, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 20), new Vector2(980, 170), TextAlignmentOptions.Center, AbyssTheme.Ivory);
            body.textWrappingMode = TextWrappingModes.Normal;
            yes = AbyssTheme.Button("Yes", panel, "CRUZAR", new Vector2(320, 70), () => Answer(true));
            yes.GetComponent<RectTransform>().anchoredPosition = new Vector2(-190, -150);
            no = AbyssTheme.Button("No", panel, "VOLVER", new Vector2(320, 70), () => Answer(false));
            no.GetComponent<RectTransform>().anchoredPosition = new Vector2(190, -150);
            yesLabel = yes.GetComponentInChildren<TextMeshProUGUI>();
            noLabel = no.GetComponentInChildren<TextMeshProUGUI>();
        }

        public void Ask(string titleText, string bodyText, string yesText, string noText, Action<bool> done)
        {
            answered = done;
            title.text = titleText;
            body.text = bodyText;
            body.fontSize = 26f * AccessibilitySettings.TextScale;
            if (yesLabel != null) yesLabel.text = string.IsNullOrEmpty(yesText) ? "SÍ" : yesText;
            if (noLabel != null) noLabel.text = string.IsNullOrEmpty(noText) ? "NO" : noText;
            Open();
        }

        protected override void OnOpened() => AbyssTheme.Select(no.gameObject);   // the safe answer first

        /// <summary>Answers (buttons, Esc → no, tests).</summary>
        public void Answer(bool accept)
        {
            if (!IsOpen) return;
            var done = answered;
            answered = null;
            Close();
            done?.Invoke(accept);
        }

        protected override void OnClosed()
        {
            // closed by Esc / back: that is a «no»
            var done = answered;
            answered = null;
            done?.Invoke(false);
        }
    }
}
