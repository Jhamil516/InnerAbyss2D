using System.Collections.Generic;
using InnerAbyss2D.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Builds the themed UI for a gameplay scene (registered as the director's UI factory) and owns
    /// the overlay stack: pause (Esc), map (M), Mutagen trees, dialogue, death and results.
    /// </summary>
    public sealed class AbyssUiRoot : MonoBehaviour
    {
        public GameplayDirector2D Director { get; private set; }
        public AbyssHud Hud { get; private set; }
        public AbyssPauseMenu Pause { get; private set; }
        public AbyssMapScreen Map { get; private set; }
        public AbyssUpgradeScreen Upgrades { get; private set; }
        public AbyssDialogueBox Dialogue { get; private set; }
        public AbyssDeathScreen Death { get; private set; }
        public AbyssResultsScreen Results { get; private set; }
        public AbyssConfirmDialog Confirm { get; private set; }
        public AbyssEndingScreen Ending { get; private set; }
        public AbyssCinemaOverlay Cinema { get; private set; }

        private readonly List<AbyssScreen> stack = new List<AbyssScreen>();
        private InputAction pauseAction, mapAction;
        private float timeScaleBefore = 1f;
        private bool timePaused;
        /// <summary>A screen that stops time is open (pause, map, options).</summary>
        public bool TimePaused => timePaused;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Register() => GameplayDirector2D.UiFactory = Create;

        private static void Create(GameplayDirector2D director)
        {
            var canvas = AbyssTheme.CreateCanvas("[INNER ABYSS] UI", 50);
            var root = canvas.gameObject.AddComponent<AbyssUiRoot>();
            root.Director = director;
            root.Hud = AbyssHud.Create(director, canvas.transform);
            root.Cinema = root.AddScreen<AbyssCinemaOverlay>("Cinema", canvas.transform);   // under the dialogue: lines read on top of it
            root.Dialogue = root.AddScreen<AbyssDialogueBox>("Dialogue", canvas.transform);
            root.Pause = root.AddScreen<AbyssPauseMenu>("Pause", canvas.transform);
            root.Map = root.AddScreen<AbyssMapScreen>("Map", canvas.transform);
            root.Upgrades = root.AddScreen<AbyssUpgradeScreen>("Mutagen trees", canvas.transform);
            root.Death = root.AddScreen<AbyssDeathScreen>("Death", canvas.transform);
            root.Results = root.AddScreen<AbyssResultsScreen>("Results", canvas.transform);
            root.Confirm = root.AddScreen<AbyssConfirmDialog>("Confirm", canvas.transform);
            root.Ending = root.AddScreen<AbyssEndingScreen>("Ending", canvas.transform);
            root.BindDirector();
        }

        private T AddScreen<T>(string name, Transform parent) where T : AbyssScreen
        {
            var rt = AbyssTheme.Stretch(name, parent);
            var screen = rt.gameObject.AddComponent<T>();
            screen.Initialize(this);
            return screen;
        }

        private void BindDirector()
        {
            Director.DeathStarted += () => Death.Open();
            Director.ResultsRequested += body => Results.Show(body);
            Director.ConfirmRequested += (title, body, yes, no, done) => Confirm.Ask(title, body, yes, no, done);
            Director.DialogueRequested += (lines, done) => Dialogue.Play(lines, done);
            Director.UpgradeScreenRequested += allow => Upgrades.Show(allow);
            var actions = Director.Active != null ? Director.Active.GameplayActions : null;
            if (actions == null && Director.Cero != null) actions = Director.Cero.GameplayActions;
            if (actions == null) return;
            pauseAction = actions.FindAction("Gameplay/Pause", false);
            mapAction = actions.FindAction("Gameplay/Map", false);
            if (pauseAction != null) { pauseAction.performed += OnPause; pauseAction.Enable(); }
            if (mapAction != null) { mapAction.performed += OnMap; mapAction.Enable(); }
        }

        private void OnDestroy()
        {
            if (pauseAction != null) pauseAction.performed -= OnPause;
            if (mapAction != null) mapAction.performed -= OnMap;
            if (timePaused) Time.timeScale = 1f;
        }

        public AbyssScreen Top => stack.Count > 0 ? stack[stack.Count - 1] : null;

        private bool BlockedByFlow => Director == null || Director.IsDeathSequence || Death.IsOpen || Results.IsOpen;

        /// <summary>B / circle on a gamepad closes the screen on top, like Esc / Start (Esc already closes it through Pause).</summary>
        private void Update()
        {
            var top = Top;
            if (top == null || !top.ClosableByBack || !AbyssTheme.BackPressed(keyboard: false)) return;
            top.Close();
            Gameplay.Sfx2D.Play("ui.close");
        }

        private void OnPause(InputAction.CallbackContext context)
        {
            var top = Top;
            if (top != null)
            {
                if (top.ClosableByBack) { top.Close(); Gameplay.Sfx2D.Play("ui.close"); }
                return;
            }
            if (BlockedByFlow || Dialogue.IsOpen) return;
            Pause.Open();
            Gameplay.Sfx2D.Play("ui.open");
        }

        private void OnMap(InputAction.CallbackContext context)
        {
            if (Map.IsOpen) { Map.Close(); Gameplay.Sfx2D.Play("ui.close"); return; }
            if (Top != null || BlockedByFlow || Dialogue.IsOpen) return;
            Map.Open();
            Gameplay.Sfx2D.Play("ui.open");
        }

        internal void NotifyOpened(AbyssScreen screen)
        {
            stack.Remove(screen);
            stack.Add(screen);
            RefreshTimeAndLocks();
        }

        internal void NotifyClosed(AbyssScreen screen)
        {
            stack.Remove(screen);
            RefreshTimeAndLocks();
        }

        private void RefreshTimeAndLocks()
        {
            bool pause = false;
            foreach (var s in stack) pause |= s.PausesTime;
            if (pause && !timePaused)
            {
                timePaused = true;
                timeScaleBefore = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
                Director?.Lock("menu");
            }
            else if (!pause && timePaused)
            {
                timePaused = false;
                Time.timeScale = timeScaleBefore;
                Director?.Unlock("menu");
            }
        }
    }
}
