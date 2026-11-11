using InnerAbyss2D.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>Pause (Esc): continue, map, Mutagen trees (view only), options, return to menu.</summary>
    public sealed class AbyssPauseMenu : AbyssScreen
    {
        private RectTransform mainColumn, optionsColumn;
        private Button firstButton, optionsBack;
        private TextMeshProUGUI summary;

        protected override void Build()
        {
            var dim = AbyssTheme.Image("Dim", transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.05f, .01f, .03f, .78f));
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.sizeDelta = Vector2.zero;
            dim.raycastTarget = true;

            var frame = AbyssTheme.Rect("Frame", transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(760, 820));
            AbyssTheme.Panel("Panel", frame, "panel_organic_crimson");
            AbyssTheme.TextAt("Title", frame, "INNER ABYSS", 54, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -90), new Vector2(700, 70), TextAlignmentOptions.Center);
            AbyssTheme.TextAt("Subtitle", frame, "— PAUSA —", 24, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -140), new Vector2(700, 34), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
            AbyssTheme.Divider(frame, new Vector2(.5f, 1f), new Vector2(0, -172), 520);
            summary = AbyssTheme.TextAt("Summary", frame, string.Empty, 22, false, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 70), new Vector2(640, 60), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);

            mainColumn = AbyssTheme.Rect("Main", frame, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -20), new Vector2(520, 480));
            var layout = mainColumn.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 14; layout.childAlignment = TextAnchor.MiddleCenter; layout.childControlHeight = layout.childControlWidth = false;
            firstButton = AbyssTheme.Button("Continue", mainColumn, "CONTINUAR", new Vector2(460, 76), Close);
            AbyssTheme.Button("Map", mainColumn, "MAPA", new Vector2(460, 76), () => { Close(); Root.Map.Open(); });
            AbyssTheme.Button("Mutagen", mainColumn, "MUTÁGENO", new Vector2(460, 76), () => { Close(); Root.Upgrades.Show(false); });
            AbyssTheme.Button("Options", mainColumn, "OPCIONES", new Vector2(460, 76), ShowOptions);
            AbyssTheme.Button("Menu", mainColumn, "MENÚ PRINCIPAL", new Vector2(460, 76), () => Root.Director.ReturnToMenu());

            optionsColumn = AbyssTheme.Rect("Options", frame, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -20), new Vector2(560, 480));
            AddSlider(optionsColumn, "VOLUMEN GLOBAL", AudioSettingsStore.Master, AudioSettingsStore.SetMaster, 150);
            AddSlider(optionsColumn, "MÚSICA", AudioSettingsStore.Music, AudioSettingsStore.SetMusic, 50);
            AddSlider(optionsColumn, "EFECTOS", AudioSettingsStore.Sfx, AudioSettingsStore.SetSfx, -50);
            optionsBack = AbyssTheme.Button("Back", optionsColumn, "VOLVER", new Vector2(360, 72), ShowMain);
            optionsBack.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -170);
            optionsColumn.gameObject.SetActive(false);
        }

        private static void AddSlider(Transform parent, string label, float value, UnityEngine.Events.UnityAction<float> onChange, float y)
        {
            AbyssTheme.TextAt(label, parent, label, 24, true, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, y + 30), new Vector2(500, 34), TextAlignmentOptions.Center);
            var slider = AbyssTheme.Slider(label + " slider", parent, value, AbyssTheme.Energy, onChange);
            slider.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, y - 10);
        }

        protected override void OnOpened()
        {
            ShowMain();
            var d = GameSession.Data;
            if (d != null)
            {
                int minutes = Mathf.FloorToInt(d.playTimeSeconds / 60f);
                string slot = GameSession.Slot == SaveSystem.DebugSlot ? "Partida de prueba (sin ranura)" : $"Ranura {GameSession.Slot + 1}";
                summary.text = $"{slot}  ·  Acto {d.act}  ·  {minutes} min  ·  Mutágeno {d.mutagen}  ·  Fragmentos {d.memoryFragments}";
            }
            Root.Hud.ShowMutagenBriefly();
        }

        private void ShowOptions()
        {
            mainColumn.gameObject.SetActive(false);
            optionsColumn.gameObject.SetActive(true);
            AbyssTheme.Select(optionsBack.gameObject);
        }

        private void ShowMain()
        {
            optionsColumn.gameObject.SetActive(false);
            mainColumn.gameObject.SetActive(true);
            AbyssTheme.Select(firstButton.gameObject);
        }
    }
}
