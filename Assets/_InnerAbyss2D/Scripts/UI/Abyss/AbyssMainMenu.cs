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
    /// Themed main menu composition: layered Mar Carmesí backdrop with gentle parallax, rising
    /// motes, a pulsing heart-light behind Cero and Kael reaching for each other, the INNER ABYSS
    /// logo and organic buttons with a sliding leaf selection marker. Continue loads the most
    /// recent save; New Game / Load open the slot selector; Options and Credits are themed panels.
    /// </summary>
    public sealed class AbyssMainMenu : MonoBehaviour
    {
        private RectTransform far, near, heroes, heart, marker;
        private CanvasGroup mainGroup, fader;
        private Button continueButton;
        private TextMeshProUGUI continueInfo, endingsLine;
        private Button actSelectButton;
        private bool actSelectRegenerate;
        public string EndingsLine => endingsLine != null ? endingsLine.text : string.Empty;
        private readonly List<Button> buttons = new List<Button>();
        private readonly List<RectTransform> motes = new List<RectTransform>();
        private GameObject overlay;
        private GameObject lastSelected;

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

        private static RectTransform FullImage(string name, Transform parent, string sprite, Color tint, float extra = 0f)
        {
            var img = AbyssTheme.Image(name, parent, sprite, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, tint);
            img.preserveAspect = false;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-extra, -extra); rt.offsetMax = new Vector2(extra, extra);
            return rt;
        }

        private void Build(Transform root)
        {
            var black = AbyssTheme.Image("Base", root, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.07f, .02f, .03f, 1f));
            black.rectTransform.anchorMin = Vector2.zero; black.rectTransform.anchorMax = Vector2.one; black.rectTransform.sizeDelta = Vector2.zero;
            far = FullImage("Far layer", root, "menu_far", new Color(1f, 1f, 1f, .5f), 60f);
            near = FullImage("Near layer", root, "menu_bg", new Color(1f, 1f, 1f, .82f), 40f);
            heart = AbyssTheme.Image("Heart light", root, "orb_health", new Vector2(1f, 0f), new Vector2(-560, 420), new Vector2(760, 760), new Color(1f, .45f, .45f, .22f)).rectTransform;
            for (int i = 0; i < 34; i++)
            {
                var m = AbyssTheme.Image("Mote", root, "orb_energy", new Vector2(UnityEngine.Random.value, UnityEngine.Random.value), Vector2.zero,
                    Vector2.one * UnityEngine.Random.Range(5f, 13f), new Color(1f, .8f, .8f, UnityEngine.Random.Range(.15f, .45f))).rectTransform;
                motes.Add(m);
            }
            FullImage("Vignette", root, "vignette", Color.white);
            heroes = AbyssTheme.Image("Cero and Kael", root, "menu_heroes", new Vector2(1f, 0f), new Vector2(-600, 410), new Vector2(1120, 821)).rectTransform;
            AbyssTheme.Image("Logo", root, "menu_logo", new Vector2(0f, 1f), new Vector2(560, -165), new Vector2(900, 231));

            var column = AbyssTheme.Rect("Main column", root, new Vector2(0f, .5f), new Vector2(.5f, .5f), new Vector2(330, -110), new Vector2(460, 540));
            mainGroup = column.gameObject.AddComponent<CanvasGroup>();
            string[] labels = { "CONTINUAR", "NUEVA PARTIDA", "CARGAR PARTIDA", "OPCIONES", "CRÉDITOS", "SALIR" };
            Action[] actions = { Continue, () => OpenSlots(AbyssSlotMenu.SlotMode.NewGame), () => OpenSlots(AbyssSlotMenu.SlotMode.Load), OpenOptions, OpenCredits, Quit };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                var b = AbyssTheme.Button(labels[i], column, labels[i], new Vector2(420, 66), () => actions[index]());
                b.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, 220 - i * 84);
                b.gameObject.AddComponent<MenuSelectionReporter>().Selected = OnButtonSelected;
                buttons.Add(b);
            }
            continueButton = buttons[0];
            continueInfo = AbyssTheme.TextAt("Continue info", column, string.Empty, 19, false, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 180), new Vector2(460, 26), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
            continueInfo.rectTransform.anchoredPosition = new Vector2(0, 260);
            // Acto IV: the endings seen on this machine (global profile, independent of the slots)
            endingsLine = AbyssTheme.TextAt("Endings seen", column, EndingsProfile.Summary(), 18, true, new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(0, -266), new Vector2(520, 26), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
            marker = AbyssTheme.Image("Selection leaf", column, "icon_leaf", new Vector2(.5f, .5f), new Vector2(-250, 220), new Vector2(46, 46)).rectTransform;
            // testing aid: start at any act (test slot only). Kept for the Editor, development builds and the
            // -innerabyss-actselect switch; the delivery build does not show it
            if (ActSelectAvailable)
            {
                actSelectButton = AbyssTheme.Button("Act select (test)", root, "PROBAR UN ACTO", new Vector2(360, 56), OpenActSelect);
                var asRt = actSelectButton.GetComponent<RectTransform>();
                asRt.anchorMin = asRt.anchorMax = new Vector2(1f, 0f);
                asRt.anchoredPosition = new Vector2(-220, 52);
                AbyssTheme.TextAt("Act select note", root, "modo de pruebas · usa la ranura de pruebas", 15, false, new Vector2(1f, 0f), new Vector2(.5f, .5f),
                    new Vector2(-220, 16), new Vector2(380, 22), TextAlignmentOptions.Center, new Color(1f, 1f, 1f, .4f));
            }
            AbyssTheme.TextAt("Footer", root, "INNER ABYSS · Unity 6 · Arte de interfaz provisional", 16, false, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(30, 20), new Vector2(700, 24), TextAlignmentOptions.Left, new Color(1f, 1f, 1f, .35f));

            var fade = AbyssTheme.Image("Fader", root, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, Color.black);
            fade.rectTransform.anchorMin = Vector2.zero; fade.rectTransform.anchorMax = Vector2.one; fade.rectTransform.sizeDelta = Vector2.zero;
            fader = fade.gameObject.AddComponent<CanvasGroup>();
            fader.blocksRaycasts = false;
            fader.alpha = 1f;
            fader.DOFade(0f, 1.1f).SetUpdate(true).SetLink(gameObject);

            RefreshContinue();
            heroes.localScale = Vector3.one * .97f;
            heroes.DOScale(1f, 1.6f).SetEase(Ease.OutSine).SetUpdate(true).SetLink(gameObject);
            Select(continueButton.interactable ? continueButton.gameObject : buttons[1].gameObject);
        }

        private void RefreshContinue()
        {
            int slot = LatestSlot(out var summary);
            continueButton.interactable = slot >= 0;
            continueButton.GetComponentInChildren<TextMeshProUGUI>().color = slot >= 0 ? AbyssTheme.Ivory : new Color(1f, 1f, 1f, .3f);
            continueInfo.text = slot >= 0
                ? $"Ranura {slot + 1} · Acto {summary.act} · {Mathf.FloorToInt(summary.playTimeSeconds / 60f)} min · Mutágeno {summary.mutagen}"
                : "Aún no hay partidas guardadas.";
        }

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

        private void Update()
        {
            float t = Time.unscaledTime;
            Vector2 mouse = Vector2.zero;
            var m = UnityEngine.InputSystem.Mouse.current;
            if (m != null) mouse = new Vector2(m.position.ReadValue().x / Mathf.Max(1, Screen.width) - .5f, m.position.ReadValue().y / Mathf.Max(1, Screen.height) - .5f);
            far.anchoredPosition = new Vector2(Mathf.Sin(t * .05f) * 30f - mouse.x * 18f, Mathf.Sin(t * .07f) * 8f - mouse.y * 10f);
            near.anchoredPosition = new Vector2(Mathf.Sin(t * .04f + 1f) * 20f - mouse.x * 36f, -mouse.y * 18f);
            heroes.anchoredPosition = new Vector2(-600 - mouse.x * 14f, 410 + Mathf.Sin(t * .9f) * 4f);
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.4f)), 8f) + .6f * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.4f - .5f)), 8f);
            heart.localScale = Vector3.one * (1f + .05f * beat);
            var hi = heart.GetComponent<Image>();
            hi.color = new Color(1f, .45f, .45f, .18f + .12f * beat);
            for (int i = 0; i < motes.Count; i++)
            {
                var a = motes[i].anchorMin;
                a.y += Time.unscaledDeltaTime * (.012f + (i % 5) * .004f);
                a.x += Mathf.Sin(t * .5f + i) * .0003f;
                if (a.y > 1.05f) a = new Vector2(UnityEngine.Random.value, -.05f);
                motes[i].anchorMin = motes[i].anchorMax = a;
            }
            // back: Esc on the keyboard or B / circle on a gamepad closes the open panel (its own «VOLVER»)
            if (overlay != null && AbyssTheme.BackPressed() && AbyssTheme.InvokeBack(overlay)) return;
            if (overlay == null && EventSystem.current != null)
            {
                var selected = EventSystem.current.currentSelectedGameObject;
                if (selected == null && lastSelected != null) Select(lastSelected);
            }
        }

        private void OnButtonSelected(GameObject button)
        {
            lastSelected = button;
            var rt = button.GetComponent<RectTransform>();
            marker.DOKill();
            marker.DOAnchorPos(new Vector2(-250, rt.anchoredPosition.y), .18f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
            marker.DOPunchRotation(new Vector3(0, 0, 18f), .25f).SetUpdate(true).SetLink(gameObject);
        }

        private static void Select(GameObject go) => AbyssTheme.Select(go);

        private void SetMainInteractable(bool on)
        {
            mainGroup.interactable = on;
            mainGroup.blocksRaycasts = on;
            mainGroup.DOFade(on ? 1f : .25f, .2f).SetUpdate(true).SetLink(gameObject);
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
