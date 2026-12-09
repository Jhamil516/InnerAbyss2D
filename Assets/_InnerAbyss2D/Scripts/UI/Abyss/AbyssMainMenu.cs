using System;
using System.Collections.Generic;
using DG.Tweening;
using InnerAbyss2D.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Main menu «Ante la cavidad» (2026-12-09, from the Codex concept 05_Ante_La_Cavidad): Cero and Kael seen
    /// from behind, small on a ledge before a vast organic cavern; the INNER ABYSS title top left, the six
    /// actions in a right-hand column whose focus is a membrane with a bioluminescent tip, the latest save top
    /// right and the endings seen bottom right. The scene (backdrop + pair + light) is a fixed 1920x1080 plate
    /// scaled to cover the screen, so the pair always stands on its ledge and nothing is stretched; the
    /// interface is anchored to the screen corners. Continue loads the most recent save; New Game / Load open
    /// the slot selector; Options and Credits are themed panels.
    /// </summary>
    public sealed class AbyssMainMenu : MonoBehaviour
    {
        private const float PlateW = 1920f, PlateH = 1080f, Overscan = 1.025f;
        private static readonly Color Bone = new Color32(244, 228, 216, 255);
        private static readonly Color BoneDim = new Color32(220, 207, 197, 255);
        private static readonly Color Lumen = new Color32(120, 214, 204, 255);

        private RectTransform scene, pair, cavityLight;
        private Image cavityLightImage, titleDot;
        private CanvasGroup mainGroup, chrome, fader;
        private Button continueButton;
        private TextMeshProUGUI continueInfo, saveDetail, endingsLine, endingsNames;
        private Button actSelectButton;
        private bool actSelectRegenerate;
        public string EndingsLine => endingsLine != null ? endingsLine.text : string.Empty;
        private readonly List<Button> buttons = new List<Button>();
        private readonly List<Row> rows = new List<Row>();
        private readonly List<Mote> motes = new List<Mote>();
        private GameObject overlay;
        private GameObject lastSelected;

        /// <summary>One action of the column: its focus membrane, lumen dot, underline and label.</summary>
        private sealed class Row
        {
            public Button Button;
            public RectTransform LabelRect;
            public TextMeshProUGUI Label;
            public Image Membrane, Dot, Line;
            public float Focus;
        }

        /// <summary>A drifting spore or a falling drip of the cavern (plate coordinates).</summary>
        private sealed class Mote
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Start;
            public float Speed, Travel, Phase, Alpha;
            public bool Drip;
        }

        /// <summary>«PROBAR UN ACTO» (testing aid): in the Editor, in development builds, or with -innerabyss-actselect.</summary>
        public static bool ActSelectAvailable =>
            Application.isEditor || Debug.isDebugBuild || Array.IndexOf(Environment.GetCommandLineArgs(), "-innerabyss-actselect") >= 0;

        public static AbyssMainMenu Create()
        {
            var canvas = AbyssTheme.CreateCanvas("[INNER ABYSS] Main menu", 100);
            var menu = canvas.gameObject.AddComponent<AbyssMainMenu>();
            menu.Build(canvas.transform);
            return menu;
        }

        /// <summary>Concept coordinates (1920x1080, origin top left) → position in the centred plate.</summary>
        private static Vector2 P(float x, float y) => new Vector2(x - PlateW * .5f, PlateH * .5f - y);

        private static Image Fill(string name, Transform parent, string sprite, Color tint)
        {
            var img = AbyssTheme.Image(name, parent, sprite, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, tint);
            img.preserveAspect = false;
            img.rectTransform.anchorMin = Vector2.zero; img.rectTransform.anchorMax = Vector2.one;
            img.rectTransform.offsetMin = img.rectTransform.offsetMax = Vector2.zero;
            return img;
        }

        private static Image Plate(string name, Transform parent, string sprite, Vector2 at, Vector2 size, Color tint)
        {
            var img = AbyssTheme.Image(name, parent, sprite, new Vector2(.5f, .5f), at, size, tint);
            img.preserveAspect = false;
            return img;
        }

        private void Build(Transform root)
        {
            Fill("Base", root, null, new Color(.05f, .015f, .03f, 1f));

            // ── the scene: one 1920x1080 plate (cavern, light, pair) scaled to cover any aspect ──
            scene = AbyssTheme.Rect("Cavern scene", root, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(PlateW, PlateH));
            Plate("Cavern", scene, "MenuCavern/cavern_bg", Vector2.zero, new Vector2(PlateW, PlateH), Color.white);
            cavityLightImage = Plate("Cavity light", scene, "MenuCavern/soft_glow", P(1000, 430), new Vector2(980, 760), new Color(.47f, .95f, .9f, .1f));
            cavityLight = cavityLightImage.rectTransform;
            for (int i = 0; i < 16; i++) motes.Add(NewMote(true, i));
            // the pair stands on the ledge of the backdrop (line of support y = 923 in the concept)
            Plate("Pair back light", scene, "MenuCavern/soft_glow", P(770, 760), new Vector2(560, 560), new Color(.3f, .66f, .64f, .16f));
            Plate("Pair contact shadow", scene, "MenuCavern/soft_glow", P(781, 915), new Vector2(350, 62), new Color(.015f, 0f, .02f, .85f));
            var pairImage = AbyssTheme.Image("Cero and Kael", scene, "MenuCavern/cavern_pair", new Vector2(.5f, .5f), Vector2.zero, new Vector2(313, 320), new Color(.8f, .82f, .84f, 1f));
            pair = pairImage.rectTransform;
            pair.pivot = new Vector2(.5f, 0f);
            pair.anchoredPosition = P(775.5f, 923f);
            for (int i = 0; i < 22; i++) motes.Add(NewMote(false, i));

            // ── grading over the plate: a deeper veil under the menu column, the shared vignette ──
            var veil = AbyssTheme.Image("Menu veil", root, "MenuCavern/shade_h", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.03f, .008f, .02f, .62f));
            veil.preserveAspect = false;
            veil.rectTransform.anchorMin = new Vector2(.58f, 0f); veil.rectTransform.anchorMax = Vector2.one;
            veil.rectTransform.offsetMin = veil.rectTransform.offsetMax = Vector2.zero;
            Fill("Vignette", root, "vignette", new Color(1f, 1f, 1f, .85f));

            // the corner texts fade away under an open panel (their lines would cross the panel's title)
            var chromeRoot = AbyssTheme.Stretch("Interface", root);
            chrome = chromeRoot.gameObject.AddComponent<CanvasGroup>();
            chrome.blocksRaycasts = false;

            // ── title, top left ──
            var title = AbyssTheme.TextAt("Title", chromeRoot, "INNER ABYSS", 88, true, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(128, -72),
                new Vector2(820, 130), TextAlignmentOptions.TopLeft, Bone);
            title.characterSpacing = 3f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            AbyssTheme.Image("Title line", chromeRoot, "MenuCavern/title_line", new Vector2(0f, 1f), new Vector2(424, -199), new Vector2(580, 14));
            titleDot = AbyssTheme.Image("Title lumen", chromeRoot, "MenuCavern/glow_dot", new Vector2(0f, 1f), new Vector2(508, -199), new Vector2(40, 40), Lumen);

            // ── latest save, top right ──
            AbyssTheme.Image("Save rule", chromeRoot, null, new Vector2(1f, 1f), new Vector2(-411, -146), new Vector2(2, 68), new Color32(198, 149, 135, 220));
            continueInfo = InfoText("Continue info", chromeRoot, new Vector2(1f, 1f), new Vector2(-380, -108), 25f);
            saveDetail = InfoText("Save detail", chromeRoot, new Vector2(1f, 1f), new Vector2(-380, -147), 25f);

            // ── the six actions, right column ──
            var column = AbyssTheme.Rect("Main column", root, new Vector2(1f, .5f), new Vector2(.5f, .5f), new Vector2(-289, 0), new Vector2(438, 540));
            mainGroup = column.gameObject.AddComponent<CanvasGroup>();
            string[] labels = { "CONTINUAR", "NUEVA PARTIDA", "CARGAR PARTIDA", "OPCIONES", "CRÉDITOS", "SALIR" };
            Action[] actions = { Continue, () => OpenSlots(AbyssSlotMenu.SlotMode.NewGame), () => OpenSlots(AbyssSlotMenu.SlotMode.Load), OpenOptions, OpenCredits, Quit };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var b = AbyssTheme.Button(labels[i], column, labels[i], new Vector2(438, 58), () => actions[index]());
                b.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 225 - i * 82);
                b.gameObject.AddComponent<MenuSelectionReporter>().Selected = OnButtonSelected;
                rows.Add(Dress(b));
                buttons.Add(b);
            }
            continueButton = buttons[0];

            // ── endings seen on this machine (global profile, independent of the slots), bottom right ──
            AbyssTheme.Image("Endings rule", chromeRoot, null, new Vector2(1f, 0f), new Vector2(-236, 118), new Vector2(348, 2), new Color32(171, 111, 100, 150));
            endingsLine = InfoText("Endings seen", chromeRoot, new Vector2(1f, 0f), new Vector2(-380, 104), 25f);
            endingsNames = AbyssTheme.TextAt("Endings names", chromeRoot, string.Empty, 18, false, new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(-380, 66),
                new Vector2(370, 26), TextAlignmentOptions.TopLeft, new Color32(196, 182, 170, 255));
            endingsNames.textWrappingMode = TextWrappingModes.NoWrap;
            endingsNames.enableAutoSizing = true; endingsNames.fontSizeMin = 13f; endingsNames.fontSizeMax = 18f;

            // testing aid: start at any act (test slot only). Kept for the Editor, development builds and the
            // -innerabyss-actselect switch; the delivery build does not show it
            if (ActSelectAvailable)
            {
                actSelectButton = AbyssTheme.Button("Act select (test)", root, "PROBAR UN ACTO", new Vector2(300, 48), OpenActSelect);
                var asRt = actSelectButton.GetComponent<RectTransform>();
                asRt.anchorMin = asRt.anchorMax = new Vector2(0f, 0f);
                asRt.anchoredPosition = new Vector2(190, 58);
                actSelectButton.GetComponentInChildren<TextMeshProUGUI>().fontSize = 21f;
                AbyssTheme.TextAt("Act select note", asRt, "modo de pruebas · usa la ranura de pruebas", 15, false, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                    new Vector2(0, -36), new Vector2(380, 22), TextAlignmentOptions.Center, new Color(1f, 1f, 1f, .4f));
            }

            var fade = Fill("Fader", root, null, Color.black);
            fader = fade.gameObject.AddComponent<CanvasGroup>();
            fader.blocksRaycasts = false;
            fader.alpha = 1f;
            fader.DOFade(0f, 1.1f).SetUpdate(true).SetLink(gameObject);

            RefreshContinue();
            FitScene();
            Select(continueButton.interactable ? continueButton.gameObject : buttons[1].gameObject);
        }

        private static TextMeshProUGUI InfoText(string name, Transform root, Vector2 anchor, Vector2 position, float size)
        {
            var t = AbyssTheme.TextAt(name, root, string.Empty, size, true, anchor, new Vector2(0f, 1f), position, new Vector2(372, 34),
                TextAlignmentOptions.TopLeft, BoneDim);
            t.characterSpacing = 1.5f;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = 15f; t.fontSizeMax = size;
            return t;
        }

        /// <summary>Turns a themed button into a row of the column: no box, a membrane that grows on focus.</summary>
        private static Row Dress(Button b)
        {
            var image = b.GetComponent<Image>();
            image.sprite = null;
            image.color = new Color(0f, 0f, 0f, 0f);     // still the raycast target of the row
            b.transition = Selectable.Transition.None;
            var row = new Row { Button = b };
            row.Membrane = AbyssTheme.Image("Focus membrane", b.transform, "MenuCavern/focus_membrane", new Vector2(.5f, .5f), new Vector2(-10.5f, 6f), new Vector2(479, 64));
            row.Membrane.preserveAspect = false;
            row.Membrane.transform.SetAsFirstSibling();
            row.Line = AbyssTheme.Image("Row line", b.transform, "MenuCavern/row_line", new Vector2(.5f, .5f), new Vector2(6.5f, -29f), new Vector2(440, 8));
            row.Line.preserveAspect = false;
            row.Dot = AbyssTheme.Image("Lumen", b.transform, "MenuCavern/glow_dot", new Vector2(.5f, .5f), new Vector2(-247f, 7f), new Vector2(44, 44), Lumen);
            row.Label = b.GetComponentInChildren<TextMeshProUGUI>();
            row.Label.alignment = TextAlignmentOptions.MidlineLeft;
            row.Label.fontSize = 33f;
            row.Label.characterSpacing = 2f;
            row.Label.textWrappingMode = TextWrappingModes.NoWrap;
            row.LabelRect = row.Label.rectTransform;
            row.LabelRect.offsetMin = new Vector2(24, 2);
            row.LabelRect.offsetMax = new Vector2(-8, 2);
            row.Label.transform.SetAsLastSibling();
            Paint(row, 0f, true, 0f);
            return row;
        }

        private static void Paint(Row row, float f, bool interactable, float t)
        {
            row.Membrane.color = new Color(1f, 1f, 1f, f);
            row.Dot.color = new Color(Lumen.r, Lumen.g, Lumen.b, f * (.78f + .22f * Mathf.Sin(t * 2.2f)));
            row.Line.color = new Color(1f, 1f, 1f, (1f - f) * (interactable ? 1f : .5f));
            var label = interactable ? Color.Lerp(BoneDim, Bone, f) : new Color(BoneDim.r, BoneDim.g, BoneDim.b, .32f);
            row.Label.color = label;
            row.Label.fontSize = Mathf.Lerp(33f, 35f, f);
            row.LabelRect.offsetMin = new Vector2(24 + 4f * f, 2);
        }

        private Mote NewMote(bool drip, int i)
        {
            var m = new Mote { Drip = drip };
            m.Image = Plate(drip ? "Drip" : "Spore", scene, drip ? "MenuCavern/glow_dot" : "orb_energy", Vector2.zero,
                drip ? new Vector2(7, 16) : Vector2.one * UnityEngine.Random.Range(5f, 11f), Color.clear);
            m.Rect = m.Image.rectTransform;
            Respawn(m, true);
            return m;
        }

        private static void Respawn(Mote m, bool anywhere)
        {
            if (m.Drip)
            {
                // drips fall from the ceiling of the cavern, between the title and the menu
                m.Start = P(UnityEngine.Random.Range(560f, 1330f), UnityEngine.Random.Range(150f, 360f));
                m.Speed = UnityEngine.Random.Range(18f, 34f);
                m.Travel = UnityEngine.Random.Range(90f, 190f);
                m.Alpha = UnityEngine.Random.Range(.25f, .55f);
            }
            else
            {
                m.Start = P(UnityEngine.Random.Range(260f, 1500f), UnityEngine.Random.Range(560f, 1060f));
                m.Speed = UnityEngine.Random.Range(9f, 20f);
                m.Travel = UnityEngine.Random.Range(220f, 520f);
                m.Alpha = UnityEngine.Random.Range(.12f, .34f);
            }
            m.Phase = anywhere ? UnityEngine.Random.value : 0f;
        }

        private void RefreshContinue()
        {
            int slot = LatestSlot(out var summary);
            continueButton.interactable = slot >= 0;
            if (slot >= 0)
            {
                int minutes = Mathf.FloorToInt(summary.playTimeSeconds / 60f);
                continueInfo.text = $"RANURA {slot + 1:00}  ·  ACTO {Roman(summary.act)}  ·  {minutes / 60:00}:{minutes % 60:00}";
                saveDetail.text = $"MUTÁGENO {summary.mutagen:00}";
            }
            else
            {
                continueInfo.text = "SIN PARTIDA GUARDADA";
                saveDetail.text = "COMIENZA UNA NUEVA PARTIDA";
            }
            int seen = (EndingsProfile.Has(EndingsProfile.Cero) ? 1 : 0) + (EndingsProfile.Has(EndingsProfile.Kael) ? 1 : 0);
            endingsLine.text = $"FINALES VISTOS  {seen} / 2";
            string names = EndingsProfile.Summary();
            endingsNames.text = names.StartsWith("FINALES VISTOS · ") ? names.Substring("FINALES VISTOS · ".Length) : names;
            for (int i = 0; i < rows.Count; i++) Paint(rows[i], rows[i].Focus, rows[i].Button.interactable, Time.unscaledTime);
        }

        private static string Roman(int act) => act switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", _ => act.ToString() };

        public static int LatestSlot(out SaveSlotSummary latest)
        {
            latest = null;
            int best = -1;
            DateTime bestTime = DateTime.MinValue;
            for (int i = 0; i < SaveSystem.SlotCount; i++)
            {
                var s = SaveSystem.Summarize(i);
                if (!s.exists) continue;
                DateTime.TryParse(s.savedAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var t);
                if (best < 0 || t > bestTime) { best = i; bestTime = t; latest = s; }
            }
            return best;
        }

        /// <summary>Scales the 1920x1080 plate to cover the canvas (16:10, 21:9...) without stretching it.</summary>
        private void FitScene()
        {
            var size = ((RectTransform)transform).rect.size;
            if (size.x <= 0f || size.y <= 0f) return;
            scene.localScale = Vector3.one * (Mathf.Max(size.x / PlateW, size.y / PlateH) * Overscan);
        }

        private void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            Vector2 mouse = Vector2.zero;
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null) mouse = new Vector2(m.position.ReadValue().x / Mathf.Max(1, Screen.width) - .5f, m.position.ReadValue().y / Mathf.Max(1, Screen.height) - .5f);
            FitScene();
            // a slow, shallow parallax of the whole plate: the pair stays on its ledge
            scene.anchoredPosition = new Vector2(Mathf.Sin(t * .05f) * 5f - mouse.x * 12f, Mathf.Sin(t * .07f) * 3f - mouse.y * 6f);
            float breath = .5f + .5f * Mathf.Sin(t * .55f);
            cavityLightImage.color = new Color(.47f, .95f, .9f, .07f + .06f * breath);
            cavityLight.localScale = Vector3.one * (1f + .03f * breath);
            pair.localScale = new Vector3(1f, 1f + .004f * Mathf.Sin(t * 1.25f), 1f);
            titleDot.color = new Color(Lumen.r, Lumen.g, Lumen.b, .72f + .28f * Mathf.Sin(t * 1.6f));
            for (int i = 0; i < motes.Count; i++)
            {
                var mote = motes[i];
                mote.Phase += dt * mote.Speed / mote.Travel;
                if (mote.Phase >= 1f) { Respawn(mote, false); }
                float p = mote.Phase;
                float fade = Mathf.Clamp01(p / .15f) * Mathf.Clamp01((1f - p) / .25f);
                var offset = mote.Drip
                    ? new Vector2(0f, -p * p * mote.Travel)
                    : new Vector2(Mathf.Sin(t * .5f + i) * 14f, p * mote.Travel);
                mote.Rect.anchoredPosition = mote.Start + offset;
                mote.Image.color = mote.Drip
                    ? new Color(.62f, 1f, .94f, mote.Alpha * fade)
                    : (i % 3 == 0 ? new Color(1f, .78f, .76f, mote.Alpha * fade) : new Color(.6f, 1f, .92f, mote.Alpha * fade));
            }

            // back: Esc on the keyboard or B / circle on a gamepad closes the open panel (its own «VOLVER»)
            if (overlay != null && AbyssTheme.BackPressed() && AbyssTheme.InvokeBack(overlay)) return;
            GameObject focused = lastSelected;
            if (overlay == null && EventSystem.current != null)
            {
                var selected = EventSystem.current.currentSelectedGameObject;
                if (selected == null && lastSelected != null) Select(lastSelected);
                // the pointer may rest on «CONTINUAR» without a save: the focus stays on a live action
                else if (selected != null && selected.TryGetComponent(out Button b) && buttons.Contains(b) && !b.interactable)
                    Select(lastSelected != null ? lastSelected : buttons[1].gameObject);
                else if (selected != null) focused = selected;
            }
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                bool on = row.Button.interactable && row.Button.gameObject == focused;
                row.Focus = Mathf.MoveTowards(row.Focus, on ? 1f : 0f, dt * 7f);
                Paint(row, row.Focus, row.Button.interactable, t);
            }
        }

        private void OnButtonSelected(GameObject button)
        {
            if (button.TryGetComponent(out Button b) && !b.interactable) return;
            lastSelected = button;
        }

        private static void Select(GameObject go) => AbyssTheme.Select(go);

        private void SetMainInteractable(bool on)
        {
            mainGroup.interactable = on;
            mainGroup.blocksRaycasts = on;
            mainGroup.DOFade(on ? 1f : .12f, .2f).SetUpdate(true).SetLink(gameObject);
            chrome.DOFade(on ? 1f : 0f, .2f).SetUpdate(true).SetLink(gameObject);
        }

        private void CloseOverlay()
        {
            if (overlay != null) Destroy(overlay);
            overlay = null;
            SetMainInteractable(true);
            RefreshContinue();
            Select(lastSelected != null ? lastSelected : buttons[1].gameObject);
        }

        private void Continue()
        {
            int slot = LatestSlot(out _);
            if (slot < 0 || !GameSession.Load(slot)) return;
            string scene = string.IsNullOrEmpty(GameSession.Data.sceneName) ? AbyssSlotMenu.FirstScene : GameSession.Data.sceneName;
            LoadScene(scene);
        }

        public void LoadScene(string scene)
        {
            SetMainInteractable(false);
            fader.blocksRaycasts = true;
            fader.DOFade(1f, .6f).SetUpdate(true).OnComplete(() => SceneManager.LoadScene(scene));
        }

        private void OpenSlots(AbyssSlotMenu.SlotMode mode)
        {
            SetMainInteractable(false);
            var menu = AbyssSlotMenu.Open(CloseOverlayFromSlots, mode, this);
            overlay = menu.gameObject;
        }

        private void CloseOverlayFromSlots()
        {
            overlay = null;
            SetMainInteractable(true);
            RefreshContinue();
            Select(lastSelected != null ? lastSelected : buttons[1].gameObject);
        }

        private RectTransform OverlayRoot(string name)
        {
            var o = AbyssTheme.Stretch(name, transform);
            var dim = AbyssTheme.Image("Dim", o, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.04f, .01f, .02f, .7f));
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.sizeDelta = Vector2.zero;
            dim.raycastTarget = true;
            var group = o.gameObject.AddComponent<CanvasGroup>();
            AbyssTheme.FadeIn(group, .2f);
            overlay = o.gameObject;
            SetMainInteractable(false);
            return o;
        }

        private void OpenOptions()
        {
            var o = OverlayRoot("Options overlay");
            var panel = AbyssOptionsPanel.Create(o, CloseOverlay);
            Select(panel.FirstSelectable);
        }

        /// <summary>TEMPORARY · testing aid: pick an act or a key moment of the Act IV and start a test game there.</summary>
        public void OpenActSelect()
        {
            var o = OverlayRoot("Act select overlay");
            var panel = AbyssTheme.Rect("Panel", o, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1180, 940));
            AbyssTheme.Panel("Panel bg", panel, "panel_organic_crimson");
            AbyssTheme.TextAt("Title", panel, "PROBAR UN ACTO", 44, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -62), new Vector2(900, 56), TextAlignmentOptions.Center);
            AbyssTheme.TextAt("Note", panel, "Temporal, para pruebas. Empieza en la ranura de pruebas con lo anterior ya vivido; tus partidas no se tocan.", 20, false,
                new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -104), new Vector2(1060, 30), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
            var detail = AbyssTheme.TextAt("Detail", panel, string.Empty, 22, false, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 62), new Vector2(1060, 30),
                TextAlignmentOptions.Center, AbyssTheme.Ivory);
            GameObject first = null;
            var points = InnerAbyss2D.Gameplay.ActSelect2D.Points;
            float step = points.Length > 9 ? 48f : 62f, height = points.Length > 9 ? 44f : 56f;   // more points: a tighter list
            for (int i = 0; i < points.Length; i++)
            {
                var point = points[i];
                var b = AbyssTheme.Button("Start " + point.Id, panel, point.Title, new Vector2(640, height), () => StartAt(point));
                b.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 318 - i * step);
                b.gameObject.AddComponent<MenuSelectionReporter>().Selected = _ => detail.text = point.Detail;
                if (first == null) first = b.gameObject;
            }
            Button d1 = null;
            d1 = AbyssTheme.Button("D1 toggle", panel, D1Label(), new Vector2(640, 52), () =>
            {
                actSelectRegenerate = !actSelectRegenerate;
                d1.GetComponentInChildren<TextMeshProUGUI>().text = D1Label();
            });
            d1.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -260);
            d1.gameObject.AddComponent<MenuSelectionReporter>().Selected = _ => detail.text = "Decisión del Acto II para los Actos III y IV";
            var back = AbyssTheme.Button("Back", panel, "VOLVER", new Vector2(640, 52), CloseOverlay);
            back.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -322);
            Select(first);
        }

        private string D1Label() => actSelectRegenerate ? "D1 (ACTO II): REGENERAR" : "D1 (ACTO II): CONTENER";

        /// <summary>Prepares the test slot at that point and loads the game (also used by the tests).</summary>
        public void StartAt(InnerAbyss2D.Gameplay.ActSelect2D.StartPoint point)
        {
            string scene = InnerAbyss2D.Gameplay.ActSelect2D.Prepare(point, actSelectRegenerate);
            if (overlay != null) Destroy(overlay);
            overlay = null;
            LoadScene(scene);
        }

        private void OpenCredits()
        {
            var o = OverlayRoot("Credits overlay");
            var credits = AbyssCredits.Create(o, CloseOverlay);
            Select(credits.BackButton.gameObject);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
