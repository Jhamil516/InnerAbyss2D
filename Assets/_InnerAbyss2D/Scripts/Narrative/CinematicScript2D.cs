using System.Collections;
using System.Collections.Generic;
using InnerAbyss2D.Characters;
using InnerAbyss2D.Core;
using InnerAbyss2D.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Acto IV · plays a short scripted scene from dialogue data: ordinary lines are read in the dialogue box (a line of Kael
    /// with a <c>mood</c> brings his expression as a close-up), and lines whose speaker starts with '#' are directions:
    ///   #pause  (text = seconds of silence)          #closeup (text = Resources path of an illustration; mood = left|right|memory)
    ///   #clear  (removes the close-up)                #surge   (the injection of Kael flares; the camera trembles)
    ///   #music  (text = 0..2)                          #anim    (text = "kael:clip" or "cero:clip", held; "kael:-" releases)
    ///   #shot   (text = illustration covering the screen) #seize  (text = "seconds[:pose]": the injection takes Kael's body)
    ///   #regain (Kael takes his body back)             #pulse   (the injection pulses from his chest)
    /// Holding Esc (or Start) for a moment skips the rest: the scene's state is still applied by its caller.
    /// </summary>
    public static class CinematicScript2D
    {
        public const string SkipHint = "Mantén Esc para omitir";
        public const float SkipHold = .8f;
        private static float held;

        /// <summary>True once the skip input has been held long enough (tests can force it with <see cref="ForceSkip"/>).</summary>
        public static bool SkipRequested { get; private set; }
        public static void ForceSkip() => SkipRequested = true;
        public static void ResetSkip() { SkipRequested = false; held = 0f; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ResetSkip();   // Enter Play Mode keeps statics (domain reload is off)

        /// <summary>Polls the skip input; call every frame while a skippable scene runs.</summary>
        public static bool PollSkip()
        {
            bool down = (Keyboard.current != null && (Keyboard.current.escapeKey.isPressed || Keyboard.current.enterKey.isPressed))
                        || (Gamepad.current != null && Gamepad.current.startButton.isPressed);
            held = down ? held + Time.unscaledDeltaTime : 0f;
            if (held >= SkipHold) SkipRequested = true;
            return SkipRequested;
        }

        public static Sprite Illustration(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            s.name = path;
            return s;
        }

        public static Sprite KaelExpression(string mood) => AbyssDialogueBox.MoodPortrait("Kael", mood);

        /// <summary>Waits <paramref name="seconds"/> unless the scene is skipped.</summary>
        public static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (PollSkip()) yield break;
                yield return null;
            }
        }

        public static IEnumerator Run(DialogueLine2D[] lines, float speed = 1f)
        {
            var director = GameplayDirector2D.Instance;
            var ui = Object.FindAnyObjectByType<AbyssUiRoot>();
            var cinema = ui != null ? ui.Cinema : null;
            if (director == null || lines == null) yield break;
            cinema?.Letterbox(true, SkipHint);
            var segment = new List<DialogueLine2D>();
            System.Action<DialogueLine2D> onLine = line =>
            {
                if (cinema == null || line == null || string.IsNullOrEmpty(line.mood)) return;
                if (line.speaker != null && line.speaker.StartsWith("Kael"))
                {
                    var face = KaelExpression(line.mood);
                    if (face != null) cinema.CloseUp(face, AbyssCinemaOverlay.Side.Right, 760f, false, 5f);
                }
            };
            if (ui != null) ui.Dialogue.LineShown += onLine;
            try
            {
                for (int i = 0; i <= lines.Length; i++)
                {
                    if (SkipRequested) break;
                    var l = i < lines.Length ? lines[i] : null;
                    bool direction = l != null && !string.IsNullOrEmpty(l.speaker) && l.speaker.StartsWith("#");
                    if (l != null && !direction) { segment.Add(l); continue; }
                    if (segment.Count > 0)
                    {
                        bool done = false;
                        director.PlayDialogue(segment.ToArray(), () => done = true);
                        while (!done)
                        {
                            if (PollSkip()) { while (ui != null && ui.Dialogue.IsOpen) { ui.Dialogue.Skip(); yield return null; } break; }
                            yield return null;
                        }
                        segment.Clear();
                    }
                    if (l == null || SkipRequested) continue;
                    switch (l.speaker)
                    {
                        case "#pause":
                            float.TryParse(l.text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sec);
                            yield return Wait(Mathf.Max(.2f, sec) / Mathf.Max(.1f, speed));
                            break;
                        case "#closeup":
                            var art = l.text != null && l.text.StartsWith("expr:") ? KaelExpression(l.text.Substring(5)) : Illustration(l.text);
                            var side = l.mood == "left" ? AbyssCinemaOverlay.Side.Left : l.mood == "right" ? AbyssCinemaOverlay.Side.Right : AbyssCinemaOverlay.Side.Center;
                            cinema?.CloseUp(art, side, l.mood == "memory" ? 620f : 760f, l.mood == "memory", 6f);
                            break;
                        case "#clear":
                            cinema?.Clear();
                            break;
                        case "#shot":
                            cinema?.CloseUp(Illustration(l.text), AbyssCinemaOverlay.Side.Center, 1120f, false, 7f);
                            break;
                        case "#seize":
                            if (director.Kael != null)
                            {
                                var sp = (l.text ?? "3").Split(':');
                                float.TryParse(sp[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float secs);
                                KaelInjection2D.Ensure(director.Kael)?.Seize(Mathf.Max(.5f, secs), sp.Length > 1 ? sp[1] : "resist_arm");
                            }
                            break;
                        case "#regain":
                            if (director.Kael != null) KaelInjection2D.Ensure(director.Kael)?.Regain();
                            break;
                        case "#pulse":
                            if (director.Kael != null) KaelInjection2D.Ensure(director.Kael)?.ChestPulse();
                            break;
                        case "#surge":
                            if (director.Kael != null) KaelInjection2D.Ensure(director.Kael)?.Surge();
                            BossCamera2D.Shake(.16f, .7f);
                            break;
                        case "#music":
                            int.TryParse(l.text, out int level);
                            BossAudio2D.SetCombatMusic(level);
                            break;
                        case "#anim":
                            var parts = (l.text ?? string.Empty).Split(':');
                            if (parts.Length == 2)
                            {
                                var who = parts[0] == "kael" ? director.Kael : director.Cero;
                                var anim = who != null ? who.GetComponent<CutoutAnimator2D>() : null;
                                if (anim != null) { if (parts[1] == "-") anim.Release(.25f); else anim.Hold(parts[1], .2f); }
                            }
                            break;
                    }
                }
            }
            finally
            {
                if (ui != null) ui.Dialogue.LineShown -= onLine;
                cinema?.End();
            }
        }
    }
}
