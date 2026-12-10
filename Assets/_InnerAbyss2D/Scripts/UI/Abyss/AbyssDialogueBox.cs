using System;
using DG.Tweening;
using InnerAbyss2D.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Brief dialogue box with speaker portrait and typewriter text. Advance with E, Space, J,
    /// Enter or click. Movement and switching are locked by the director while it is open.
    /// </summary>
    public sealed class AbyssDialogueBox : AbyssScreen
    {
        public override bool PausesTime => false;
        public override bool ClosableByBack => false;

        private Image portrait, frame;
        /// <summary>The portrait on screen for the current line (null when the speaker has none).</summary>
        public Sprite CurrentPortrait => portrait != null && portrait.gameObject.activeSelf ? portrait.sprite : null;
        public string CurrentSpeaker => speaker != null ? speaker.text : string.Empty;
        private TextMeshProUGUI speaker, body, hint;
        private DialogueLine2D[] lines;
        private Action onComplete;
        private int index;
        private float openedAt;
        private Tween typing;

        protected override void Build()
        {
            var box = AbyssTheme.Rect("Box", transform, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0, 40), new Vector2(1500, 260));
            AbyssTheme.Panel("Panel", box);
            portrait = AbyssTheme.Image("Portrait", box, "portrait_cero", new Vector2(0f, .5f), new Vector2(150, 0), new Vector2(190, 190));
            frame = AbyssTheme.Image("Frame", box, "frame_portrait_cero", new Vector2(0f, .5f), new Vector2(150, 0), new Vector2(226, 226));
            speaker = AbyssTheme.TextAt("Speaker", box, "CERO", 34, true, new Vector2(0f, 1f), new Vector2(0f, .5f), new Vector2(290, -52), new Vector2(900, 44));
            AbyssTheme.Image("Vine", box, "divider", new Vector2(0f, 1f), new Vector2(480, -82), new Vector2(380, 22), new Color(1, 1, 1, .7f));
            body = AbyssTheme.TextAt("Body", box, string.Empty, 30, false, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(290, -100), new Vector2(1150, 130));
            hint = AbyssTheme.TextAt("Hint", box, "E · continuar", 20, true, new Vector2(1f, 0f), new Vector2(1f, .5f), new Vector2(-50, 30), new Vector2(300, 30), TextAlignmentOptions.Right, AbyssTheme.IvoryDim);
        }

        public void Play(DialogueLine2D[] dialogueLines, Action done)
        {
            lines = dialogueLines;
            onComplete = done;
            index = 0;
            openedAt = Time.unscaledTime;
            Open();
            ShowLine();
        }

        /// <summary>Raised when a line appears (cinematic scenes bring the speaker's expression with it).</summary>
        public event Action<InnerAbyss2D.Gameplay.DialogueLine2D> LineShown;

        private void ShowLine()
        {
            var line = lines[index];
            LineShown?.Invoke(line);
            // the inhabitants: the expression of the line (npc_cast.json) drives both the portrait and the body in the world
            string npcMood = NpcCast2D.MoodOf(line, out string gesture);
            NpcSpeaker2D.CueLine(line, npcMood, gesture);
            string who = string.IsNullOrEmpty(line.speaker) ? string.Empty : line.speaker;
            speaker.text = who.ToUpperInvariant();
            bool kael = who.StartsWith("Kael", StringComparison.OrdinalIgnoreCase);
            bool cero = who.StartsWith("Cero", StringComparison.OrdinalIgnoreCase);
            // protagonists use their UI portraits; NPCs a head-and-shoulders cut of their illustrated art
            // (Resources/Npcs/<Name>/portrait.png). A speaker without a portrait shows no empty frame.
            // Kael keeps his usual portrait: the painted expression sheet is of another style (removed 2026-12-10)
            Sprite face = kael ? AbyssTheme.Sprite("portrait_kael") : cero ? AbyssTheme.Sprite("portrait_cero") : NpcFace(who, npcMood);
            portrait.gameObject.SetActive(face != null);
            frame.gameObject.SetActive(face != null);
            if (face != null)
            {
                portrait.sprite = face;
                portrait.preserveAspect = true;
                frame.sprite = AbyssTheme.Sprite(cero ? "frame_portrait_cero" : "frame_portrait_kael");
            }
            speaker.color = kael ? AbyssTheme.KaelAccent : cero ? AbyssTheme.CeroAccent : AbyssTheme.Ivory;
            body.text = line.text;
            body.fontSize = 30f * AccessibilitySettings.TextScale;
            body.maxVisibleCharacters = 0;
            typing?.Kill();
            int total = line.text.Length;
            typing = DOTween.To(() => body.maxVisibleCharacters, v => body.maxVisibleCharacters = v, total, Mathf.Clamp(total * .022f, .2f, 2.5f))
                .SetEase(Ease.Linear).SetUpdate(true);
            hint.text = index < lines.Length - 1 ? "E · continuar" : "E · cerrar";
        }

        private static readonly System.Collections.Generic.Dictionary<string, Sprite> npcPortraits =
            new System.Collections.Generic.Dictionary<string, Sprite>();

        private static readonly System.Collections.Generic.Dictionary<string, Sprite> moodPortraits = new System.Collections.Generic.Dictionary<string, Sprite>();

        /// <summary>An expression of a protagonist (Acto IV: the sheet of Kael), or null when there is none for that mood.</summary>
        public static Sprite MoodPortrait(string character, string mood)
        {
            if (string.IsNullOrEmpty(mood)) return null;
            string key = character + "/" + mood;
            if (moodPortraits.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>("Characters/" + character + "/expressions/" + mood);
            if (tex == null) return null;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            sprite.name = key;
            moodPortraits[key] = sprite;
            return sprite;
        }

        /// <summary>
        /// The face of an inhabitant for one line: the expression of a villager (Resources/Npcs/&lt;Name&gt;/expressions/&lt;mood&gt;,
        /// Codex's portraits), the portrait of a city inhabitant's role (Resources/Npcs/Rig/City/portraits), or its single portrait.
        /// </summary>
        public static Sprite NpcFace(string speakerName, string mood)
        {
            if (string.IsNullOrEmpty(speakerName)) return null;
            string who = speakerName.Trim();
            if (!string.IsNullOrEmpty(mood) && LoadPortrait("Npcs/" + who + "/expressions/" + mood) is Sprite expression) return expression;
            if (NpcSpeaker2D.RolePortraitOf(who) is string role && LoadPortrait(NpcRig2D.ArtPath + "City/portraits/" + role) is Sprite rolePortrait)
                return rolePortrait;
            return NpcPortrait(who);
        }

        private static Sprite LoadPortrait(string path)
        {
            if (moodPortraits.TryGetValue(path, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f);
            sprite.name = path;
            moodPortraits[path] = sprite;
            return sprite;
        }

        /// <summary>Portrait of a village NPC by speaker name (null when the speaker has none).</summary>
        public static Sprite NpcPortrait(string speakerName)
        {
            if (string.IsNullOrEmpty(speakerName)) return null;
            string key = speakerName.Trim();
            if (npcPortraits.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = Resources.Load<Texture2D>("Npcs/" + key + "/portrait");
            // an inhabitant without a folder of its own: the portrait of the art it is drawn with (Citizen, Healer…)
            if (tex == null && InnerAbyss2D.Gameplay.NpcSpeaker2D.ArtFolderOf(key) is string folder)
                tex = Resources.Load<Texture2D>("Npcs/" + folder + "/portrait");
            Sprite sprite = tex != null ? Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, .5f), 100f) : null;
            if (sprite != null) sprite.name = key + " portrait";
            if (sprite != null) npcPortraits[key] = sprite;   // never cache a miss: the speaker registry fills on level load
            return sprite;
        }

        /// <summary>Ends the whole conversation immediately (skip / automated tests).</summary>
        public void Skip()
        {
            if (!IsOpen) return;
            typing?.Kill();
            Close();
            var done = onComplete;
            onComplete = null;
            done?.Invoke();
        }

        private void Update()
        {
            if (!IsOpen || Time.unscaledTime - openedAt < .2f) return;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            bool advance = (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame ||
                                                 keyboard.jKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                           || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                           || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (!advance) return;
            if (typing != null && typing.IsActive() && typing.IsPlaying())
            {
                typing.Complete();
                return;
            }
            index++;
            if (index < lines.Length)
            {
                ShowLine();
                return;
            }
            Close();
            var done = onComplete;
            onComplete = null;
            done?.Invoke();
        }
    }
}
