using DG.Tweening;
using InnerAbyss2D.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Pause (Esc): same visual identity as the main menu over a translucent veil that keeps the
    /// scene readable. Resume, Map, Guide (what to do and how everything works), Upgrades (view only
    /// outside sanctuaries), Options (shared themed panel) and Main menu. With the guide or the options
    /// open, Esc / B returns to the pause column instead of closing the pause.
    /// </summary>
    public sealed class AbyssPauseMenu : AbyssScreen
    {
        private RectTransform mainColumn;
        private Button firstButton, guideButton;
        private GameObject logo;
        private TextMeshProUGUI summary;
        private GameObject optionsOverlay;
        public AbyssGuidePanel GuidePanel { get; private set; }

        // the frame a panel closed by Esc / B is not also the frame the pause closes by it
        private int overlayClosedFrame = -1;
        public override bool ClosableByBack => optionsOverlay == null && Time.frameCount != overlayClosedFrame;
        private RectTransform marker;

        protected override void Build()
        {
            var dim = AbyssTheme.Image("Veil", transform, "vignette", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.35f, .05f, .1f, 1f));
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.sizeDelta = Vector2.zero;
            dim.preserveAspect = false; dim.raycastTarget = true;
            var tint = AbyssTheme.Image("Tint", transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.05f, .01f, .03f, .45f));
            tint.rectTransform.anchorMin = Vector2.zero; tint.rectTransform.anchorMax = Vector2.one; tint.rectTransform.sizeDelta = Vector2.zero;

            logo = AbyssTheme.Image("Logo", transform, "menu_logo", new Vector2(.5f, 1f), new Vector2(0, -150), new Vector2(700, 180)).gameObject;
            summary = AbyssTheme.TextAt("Summary", transform, string.Empty, 22, false, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 70), new Vector2(1200, 30), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);

            mainColumn = AbyssTheme.Rect("Main", transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -60), new Vector2(520, 560));
            string[] labels = { "REANUDAR", "MAPA", "GUÍA", "MEJORAS", "OPCIONES", "MENÚ PRINCIPAL" };
            System.Action[] actions =
            {
                Close,
                () => { Close(); Root.Map.Open(); },
                OpenGuide,
                () => { Close(); Root.Upgrades.Show(false); },
                OpenOptions,
                () => Root.Director.ReturnToMenu()
            };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var b = AbyssTheme.Button(labels[i], mainColumn, labels[i], new Vector2(440, 66), () => actions[index]());
                b.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 200 - i * 78);
                b.gameObject.AddComponent<MenuSelectionReporter>().Selected = MoveMarker;
                if (i == 0) firstButton = b;
                if (labels[i] == "GUÍA") guideButton = b;
            }
            marker = AbyssTheme.Image("Selection leaf", mainColumn, "icon_leaf", new Vector2(.5f, .5f), new Vector2(-270, 200), new Vector2(42, 42)).rectTransform;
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

        /// <summary>«GUÍA»: what to do now and how every mechanic works.</summary>
        public void OpenGuide()
        {
            CloseOptions();
            mainColumn.gameObject.SetActive(false);
            summary.gameObject.SetActive(false);
            var o = AbyssTheme.Stretch("Guide overlay", transform);
            optionsOverlay = o.gameObject;
            // a deeper veil: the pause logo and the HUD messages must not read through the pages
            var veil = AbyssTheme.Image("Veil", o, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.035f, .01f, .02f, .9f));
            veil.rectTransform.anchorMin = Vector2.zero; veil.rectTransform.anchorMax = Vector2.one; veil.rectTransform.sizeDelta = Vector2.zero;
            veil.raycastTarget = true;
            if (logo != null) logo.SetActive(false);
            GuidePanel = AbyssGuidePanel.Create(o, () =>
            {
                CloseOptions();
                AbyssTheme.Select(guideButton != null ? guideButton.gameObject : firstButton.gameObject);
            });
            AbyssTheme.Select(GuidePanel.FirstSelectable);
        }

        private void Update()
        {
            // Esc / B inside the guide or the options goes back to the pause column (their own «VOLVER»)
            if (optionsOverlay != null && AbyssTheme.BackPressed()) AbyssTheme.InvokeBack(optionsOverlay);
        }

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
            if (optionsOverlay != null) { Destroy(optionsOverlay); overlayClosedFrame = Time.frameCount; }
            optionsOverlay = null;
            GuidePanel = null;
            if (mainColumn != null) mainColumn.gameObject.SetActive(true);
            if (summary != null) summary.gameObject.SetActive(true);
            if (logo != null) logo.SetActive(true);
        }
    }
}
