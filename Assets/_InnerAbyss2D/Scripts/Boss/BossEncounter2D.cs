using System;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Wraps an enemy as a boss: engagement inside an arena, HUD boss bar, phase two at half
    /// health, fair reset when the player respawns, persistent defeat flag and Mutagen reward.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossEncounter2D : MonoBehaviour
    {
        public string BossId { get; private set; }
        public string DisplayName { get; private set; }
        public CombatHealth2D Health { get; private set; }
        public bool Engaged { get; private set; }
        public bool PhaseTwo => sentinel != null && sentinel.IsPhaseTwo;
        public float ArenaMinX => arenaMinX;
        public BossArena2D Arena { get; private set; }
        public float ArenaMaxX => arenaMaxX;
        /// <summary>HUD line under the boss name (phase I / phase II).</summary>
        public string Subtitle { get; set; } = "GUARDIÁN DE LA BARRERA";
        public string PhaseTwoSubtitle { get; set; } = "NÚCLEO DESESTABILIZADO";
        /// <summary>HUD message when the boss falls ({0} = upper-case name).</summary>
        public string DefeatMessage { get; set; } = "{0} HA CAÍDO";
        public event Action<BossEncounter2D> StateChanged;

        private IBossPhases2D sentinel;
        private CrimsonSentinelBoss2D bossAi;
        private float arenaMinX, arenaMaxX;
        private float arenaFloorY;
        private int reward;
        private GameplayDirector2D director;

        public static BossEncounter2D Attach(GameObject target, string id, string displayName, int maxHealth,
            float arenaMinX, float arenaMaxX, int reward)
        {
            if (target == null) return null;
            if (GameSession.HasFlag(id))
            {
                // Already defeated in this save: remove the boss and keep the objective satisfied.
                if (target.GetComponent<SentinelEnemy2D>() != null) FindAnyObjectByType<Act1ObjectiveController2D>()?.RegisterEnemyDefeated();
                Destroy(target);
                return null;
            }
            var boss = UnityObjectExtensions2D.GetOrAdd<BossEncounter2D>(target);
            EnemyFeedback2D.Attach(target, true);   // contact sparks of each blow (the boss keeps its own voice)
            boss.BossId = id;
            boss.DisplayName = displayName;
            boss.arenaMinX = arenaMinX;
            boss.arenaMaxX = arenaMaxX;
            boss.arenaFloorY = target.transform.position.y;
            boss.reward = reward;
            boss.Health = target.GetComponent<CombatHealth2D>();
            if (boss.Health != null && maxHealth > 0) boss.Health.SetMaximumHealth(maxHealth, true);
            if (target.GetComponent<SentinelEnemy2D>() != null)
            {
                boss.bossAi = CrimsonSentinelBoss2D.Install(target);
                boss.sentinel = boss.bossAi;
                boss.sentinel.SetOrigin(target.transform.position);
                boss.Arena = BossArena2D.Create(boss, boss.bossAi, arenaMinX, arenaMaxX);
            }
            else if (target.TryGetComponent(out SporeMotherBoss2D mother))
            {
                // Acto II: the Madre de las Esporas runs her own throne (seal, intro, phases, farewell)
                boss.sentinel = mother;
                boss.DefeatMessage = "{0} DESCANSA";
            }
            else if (target.TryGetComponent(out DuelRival2D rival))
            {
                // Acto IV: the final duel (B01) — its arena, intro and fall are run by FinalDuel2D
                boss.sentinel = rival;
            }
            else if (target.TryGetComponent(out ThresholdGuardianBoss2D guardian))
            {
                // Acto III: the Guardián del Umbral runs its own arena seal, intro, phases and closing
                boss.sentinel = guardian;
                boss.DefeatMessage = "{0} CAE";
            }
            boss.director = GameplayDirector2D.Instance;
            if (boss.Health != null)
            {
                boss.Health.HealthChanged += boss.OnHealthChanged;
                boss.Health.Died += boss.OnDied;
            }
            if (boss.director != null) boss.director.PlayerRespawned += boss.OnPlayerRespawned;
            return boss;
        }

        private void OnDestroy()
        {
            if (Health != null)
            {
                Health.HealthChanged -= OnHealthChanged;
                Health.Died -= OnDied;
            }
            if (director != null)
            {
                director.PlayerRespawned -= OnPlayerRespawned;
                if (director.ActiveBoss == this) director.ActiveBoss = null;
            }
        }

        private void Update()
        {
            if (director == null || Health == null || Health.IsDead) return;
            var active = director.Active;
            // the fight starts a little inside the arena (past the barrier valve); once engaged the
            // whole arena counts, and the entry membrane seals behind the protagonists
            float engageMin = Engaged ? arenaMinX : arenaMinX + 1.8f;
            // the arena is a chamber, not a vertical slice of the map: the Deep Conduits run right under
            // it, so the protagonist must also stand at the arena's height (else the boss woke up and the
            // camera aimed at it from 28 u below)
            float y = active != null ? active.transform.position.y : 0f;
            bool atArenaHeight = y >= arenaFloorY - 2f && y <= arenaFloorY + 10f;
            bool inside = active != null && active.transform.position.x >= engageMin && active.transform.position.x <= arenaMaxX
                          && atArenaHeight && !director.IsDeathSequence;
            // a sealed arena keeps the fight on wherever the protagonists stand (e.g. against a wall)
            // (the Madre de las Esporas and the Guardián del Umbral seal their own arenas: a protagonist pressed against
            // the seal, a hair outside the arena bounds, must not freeze the fight)
            bool sealedByBoss = (TryGetComponent(out SporeMotherBoss2D mother) && mother.Sealed)
                                || (TryGetComponent(out ThresholdGuardianBoss2D guardian) && guardian.Sealed)
                                || (TryGetComponent(out DuelRival2D _) && FinalDuel2D.Instance != null && FinalDuel2D.Instance.Sealed);
            if (Engaged && ((Arena != null && Arena.Sealed) || sealedByBoss) && active != null && !director.IsDeathSequence) inside = true;
            if (bossAi != null) bossAi.Engaged = inside;
            if (inside == Engaged) return;
            Engaged = inside;
            director.ActiveBoss = Engaged ? this : (director.ActiveBoss == this ? null : director.ActiveBoss);
            if (Engaged) director.ShowMessage($"{DisplayName.ToUpperInvariant()}", 2f);
            StateChanged?.Invoke(this);
        }

        private void OnHealthChanged(CombatHealth2D health)
        {
            if (!health.IsDead && sentinel != null && !sentinel.IsPhaseTwo && health.CurrentHealth <= health.MaximumHealth / 2)
            {
                sentinel.EnterPhaseTwo();
            }
            StateChanged?.Invoke(this);
        }

        private void OnDied(CombatHealth2D health)
        {
            Engaged = false;
            GameSession.SetFlag(BossId);
            if (reward > 0) GameSession.AddMutagen(reward);
            // defeating the Sentinel opens the barrier it protected (also the cooperative membrane)
            if (bossAi != null)
                foreach (var puzzle in FindObjectsByType<CoopBarrierPuzzle2D>()) puzzle.ForceOpen();
            if (director != null)
            {
                if (director.ActiveBoss == this) director.ActiveBoss = null;
                director.ShowMessage(string.Format(DefeatMessage, DisplayName.ToUpperInvariant()), 3f);
            }
            StateChanged?.Invoke(this);
        }

        private void OnPlayerRespawned()
        {
            if (Health == null || Health.IsDead) return;
            Health.RestoreFull(0f);
            sentinel?.ResetEncounter();
            Engaged = false;
            if (director != null && director.ActiveBoss == this) director.ActiveBoss = null;
            StateChanged?.Invoke(this);
        }
    }
}
