using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

namespace InnerAbyss2D.UI
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] CanvasGroup mainPanel, optionsPanel, creditsPanel;
        [SerializeField] Slider masterSlider, musicSlider, sfxSlider;
        [SerializeField] Toggle fullscreenToggle;
        [SerializeField] TMP_Dropdown resolutionDropdown;
        Resolution[] resolutions;
        readonly List<Resolution> availableResolutions = new List<Resolution>();

        public void Configure(CanvasGroup main, CanvasGroup options, CanvasGroup credits, Slider master, Slider music, Slider sfx, Toggle fullscreen, TMP_Dropdown resolution)
        {
            mainPanel = main; optionsPanel = options; creditsPanel = credits;
            masterSlider = master; musicSlider = music; sfxSlider = sfx;
            fullscreenToggle = fullscreen; resolutionDropdown = resolution;
        }
        CanvasGroup activePanel;

        void Start()
        {
            AudioSettingsStore.Apply();
            BuildThemedMenu();
            masterSlider.value = AudioSettingsStore.Master;
            musicSlider.value = AudioSettingsStore.Music;
            sfxSlider.value = AudioSettingsStore.Sfx;
            fullscreenToggle.isOn = PlayerPrefs.GetInt("settings.fullscreen", Screen.fullScreen ? 1 : 0) != 0;
            Screen.fullScreen = fullscreenToggle.isOn;
            PopulateResolutions();
            Show(mainPanel, true);
        }
        /// <summary>Opens the themed three-slot selector (new game / continue / revive the decision).</summary>
        public void NewGame()
        {
            if (FindAnyObjectByType<AbyssSlotMenu>() != null) return;
            if (activePanel) activePanel.interactable = false;
            AbyssSlotMenu.Open(() => { if (activePanel) activePanel.interactable = true; });
        }
        /// <summary>
        /// Replaces the legacy placeholder canvas with the themed INNER ABYSS main menu at runtime
        /// (the scene asset is not modified; the legacy canvas is only hidden).
        /// </summary>
        void BuildThemedMenu()
        {
            if (FindAnyObjectByType<AbyssMainMenu>() != null) return;
            var legacy = GameObject.Find("Main Menu Canvas");
            if (legacy != null)
            {
                if (legacy.TryGetComponent(out Canvas canvas)) canvas.enabled = false;
                if (legacy.TryGetComponent(out GraphicRaycaster raycaster)) raycaster.enabled = false;
            }
            AbyssMainMenu.Create();
        }

        public void ShowOptions() => Show(optionsPanel);
        public void ShowCredits() => Show(creditsPanel);
        public void ShowMain() => Show(mainPanel);
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        public void SetMaster(float value) => AudioSettingsStore.SetMaster(value);
        public void SetMusic(float value) => AudioSettingsStore.SetMusic(value);
        public void SetSfx(float value) => AudioSettingsStore.SetSfx(value);
        public void SetFullscreen(bool value) { Screen.fullScreen = value; PlayerPrefs.SetInt("settings.fullscreen", value ? 1 : 0); PlayerPrefs.Save(); }
        public void SetResolution(int index)
        {
            if (index >= 0 && index < availableResolutions.Count) {
                Screen.SetResolution(availableResolutions[index].width, availableResolutions[index].height, Screen.fullScreen);
                PlayerPrefs.SetInt("settings.resolution.width", availableResolutions[index].width);
                PlayerPrefs.SetInt("settings.resolution.height", availableResolutions[index].height);
                PlayerPrefs.Save();
            }
        }
        void PopulateResolutions()
        {
            resolutions = Screen.resolutions;
            availableResolutions.Clear();
            foreach (var resolution in resolutions)
                if (availableResolutions.FindIndex(r => r.width == resolution.width && r.height == resolution.height) < 0)
                    availableResolutions.Add(resolution);
            resolutionDropdown.ClearOptions();
            var labels = new List<string>();
            int selected = 0;
            int savedWidth = PlayerPrefs.GetInt("settings.resolution.width", Screen.width);
            int savedHeight = PlayerPrefs.GetInt("settings.resolution.height", Screen.height);
            for (int i = 0; i < availableResolutions.Count; i++)
            {
                var r = availableResolutions[i]; labels.Add($"{r.width} × {r.height}");
                if (r.width == savedWidth && r.height == savedHeight) selected = i;
            }
            resolutionDropdown.AddOptions(labels);
            resolutionDropdown.SetValueWithoutNotify(selected);
            resolutionDropdown.interactable = availableResolutions.Count > 1;
            if (availableResolutions.Count > 0 && (availableResolutions[selected].width != Screen.width || availableResolutions[selected].height != Screen.height))
                Screen.SetResolution(availableResolutions[selected].width, availableResolutions[selected].height, Screen.fullScreen);
        }
        void Show(CanvasGroup target, bool immediate = false)
        {
            var panels = new[] { mainPanel, optionsPanel, creditsPanel };
            foreach (var panel in panels) if (panel) panel.interactable = panel.blocksRaycasts = panel == target;
            if (activePanel && activePanel != target)
            {
                activePanel.DOKill();
                if (immediate) activePanel.alpha = 0;
                else activePanel.DOFade(0, .18f).SetUpdate(true);
            }
            target.DOKill(); target.gameObject.SetActive(true);
            target.alpha = immediate ? 1 : 0;
            if (!immediate) target.DOFade(1, .28f).SetUpdate(true);
            activePanel = target;
        }
    }

}
