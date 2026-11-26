using System;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [Serializable]
    public sealed class DialogueLine2D
    {
        public string speaker;
        public string text;
        /// <summary>Optional emotion of the line (Kael: Resources/Characters/Kael/expressions/&lt;mood&gt;): the portrait follows it.</summary>
        public string mood;
    }

    /// <summary>
    /// Plays a short in-world conversation once when the active protagonist enters the area.
    /// Character switching and movement are locked while it plays (cinematic rule).
    /// The flag is persisted so it does not repeat after loading.
    /// </summary>
    public sealed class DialogueTrigger2D : MonoBehaviour
    {
        public string FlagId { get; private set; }
        /// <summary>Story flag that must exist before this conversation can play (e.g. a return visit).</summary>
        public string RequiresFlag { get; set; }
        /// <summary>Flag granted when the conversation ends (abilities shared by both, milestones).</summary>
        public string GrantFlag { get; set; }
        public string CompleteMessage { get; set; }
        public bool Autosave { get; set; }
        private DialogueLine2D[] lines;
        private string unlockPowerOnComplete;
        private bool playing;

        public static DialogueTrigger2D Create(string flagId, Rect area, DialogueLine2D[] lines, string unlockPower = null)
        {
            if (GameSession.HasFlag(flagId)) return null;
            var go = new GameObject($"Dialogue [{flagId}]");
            go.transform.position = area.center;
            var trigger = go.AddComponent<DialogueTrigger2D>();
            trigger.FlagId = flagId;
            trigger.lines = lines;
            trigger.unlockPowerOnComplete = unlockPower;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = area.size;
            return trigger;
        }

        private void OnTriggerEnter2D(Collider2D other) => TryPlay(other);

        // a conversation gated by a flag may become available while the protagonist already stands inside
        private void OnTriggerStay2D(Collider2D other) { if (!string.IsNullOrEmpty(RequiresFlag)) TryPlay(other); }

        private void TryPlay(Collider2D other)
        {
            var director = GameplayDirector2D.Instance;
            if (playing || director == null || director.IsDeathSequence || !director.IsActiveProtagonist(other)) return;
            if (GameSession.HasFlag(FlagId)) return;
            if (!string.IsNullOrEmpty(RequiresFlag) && !GameSession.HasFlag(RequiresFlag)) return;
            playing = true;
            director.PlayDialogue(lines, () =>
            {
                GameSession.SetFlag(FlagId);
                if (!string.IsNullOrEmpty(unlockPowerOnComplete)) GameSession.UnlockPower(unlockPowerOnComplete);
                if (!string.IsNullOrEmpty(GrantFlag)) GameSession.SetFlag(GrantFlag);
                if (!string.IsNullOrEmpty(CompleteMessage)) director.ShowMessage(CompleteMessage, 4.5f);
                if (Autosave) GameSession.Save(FlagId);
                Destroy(gameObject);
            });
        }
    }
}
