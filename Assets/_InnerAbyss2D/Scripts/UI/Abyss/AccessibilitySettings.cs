using UnityEngine;

namespace InnerAbyss2D.UI
{
    /// <summary>Persistent accessibility preferences (PlayerPrefs), read by HUD, dialogue and combat feedback.</summary>
    public static class AccessibilitySettings
    {
        private const string TextScaleKey = "a11y.textScale";
        private const string ReduceFlashesKey = "a11y.reduceFlashes";
        private const string HudOpacityKey = "a11y.hudOpacity";
        private const string GuideModeKey = "guide.mode";
        private const string MapSignalsKey = "guide.mapSignals";

        public const int GuideAuto = 0, GuideAlways = 1, GuideOff = 2;
        public const int SignalsAll = 0, SignalsObjectiveOnly = 1, SignalsNone = 2;

        /// <summary>The on-screen guide toward the objective: automatic (appears when useful), always, or off.</summary>
        public static int GuideMode
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(GuideModeKey, GuideAuto), 0, 2);
            set { PlayerPrefs.SetInt(GuideModeKey, Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
        }

        /// <summary>What the map shows besides the protagonists: every sign, only the objective, or nothing.</summary>
        public static int MapSignals
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(MapSignalsKey, SignalsAll), 0, 2);
            set { PlayerPrefs.SetInt(MapSignalsKey, Mathf.Clamp(value, 0, 2)); PlayerPrefs.Save(); }
        }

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
