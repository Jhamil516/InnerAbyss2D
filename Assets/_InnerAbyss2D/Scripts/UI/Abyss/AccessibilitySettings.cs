using UnityEngine;

namespace InnerAbyss2D.UI
{
    /// <summary>Persistent accessibility preferences (PlayerPrefs), read by HUD, dialogue and combat feedback.</summary>
    public static class AccessibilitySettings
    {
        private const string TextScaleKey = "a11y.textScale";
        private const string ReduceFlashesKey = "a11y.reduceFlashes";
        private const string HudOpacityKey = "a11y.hudOpacity";

        /// <summary>0 = normal, 1 = large, 2 = extra large.</summary>
        public static int TextScaleLevel
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(TextScaleKey, 0), 0, 2);
            set { PlayerPrefs.SetInt(TextScaleKey, Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
        }

        public static float TextScale => TextScaleLevel switch { 1 => 1.2f, 2 => 1.4f, _ => 1f };

        /// <summary>Disables slow-motion on precise evades and softens flashes/shakes.</summary>
        public static bool ReduceFlashes
        {
            get => PlayerPrefs.GetInt(ReduceFlashesKey, 0) != 0;
            set { PlayerPrefs.SetInt(ReduceFlashesKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        /// <summary>Minimum HUD opacity while exploring (0.2–1).</summary>
        public static float HudOpacity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(HudOpacityKey, .42f), .2f, 1f);
            set { PlayerPrefs.SetFloat(HudOpacityKey, Mathf.Clamp(value, .2f, 1f)); PlayerPrefs.Save(); }
        }
    }
}
