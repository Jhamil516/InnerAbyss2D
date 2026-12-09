using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using InnerAbyss2D.Core;
using InnerAbyss2D.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace InnerAbyss2D.Tests
{
    /// <summary>
    /// Main menu «Ante la cavidad» (2026-12-09): the six actions, gamepad navigation and back, the real save and
    /// endings data, text that fits, an undistorted backdrop at 16:9 and 16:10, label contrast measured on the
    /// rendered frame, and Game View captures (INNER_ABYSS_CAPTURE_DIR) at 1920x1080, 1280x720 and 1920x1200.
    /// Report lines "[MENU]" also go to Logs/InnerAbyss_MainMenuCavern.txt.
    /// </summary>
    public sealed class InnerAbyssMainMenuCavernTests
    {
        private static readonly string[] Labels = { "CONTINUAR", "NUEVA PARTIDA", "CARGAR PARTIDA", "OPCIONES", "CRÉDITOS", "SALIR" };
        private static readonly Vector2Int[] Resolutions = { new Vector2Int(1920, 1080), new Vector2Int(1280, 720), new Vector2Int(1920, 1200) };
        private const string LogFile = "Logs/InnerAbyss_MainMenuCavern.txt";

        private static string CaptureDir
        {
            get
            {
                var env = System.Environment.GetEnvironmentVariable("INNER_ABYSS_CAPTURE_DIR");
                if (!string.IsNullOrEmpty(env)) return env;
                const string file = "Library/InnerAbyss_CaptureDir.txt";
                return File.Exists(file) ? File.ReadAllText(file).Trim() : null;
            }
        }

        private static void Log(string line)
        {
            Debug.Log("[MENU] " + line);
            File.AppendAllText(LogFile, line + "\n");
        }

        private static GameObject Selected => EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        private static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        private static IEnumerator Press(Gamepad pad, GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
            InputSystem.Update();
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            InputSystem.Update();
            yield return null;
            yield return null;
            yield return Wait(.25f);   // the focus membrane eases in
        }

        private static IEnumerator OpenMenu()
        {
            var load = SceneManager.LoadSceneAsync("SC_MainMenu");
            while (!load.isDone) yield return null;
            AbyssMainMenu menu = null;
            for (float end = Time.realtimeSinceStartup + 10f; Time.realtimeSinceStartup < end && menu == null;)
            {
                menu = Object.FindAnyObjectByType<AbyssMainMenu>();
                yield return null;
            }
            Assert.NotNull(menu, "the main menu");
            yield return Wait(1.4f);   // the fade in
        }

        private static float MembraneAlpha(string label) =>
            GameObject.Find(label).transform.Find("Focus membrane").GetComponent<Image>().color.a;

        private static string Text(string name) => GameObject.Find(name).GetComponent<TextMeshProUGUI>().text;

        // ───────────────────────── capture at a resolution ─────────────────────────

        private sealed class Shot
        {
            public Camera Cam;
            public RenderTexture Target;
            public Canvas[] Canvases;
            public RenderMode[] Modes;
            public Camera[] Cams;
        }

        /// <summary>Draws the overlay canvases through a camera of the given size (as the Game View would).</summary>
        private static IEnumerator Begin(Shot shot, Vector2Int size)
        {
            var go = new GameObject("[test] menu capture camera");
            shot.Cam = go.AddComponent<Camera>();
            shot.Cam.orthographic = true;
            shot.Cam.clearFlags = CameraClearFlags.SolidColor;
            shot.Cam.backgroundColor = Color.black;
            shot.Cam.cullingMask = ~0;
            shot.Target = new RenderTexture(size.x, size.y, 24);
            shot.Cam.targetTexture = shot.Target;
            shot.Canvases = Object.FindObjectsByType<Canvas>();
            shot.Modes = new RenderMode[shot.Canvases.Length];
            shot.Cams = new Camera[shot.Canvases.Length];
            for (int i = 0; i < shot.Canvases.Length; i++)
            {
                var c = shot.Canvases[i];
                shot.Modes[i] = c.renderMode; shot.Cams[i] = c.worldCamera;
                if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay && c.enabled)
                { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = shot.Cam; c.planeDistance = 1f; }
            }
            yield return null;   // the canvas scaler and the menu's plate fit follow the new size
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        private static Texture2D Grab(Shot shot)
        {
            Canvas.ForceUpdateCanvases();
            shot.Cam.Render();
            RenderTexture.active = shot.Target;
            var tex = new Texture2D(shot.Target.width, shot.Target.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, shot.Target.width, shot.Target.height), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            return tex;
        }

        private static void Save(Texture2D tex, string name)
        {
            string dir = CaptureDir;
            if (string.IsNullOrEmpty(dir)) return;
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        }

        private static void End(Shot shot)
        {
            for (int i = 0; i < shot.Canvases.Length; i++)
            {
                if (shot.Canvases[i] == null) continue;
                shot.Canvases[i].renderMode = shot.Modes[i]; shot.Canvases[i].worldCamera = shot.Cams[i];
            }
            shot.Cam.targetTexture = null;
            Object.Destroy(shot.Cam.gameObject);
            shot.Target.Release();
            Object.Destroy(shot.Target);
        }

        private static IEnumerator CaptureAt(string name, Vector2Int size)
        {
            var shot = new Shot();
            yield return Begin(shot, size);
            var tex = Grab(shot);
            Save(tex, name);
            Object.Destroy(tex);
            End(shot);
        }

        private static Rect PixelRect(RectTransform rt, Camera cam)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            Vector2 a = cam.WorldToScreenPoint(corners[0]), b = cam.WorldToScreenPoint(corners[2]);
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private static float Luminance(Color c)
        {
            float L(float v) => v <= .03928f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
            return .2126f * L(c.r) + .7152f * L(c.g) + .0722f * L(c.b);
        }

        /// <summary>WCAG contrast of each label against the frame behind it (labels hidden, the 90th-percentile
        /// brightest background pixel, so a bright vein behind a letter counts).</summary>
        private static IEnumerator MeasureContrast(Vector2Int size, List<float> ratios)
        {
            var shot = new Shot();
            yield return Begin(shot, size);
            var labels = new List<TextMeshProUGUI>();
            foreach (var l in Labels) labels.Add(GameObject.Find(l).GetComponentInChildren<TextMeshProUGUI>());
            var colors = new List<Color>();
            foreach (var l in labels) { colors.Add(l.color); l.enabled = false; }
            var tex = Grab(shot);
            for (int i = 0; i < labels.Count; i++)
            {
                labels[i].enabled = true;
                if (!labels[i].GetComponentInParent<Button>().interactable) continue;
                var r = PixelRect(labels[i].rectTransform, shot.Cam);
                var lum = new List<float>();
                for (int y = Mathf.Max(0, (int)r.yMin); y < Mathf.Min(tex.height, (int)r.yMax); y += 2)
                for (int x = Mathf.Max(0, (int)r.xMin); x < Mathf.Min(tex.width, (int)r.xMax); x += 2)
                    lum.Add(Luminance(tex.GetPixel(x, y)));
                lum.Sort();
                float bg = lum[(int)(lum.Count * .9f)];
                float ratio = (Luminance(colors[i]) + .05f) / (bg + .05f);
                ratios.Add(ratio);
                Log($"contrast {size.x}x{size.y} {Labels[i]}: {ratio:0.0}:1 (background L90 {bg:0.000})");
            }
            Object.Destroy(tex);
            End(shot);
        }

        /// <summary>No label of the menu is cut: nothing overflows its box (auto-sized texts included).</summary>
        private static void AssertTextsFit(string where)
        {
            var menu = Object.FindAnyObjectByType<AbyssMainMenu>();
            foreach (var t in menu.GetComponentsInChildren<TextMeshProUGUI>())
            {
                if (!t.isActiveAndEnabled || string.IsNullOrEmpty(t.text)) continue;
                t.ForceMeshUpdate();
                float width = t.rectTransform.rect.width;
                Assert.IsFalse(t.isTextOverflowing, $"{where}: «{t.text}» overflows");
                Assert.LessOrEqual(t.textBounds.size.x, width + 1f, $"{where}: «{t.text}» is wider ({t.textBounds.size.x:0}) than its box ({width:0})");
            }
        }

        /// <summary>The plate keeps 16:9 (uniform scale) and covers the whole canvas.</summary>
        private static void AssertPlateCovers(string where)
        {
            var menu = Object.FindAnyObjectByType<AbyssMainMenu>();
            var scene = (RectTransform)menu.transform.Find("Cavern scene");
            var canvas = (RectTransform)menu.transform;
            Assert.AreEqual(scene.localScale.x, scene.localScale.y, 1e-4f, where + ": uniform scale, no stretching");
            var bg = scene.Find("Cavern").GetComponent<Image>();
            float spriteAspect = bg.sprite.rect.width / bg.sprite.rect.height, rectAspect = bg.rectTransform.rect.width / bg.rectTransform.rect.height;
            Assert.AreEqual(spriteAspect, rectAspect, .01f, where + ": backdrop drawn at its own aspect");
            Vector2 covered = scene.rect.size * scene.localScale.x;
            Assert.GreaterOrEqual(covered.x + 1f, canvas.rect.width + 2f * Mathf.Abs(scene.anchoredPosition.x), where + ": covers the width");
            Assert.GreaterOrEqual(covered.y + 1f, canvas.rect.height + 2f * Mathf.Abs(scene.anchoredPosition.y), where + ": covers the height");
            Log($"{where}: canvas {canvas.rect.width:0}x{canvas.rect.height:0}, plate scale {scene.localScale.x:0.000}");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Cavern_EmptyMenu_NavigationLayoutAndCaptures()
        {
            File.WriteAllText(LogFile, "");
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssMenuCavern_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            yield return OpenMenu();
            var actSelect = GameObject.Find("Act select (test)");

            // the six actions keep their exact names; no save: Continue is off and the focus starts on New Game
            foreach (var l in Labels) Assert.NotNull(GameObject.Find(l), l);
            Assert.IsFalse(GameObject.Find("CONTINUAR").GetComponent<Button>().interactable, "no save: Continue is off");
            Assert.AreEqual("NUEVA PARTIDA", Selected != null ? Selected.name : null, "the focus starts on New Game");
            Assert.AreEqual("SIN PARTIDA GUARDADA", Text("Continue info"));
            Assert.AreEqual("FINALES VISTOS  0 / 2", Text("Endings seen"));
            Assert.Greater(MembraneAlpha("NUEVA PARTIDA"), .95f, "the focused action shows its membrane");
            Assert.Less(MembraneAlpha("OPCIONES"), .05f, "the others do not");
            Assert.Less(MembraneAlpha("CONTINUAR"), .05f, "the disabled Continue never takes the focus");

            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return Press(pad, GamepadButton.DpadUp);
                Assert.AreEqual("NUEVA PARTIDA", Selected.name, "up from New Game does not land on the disabled Continue");
                string[] down = { "CARGAR PARTIDA", "OPCIONES", "CRÉDITOS", "SALIR" };
                foreach (var expected in down)
                {
                    yield return Press(pad, GamepadButton.DpadDown);
                    Assert.AreEqual(expected, Selected.name, "d-pad down");
                    Assert.Greater(MembraneAlpha(expected), .95f, "the membrane follows the focus to " + expected);
                }
                yield return Press(pad, GamepadButton.DpadUp);
                yield return Press(pad, GamepadButton.DpadUp);
                Assert.AreEqual("OPCIONES", Selected.name, "d-pad up");

                // panels: A opens, B closes and the focus returns to the action
                yield return Press(pad, GamepadButton.South);
                yield return Wait(.4f);
                Assert.NotNull(GameObject.Find("Options overlay"), "A on OPCIONES opens the options");
                if (actSelect != null) actSelect.SetActive(false);   // the testing aid is not part of the player's menu
                yield return CaptureAt("menu_04_opciones_1920x1080", Resolutions[0]);
                if (actSelect != null) actSelect.SetActive(true);
                yield return Press(pad, GamepadButton.East);
                yield return Wait(.3f);
                Assert.IsNull(GameObject.Find("Options overlay"), "B closes them");
                Assert.AreEqual("OPCIONES", Selected.name, "the focus is back on OPCIONES");

                yield return Press(pad, GamepadButton.DpadDown);
                yield return Press(pad, GamepadButton.South);
                yield return Wait(.4f);
                Assert.NotNull(GameObject.Find("Credits overlay"), "A on CRÉDITOS opens the credits");
                if (actSelect != null) actSelect.SetActive(false);
                yield return CaptureAt("menu_05_creditos_1920x1080", Resolutions[0]);
                if (actSelect != null) actSelect.SetActive(true);
                yield return Press(pad, GamepadButton.East);
                yield return Wait(.3f);
                Assert.IsNull(GameObject.Find("Credits overlay"), "B closes the credits");
                Assert.AreEqual("CRÉDITOS", Selected.name);
            }
            finally { InputSystem.RemoveDevice(pad); }

            // keyboard: the same Navigate action of the UI input module (virtual keys need Game View focus in the Editor)
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                var before = Selected;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
                InputSystem.Update();
                yield return null; yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                yield return Wait(.2f);
                Log($"keyboard ↑ from {before.name}: now {(Selected != null ? Selected.name : "none")} (virtual keyboard events reach the UI only with Game View focus)");
            }
            finally { InputSystem.RemoveDevice(keyboard); }

            EventSystem.current.SetSelectedGameObject(GameObject.Find("NUEVA PARTIDA"));
            yield return Wait(.4f);
            if (actSelect != null) actSelect.SetActive(false);
            foreach (var r in Resolutions)
            {
                yield return CaptureAt($"menu_01_sin_partida_{r.x}x{r.y}", r);
                var shot = new Shot();
                yield return Begin(shot, r);
                AssertTextsFit($"empty {r.x}x{r.y}");
                AssertPlateCovers($"empty {r.x}x{r.y}");
                End(shot);
            }
            var ratios = new List<float>();
            yield return MeasureContrast(Resolutions[0], ratios);
            foreach (var ratio in ratios) Assert.GreaterOrEqual(ratio, 4.5f, "every live action reads at WCAG AA (4.5:1) on the rendered frame");
            if (actSelect != null) actSelect.SetActive(true);
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Cavern_WithSave_ReadsTheSaveEndingsFocusAndCaptures()
        {
            SaveSystem.RootOverride = Path.Combine(Path.GetTempPath(), "InnerAbyssMenuCavernSave_" + System.Guid.NewGuid().ToString("N"));
            yield return new EnterPlayMode();
            // a real save in slot 1: Act II, 2 h 14 min, 8 mutagen; and the Cero ending seen on this machine
            GameSession.StartNew(0);
            GameSession.Data.act = 2;
            GameSession.Data.playTimeSeconds = 2 * 3600 + 14 * 60 + 20;
            GameSession.Data.mutagen = 8;
            Assert.IsTrue(GameSession.Save("test.menu"));
            Assert.IsTrue(EndingsProfile.Unlock(EndingsProfile.Cero));
            yield return OpenMenu();
            var actSelect = GameObject.Find("Act select (test)");

            Assert.IsTrue(GameObject.Find("CONTINUAR").GetComponent<Button>().interactable, "a save: Continue is on");
            Assert.AreEqual("CONTINUAR", Selected != null ? Selected.name : null, "the focus starts on Continue");
            Assert.AreEqual("RANURA 01  ·  ACTO II  ·  02:14", Text("Continue info"), "slot, act and play time of the real save");
            Assert.AreEqual("MUTÁGENO 08", Text("Save detail"));
            Assert.AreEqual("FINALES VISTOS  1 / 2", Text("Endings seen"));
            Assert.AreEqual("LA CREACIÓN", Text("Endings names"));
            Log("save line: " + Text("Continue info") + " | " + Text("Save detail") + " | " + Text("Endings seen") + " | " + Text("Endings names"));

            if (actSelect != null) actSelect.SetActive(false);
            foreach (var r in Resolutions)
            {
                yield return CaptureAt($"menu_02_con_partida_{r.x}x{r.y}", r);
                var shot = new Shot();
                yield return Begin(shot, r);
                AssertTextsFit($"save {r.x}x{r.y}");
                AssertPlateCovers($"save {r.x}x{r.y}");
                End(shot);
            }
            var ratios = new List<float>();
            yield return MeasureContrast(Resolutions[0], ratios);
            foreach (var ratio in ratios) Assert.GreaterOrEqual(ratio, 4.5f, "every action reads at WCAG AA (4.5:1) on the rendered frame");

            // the focus on other actions
            var pad = InputSystem.AddDevice<Gamepad>();
            try
            {
                yield return Press(pad, GamepadButton.DpadDown);
                Assert.AreEqual("NUEVA PARTIDA", Selected.name);
                yield return Press(pad, GamepadButton.DpadDown);
                Assert.AreEqual("CARGAR PARTIDA", Selected.name);
                yield return CaptureAt("menu_03_foco_cargar_partida_1920x1080", Resolutions[0]);
                yield return Press(pad, GamepadButton.DpadDown);
                yield return Press(pad, GamepadButton.DpadDown);
                yield return Press(pad, GamepadButton.DpadDown);
                Assert.AreEqual("SALIR", Selected.name);
                yield return CaptureAt("menu_03_foco_salir_1920x1080", Resolutions[0]);
                for (int i = 0; i < 3; i++) yield return Press(pad, GamepadButton.DpadUp);
                Assert.AreEqual("CARGAR PARTIDA", Selected.name);

                // the slot selector over the new menu, and back
                yield return Press(pad, GamepadButton.South);
                yield return Wait(.5f);
                Assert.NotNull(GameObject.Find("[INNER ABYSS] Save slots"), "A on CARGAR PARTIDA opens the slots");
                yield return CaptureAt("menu_06_cargar_partida_1920x1080", Resolutions[0]);
                yield return Press(pad, GamepadButton.East);
                yield return Wait(.5f);
                Assert.IsNull(GameObject.Find("[INNER ABYSS] Save slots"), "B closes the slots");
                Assert.AreEqual("CARGAR PARTIDA", Selected != null ? Selected.name : null, "the focus is back on CARGAR PARTIDA");
            }
            finally { InputSystem.RemoveDevice(pad); }
            if (actSelect != null) actSelect.SetActive(true);
            yield return CaptureAt("menu_07_editor_con_probar_un_acto_1920x1080", Resolutions[0]);
            yield return new ExitPlayMode();
        }
    }
}
