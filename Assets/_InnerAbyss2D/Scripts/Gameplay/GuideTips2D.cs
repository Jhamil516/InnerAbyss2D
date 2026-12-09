using System;
using InnerAbyss2D.Core;
using InnerAbyss2D.UI;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// First-time tips («CONSEJO»): the first time a mechanic matters (the first minutes, the first checkpoint, the
    /// first sanctuary, the first Mutagen, a second power, a fallen companion…) one short line explains it and points
    /// to Pausa · GUÍA. Each tip is shown once per game (GameSaveData.tipsSeen, not a story flag), never over another
    /// message, a scene, a dialogue or a fight with a boss, and never two within <see cref="Spacing"/> seconds.
    /// </summary>
    public sealed class GuideTips2D : MonoBehaviour
    {
        public const float Spacing = 20f;

        /// <summary>A tip: its id, when it applies, and its line.</summary>
        public sealed class Tip
        {
            public string Id;
            public Func<GameplayDirector2D, bool> When;
            public string Text;
        }

        public static readonly Tip[] Tips =
        {
            new Tip { Id = "guide", When = d => FreeSeconds > 8f,
                Text = "CONSEJO  ·  En la pausa (Esc / Start), «GUÍA» explica qué hacer ahora y cómo funciona cada mecánica." },
            new Tip { Id = "arrow", When = d => FreeSeconds > 45f,
                Text = "CONSEJO  ·  ¿Perdido? Quédate quieto un momento: la flecha dorada señala el camino. El mapa (M / Select) muestra el objetivo." },
            new Tip { Id = "checkpoint", When = d => GameSession.RetryCheckpoint.valid,
                Text = "CONSEJO  ·  Pulso de control: si caes, los dos volvéis aquí. Los santuarios, además, curan y guardan la partida." },
            new Tip { Id = "pair", When = d => GameSession.HasFlag(SisterSwordCeremony2D.MeetingFlag) && d.Companion != null,
                Text = "CONSEJO  ·  Tab / RB cambia de protagonista. Cada uno tiene su vida, su energía, su defensa y sus poderes." },
            new Tip { Id = "mutagen", When = d => GameSession.Data != null && GameSession.Data.mutagen > 0,
                Text = "CONSEJO  ·  El mutágeno se gasta en un santuario en las mejoras de Cero y de Kael (consúltalas en Pausa · Mejoras)." },
            new Tip { Id = "sanctuary", When = d => GameSession.Data != null && GameSession.Data.hasRespawn,
                Text = "CONSEJO  ·  Santuario: E / B para descansar, guardar y comprar mejoras. Volverás aquí si caes." },
            new Tip { Id = "powers", When = d => GameSession.Data != null && GameSession.Data.powers.Count > 2,
                Text = "CONSEJO  ·  Nuevo poder: elígelo con 1 · 2 · 3 (cruceta) y úsalo con Q (Y). La GUÍA de la pausa explica cada uno." },
            new Tip { Id = "downed", When = d => d.Companion != null && d.HealthOf(d.Companion) != null && d.HealthOf(d.Companion).IsDead,
                Text = "CONSEJO  ·  Tu compañero está de rodillas: se levantará cuando no queden enemigos cerca. Mientras, no puedes cambiar a él." },
            new Tip { Id = "mark", When = d => FreeSeconds > 240f,
                Text = "CONSEJO  ·  En el mapa, un clic (A) pone una marca y la flecha cian te lleva hasta ella: santuarios, secretos, lo que quieras." },
        };

        private GameplayDirector2D director;
        private float poll, lastTipAt = -999f, lastMessageAt = -999f;
        public string LastShown { get; private set; }
        /// <summary>Seconds of free play in this scene (no scene, dialogue or pause): the first tips wait for them.</summary>
        public static float FreeSeconds { get; private set; }

        public static GuideTips2D Ensure(GameplayDirector2D d)
        {
            var existing = FindAnyObjectByType<GuideTips2D>();
            if (existing != null) return existing;
            FreeSeconds = 0f;
            var tips = new GameObject("[INNER ABYSS] Guide tips").AddComponent<GuideTips2D>();
            tips.director = d;
            d.MessageRequested += tips.OnMessage;
            return tips;
        }

        private void OnDestroy()
        {
            if (director != null) director.MessageRequested -= OnMessage;
        }

        private void OnMessage(string text, float seconds)
        {
            if (text != null && text.StartsWith("CONSEJO")) return;
            lastMessageAt = Time.unscaledTime + Mathf.Max(1f, seconds);
        }

        public static bool Seen(string id) => GameSession.Data != null && GameSession.Data.tipsSeen.Contains(id);

        private void Update()
        {
            if (director != null && !director.IsLocked && Time.timeScale > .5f) FreeSeconds += Time.unscaledDeltaTime;
            if ((poll -= Time.unscaledDeltaTime) > 0f) return;
            poll = .5f;
            if (director == null || GameSession.Data == null) return;
            if (director.IsLocked || director.IsDeathSequence || director.ActiveBoss != null || Time.timeScale < .5f) return;
            float now = Time.unscaledTime;
            if (now < lastTipAt + Spacing || now < lastMessageAt + 1.5f) return;
            var hud = FindAnyObjectByType<AbyssHud>();
            if (hud != null && hud.ToastVisible) return;
            foreach (var tip in Tips)
            {
                if (Seen(tip.Id)) continue;
                bool due;
                try { due = tip.When(director); } catch { due = false; }
                if (!due) continue;
                GameSession.Data.tipsSeen.Add(tip.Id);
                lastTipAt = now;
                LastShown = tip.Id;
                director.ShowMessage(tip.Text, 7f);
                return;
            }
        }
    }
}
