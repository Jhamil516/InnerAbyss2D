using DG.Tweening;
using InnerAbyss2D.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Pause (Esc): same visual identity as the main menu over a translucent veil that keeps the
    /// scene readable. Resume, Map, Upgrades (view only outside sanctuaries), Options (shared
    /// themed panel) and Main menu.
    /// </summary>
    public sealed class AbyssPauseMenu : AbyssScreen
    {
        private RectTransform mainColumn;
        private Button firstButton;
        private TextMeshProUGUI summary;
        private GameObject optionsOverlay;
        private RectTransform marker;

        protected override void Build()
        {
            var dim = AbyssTheme.Image("Veil", transform, "vignette", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.35f, .05f, .1f, 1f));
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.sizeDelta = Vector2.zero;
            dim.preserveAspect = false; dim.raycastTarget = true;
            var tint = AbyssTheme.Image("Tint", transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.05f, .01f, .03f, .45f));
            tint.rectTransform.anchorMin = Vector2.zero; tint.rectTransform.anchorMax = Vector2.one; tint.rectTransform.sizeDelta = Vector2.zero;

            AbyssTheme.Image("Logo", transform, "menu_logo", new Vector2(.5f, 1f), new Vector2(0, -150), new Vector2(700, 180));
            summary = AbyssTheme.TextAt("Summary", transform, string.Empty, 22, false, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 70), new Vector2(1200, 30), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);

            mainColumn = AbyssTheme.Rect("Main", transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -60), new Vector2(520, 480));
            string[] labels = { "REANUDAR", "MAPA", "MEJORAS", "OPCIONES", "MENÚ PRINCIPAL" };
            System.Action[] actions =
            {
                Close,
                () => { Close(); Root.Map.Open(); },
                () => { Close(); Root.Upgrades.Show(false); },
                OpenOptions,
                () => Root.Director.ReturnToMenu()
            };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var b = AbyssTheme.Button(labels[i], mainColumn, labels[i], new Vector2(440, 70), () => actions[index]());
                b.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 160 - i * 84);
                b.gameObject.AddComponent<MenuSelectionReporter>().Selected = MoveMarker;
                if (i == 0) firstButton = b;
            }
            marker = AbyssTheme.Image("Selection leaf", mainColumn, "icon_leaf", new Vector2(.5f, .5f), new Vector2(-270, 160), new Vector2(42, 42)).rectTransform;
        }

        private void MoveMarker(GameObject button)
        {
            if (marker == null) return;
            marker.DOKill();
            marker.DOAnchorPos(new Vector2(-270, button.GetComponent<RectTransform>().anchoredPosition.y), .16f).SetUpdate(true).SetLink(gameObject);
        }

        protected override void OnOpened()
        {
            CloseOptions();
            var d = GameSession.Data;
            if (d != null)
            {
                int minutes = Mathf.FloorToInt(d.playTimeSeconds / 60f);
                string slot = GameSession.Slot == SaveSystem.DebugSlot ? "Partida de prueba (sin ranura)" : $"Ranura {GameSession.Slot + 1}";
                string area = Root.Director.Layout != null && Root.Director.Active != null ? Root.Director.Layout.AreaNameAt(Root.Director.Active.transform.position.x) : string.Empty;
                summary.text = $"{slot}  ·  Acto {d.act}  ·  {area}  ·  {minutes} min  ·  Mutágeno {d.mutagen}  ·  Fragmentos {d.memoryFragments}";
            }
            Root.Hud.ShowMutagenBriefly();
            AbyssTheme.Select(firstButton.gameObject);
        }

        protected override void OnClosed() => CloseOptions();

        private void OpenOptions()
        {
            mainColumn.gameObject.SetActive(false);
            var o = AbyssTheme.Stretch("Options overlay", transform);
            optionsOverlay = o.gameObject;
            var panel = AbyssOptionsPanel.Create(o, () =>
            {
                CloseOptions();
                AbyssTheme.Select(firstButton.gameObject);
            });
            AbyssTheme.Select(panel.FirstSelectable);
        }

        private void CloseOptions()
        {
            if (optionsOverlay != null) Destroy(optionsOverlay);
            optionsOverlay = null;
            if (mainColumn != null) mainColumn.gameObject.SetActive(true);
        }
    }
}
