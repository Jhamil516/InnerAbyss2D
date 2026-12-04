using System;
using System.Collections.Generic;
using InnerAbyss2D.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Themed options shared by the main menu and the pause menu: master/music/effects volume,
    /// resolution, fullscreen, accessibility (text size, reduced flashes, HUD opacity) and guidance (the guide toward the
    /// objective, the signs on the map).
    /// Every value applies immediately and is stored in PlayerPrefs.
    /// </summary>
    public sealed class AbyssOptionsPanel : MonoBehaviour
    {
        private Action onBack;
        private Button backButton;
        private readonly List<Resolution> resolutions = new List<Resolution>();
        public GameObject FirstSelectable { get; private set; }

        public static AbyssOptionsPanel Create(Transform parent, Action back)
        {
            var frame = AbyssTheme.Rect("Options", parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(980, 1010));
            AbyssTheme.Panel("Panel", frame, "panel_organic");
            AbyssTheme.TextAt("Title", frame, "OPCIONES", 48, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -70), new Vector2(800, 60), TextAlignmentOptions.Center);
            AbyssTheme.Divider(frame, new Vector2(.5f, 1f), new Vector2(0, -110), 520);
            var panel = frame.gameObject.AddComponent<AbyssOptionsPanel>();
            panel.onBack = back;
            panel.Build(frame);
            return panel;
        }

        private void Section(Transform parent, string title, float y) =>
            AbyssTheme.TextAt(title, parent, title, 20, true, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, y), new Vector2(760, 30), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);

        private Slider SliderRow(Transform parent, string label, float value, UnityEngine.Events.UnityAction<float> changed, float y, Color color)
        {
            AbyssTheme.TextAt(label, parent, label, 24, true, new Vector2(.5f, .5f), new Vector2(0f, .5f), new Vector2(-370, y), new Vector2(330, 40));
            var s = AbyssTheme.Slider(label + " slider", parent, value, color, changed);
            s.GetComponent<RectTransform>().anchoredPosition = new Vector2(170, y);
            return s;
        }

        private void Build(Transform frame)
        {
            // five volumes: general, music, effects, interface and ambience (each bus apart from the others)
            Section(frame, "— SONIDO —", 368);
            var master = SliderRow(frame, "VOLUMEN GENERAL", AudioSettingsStore.Master, AudioSettingsStore.SetMaster, 330, AbyssTheme.Energy);
            SliderRow(frame, "MÚSICA", AudioSettingsStore.Music, AudioSettingsStore.SetMusic, 292, AbyssTheme.Energy);
            SliderRow(frame, "EFECTOS", AudioSettingsStore.Sfx, AudioSettingsStore.SetSfx, 254, AbyssTheme.Energy);
            SliderRow(frame, "INTERFAZ", AudioSettingsStore.Ui, AudioSettingsStore.SetUi, 216, AbyssTheme.Energy);
            SliderRow(frame, "AMBIENTE", AudioSettingsStore.Ambient, AudioSettingsStore.SetAmbient, 178, AbyssTheme.Energy);
            FirstSelectable = master.gameObject;

            Section(frame, "— PANTALLA —", 138);
            var labels = new List<string>();
            int current = 0;
            foreach (var r in Screen.resolutions)
                if (resolutions.FindIndex(x => x.width == r.width && x.height == r.height) < 0) resolutions.Add(r);
            if (resolutions.Count == 0) resolutions.Add(new Resolution { width = Screen.width, height = Screen.height });
            int savedW = PlayerPrefs.GetInt("settings.resolution.width", Screen.width), savedH = PlayerPrefs.GetInt("settings.resolution.height", Screen.height);
            for (int i = 0; i < resolutions.Count; i++)
            {
                labels.Add($"{resolutions[i].width} × {resolutions[i].height}");
                if (resolutions[i].width == savedW && resolutions[i].height == savedH) current = i;
            }
            AbyssCycleSelector.Create(frame, "RESOLUCIÓN", labels, current, i =>
            {
                var r = resolutions[i];
                Screen.SetResolution(r.width, r.height, Screen.fullScreen);
                PlayerPrefs.SetInt("settings.resolution.width", r.width);
                PlayerPrefs.SetInt("settings.resolution.height", r.height);
                PlayerPrefs.Save();
            }, new Vector2(0, 92));
            bool full = PlayerPrefs.GetInt("settings.fullscreen", Screen.fullScreen ? 1 : 0) != 0;
            AbyssCycleSelector.Create(frame, "PANTALLA COMPLETA", new[] { "No", "Sí" }, full ? 1 : 0, i =>
            {
                Screen.fullScreen = i == 1;
                PlayerPrefs.SetInt("settings.fullscreen", i);
                PlayerPrefs.Save();
            }, new Vector2(0, 32));

            Section(frame, "— ACCESIBILIDAD —", -16);
            AbyssCycleSelector.Create(frame, "TAMAÑO DEL TEXTO", new[] { "Normal", "Grande", "Muy grande" }, AccessibilitySettings.TextScaleLevel,
                i => AccessibilitySettings.TextScaleLevel = i, new Vector2(0, -62));
            AbyssCycleSelector.Create(frame, "REDUCIR DESTELLOS", new[] { "No", "Sí" }, AccessibilitySettings.ReduceFlashes ? 1 : 0,
                i => AccessibilitySettings.ReduceFlashes = i == 1, new Vector2(0, -122));
            SliderRow(frame, "OPACIDAD DEL HUD", Mathf.InverseLerp(.2f, 1f, AccessibilitySettings.HudOpacity),
                v => AccessibilitySettings.HudOpacity = Mathf.Lerp(.2f, 1f, v), -176, AbyssTheme.CeroAccent);

            // where to go: the arrow toward the objective and the signs drawn on the map
            Section(frame, "— GUÍA —", -218);
            AbyssCycleSelector.Create(frame, "FLECHA AL OBJETIVO", new[] { "Automática", "Siempre", "Desactivada" }, AccessibilitySettings.GuideMode,
                i => AccessibilitySettings.GuideMode = i, new Vector2(0, -264));
            AbyssCycleSelector.Create(frame, "SEÑALES DEL MAPA", new[] { "Todas", "Solo el objetivo", "Ninguna" }, AccessibilitySettings.MapSignals,
                i => AccessibilitySettings.MapSignals = i, new Vector2(0, -324));

            backButton = AbyssTheme.Button("Back", frame, "VOLVER", new Vector2(360, 72), () => onBack?.Invoke());
            backButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -428);
        }
    }
}
