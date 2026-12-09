using System.Collections.Generic;
using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Bridges the companion AI (Characters) with gameplay knowledge: what is a hazard or a lethal
    /// fall, which enemy to help against, boss arenas, the companion's weapon and lifts.
    /// Installed by <see cref="GameplayDirector2D"/>.
    /// </summary>
    public sealed class CompanionServices2D : ICompanionContext2D
    {
        private readonly GameplayDirector2D director;
        private readonly List<CombatHealth2D> hostiles = new List<CombatHealth2D>();
        private float hostilesRefreshTime = -1f;

        public CompanionServices2D(GameplayDirector2D director) => this.director = director;

        public bool IsHazard(Collider2D collider) =>
            collider != null && (collider.GetComponentInParent<AcidPuddle2D>() != null || collider.GetComponentInParent<BossOrb2D>() != null);

        public bool IsFallZone(Collider2D collider) => collider != null && collider.GetComponent<FallDeathZone2D>() != null;

        public bool IsInsidePlayableArea(Vector2 point)
        {
            if (director == null || director.Layout?.rooms == null || director.Layout.rooms.Length == 0) return true;
            // strictly inside a room's box (the doorway margins InsideAnyRoom allows for bodies in motion are not a
            // place to put someone): a regroup never lands on the outer tissue or in the gap between rooms
            foreach (var r in director.Layout.rooms)
            {
                var rect = r.Rect;
                if (point.x >= rect.xMin + .3f && point.x <= rect.xMax - .3f && point.y >= rect.yMin - .2f && point.y <= rect.yMax) return true;
            }
            return false;
        }

        public Transform FindAssistTarget(Vector2 companion, Vector2 active, out bool canStrikeNow)
        {
            canStrikeNow = false;
            if (director == null || director.IsLocked || director.Companion == null) return null;
            if (!director.Companion.TryGetComponent(out MeleeAttack2D melee) || !melee.WeaponAvailable) return null;
            RefreshHostiles();
            CombatHealth2D best = null;
            float bestDistance = float.MaxValue;
            foreach (var h in hostiles)
            {
                if (h == null || h.IsDead) continue;
                Vector2 p = h.transform.position;
                // fights the player is part of (a little wider than before: it stood by while the player fought a few
                // steps away or one step lower), or an enemy right on top of the companion (self-defence)
                if (Vector2.Distance(p, active) > 7f && Vector2.Distance(p, companion) > 2.2f) continue;
                float d = Vector2.Distance(p, companion);
                if (d > 8f || Mathf.Abs(p.y - companion.y) > 2.2f || d >= bestDistance) continue;
                best = h;
                bestDistance = d;
            }
            if (best == null) return null;
            canStrikeNow = bestDistance < 1.6f;
            // never poke a shielded front: it would only provoke a shield bash at the player
            if (best.TryGetComponent(out WaveEnemy2D enemy) && enemy.Kind == WaveEnemyKind2D.ImmuneSentinel && !enemy.ShieldLowered)
            {
                int side = companion.x >= enemy.transform.position.x ? 1 : -1;
                if (side == enemy.Facing) canStrikeNow = false;
                // turning toward the companion: the blow would land on the shield by the time it connects (and a
                // blocked flurry makes it bash) — wait for it to settle
                if (enemy.State == EnemyState2D.Turn) canStrikeNow = false;
            }
            return best.transform;
        }

        public bool TryGetBossShelter(out float arenaMin, out float arenaMax, out Vector2 bossPosition, out bool bossVulnerable)
        {
            arenaMin = arenaMax = 0f;
            bossPosition = default;
            bossVulnerable = false;
            var boss = director != null ? director.ActiveBoss : null;
            if (boss == null || !boss.Engaged || boss.Health == null || boss.Health.IsDead) return false;
            arenaMin = boss.ArenaMinX;
            arenaMax = boss.ArenaMaxX;
            bossPosition = boss.transform.position;
            bossVulnerable = (boss.TryGetComponent(out CrimsonSentinelBoss2D ai) && ai.DebugState == "Stunned")
                             || (boss.TryGetComponent(out SporeMotherBoss2D mother) && mother.Vulnerable)
                             || (boss.TryGetComponent(out ThresholdGuardianBoss2D guardian) && guardian.Vulnerable);
            return true;
        }

        private void RefreshHostiles()
        {
            if (Time.time < hostilesRefreshTime) return;
            hostilesRefreshTime = Time.time + .5f;
            hostiles.Clear();
            foreach (var h in Object.FindObjectsByType<CombatHealth2D>())
                if (h.Team == CombatTeam2D.Hostile && h.GetComponent<BossEncounter2D>() == null) hostiles.Add(h);
        }

        public bool ThreatNear(Vector2 companion, float radius, out Vector2 threatPosition)
        {
            threatPosition = default;
            if (director == null || director.IsLocked) return false;
            RefreshHostiles();
            foreach (var h in hostiles)
            {
                if (h == null || h.IsDead || !h.TryGetComponent(out WaveEnemy2D enemy) || !enemy.IsTelegraphing) continue;
                // the Nexo's tell is its weak moment (a hit breaks the burst) and its pulse lands 1.7 u out, past the
                // companion's striking spot: dodging it kept the companion backing off exactly when it should strike
                if (enemy.IsNexus) continue;
                Vector2 p = h.transform.position;
                if (Mathf.Abs(p.y - companion.y) > 1.6f || Vector2.Distance(p, companion) > radius) continue;
                threatPosition = p;
                return true;
            }
            return false;
        }

        public void Gesture(GameObject companion, string clip)
        {
            if (companion == null || director == null || director.IsLocked) return;
            if (!companion.TryGetComponent(out CutoutAnimator2D anim)) return;
            string now = anim.CurrentClipName;
            if (now == "idle" || now == "idle_alert") anim.Play(clip, .2f);
        }

        public bool TrySwing(GameObject companion) =>
            companion != null && companion.TryGetComponent(out MeleeAttack2D melee) && melee.TryAutomatedAttack();

        public bool TryGetMover(Collider2D collider, out Vector2 center, out float halfWidth, out float surfaceY)
        {
            center = default;
            halfWidth = surfaceY = 0f;
            if (collider == null || !collider.TryGetComponent(out MovingPlatform2D mover)) return false;
            center = mover.transform.position;
            halfWidth = mover.Width * .5f;
            surfaceY = mover.SurfaceY;
            return true;
        }
    }

    /// <summary>
    /// Contextual command on the companion (E when close): "wait here" / "follow me". Lower
    /// priority than world interactables so it never hides a sanctuary or valve prompt.
    /// </summary>
    public sealed class CompanionCommand2D : MonoBehaviour, IInteractable2D, ILowPriorityInteractable2D
    {
        private CharacterMotor2D self;
        private CompanionFollower2D follower;

        private void Awake()
        {
            self = GetComponent<CharacterMotor2D>();
            follower = GetComponent<CompanionFollower2D>();
        }

        private string Name => GetComponent<CharacterIdentity2D>() is CharacterIdentity2D id ? id.Id.ToString() : name;

        public bool CanInteract
        {
            get
            {
                var d = GameplayDirector2D.Instance;
                if (d == null || follower == null || d.Companion != self || d.CompanionHeld || d.IsLocked) return false;
                var h = d.HealthOf(self);
                return follower.enabled && (h == null || !h.IsDead);
            }
        }

        public string Prompt => follower != null && follower.IsHolding ? $"{Name}: sígueme" : $"{Name}: espera aquí";

        public void Interact(CharacterMotor2D actor)
        {
            if (!CanInteract) return;
            var d = GameplayDirector2D.Instance;
            if (follower.IsHolding)
            {
                follower.ReleaseHold();
                d.ShowMessage($"{Name} vuelve a seguirte.", 2f);
            }
            else
            {
                follower.CommandHold(self.transform.position);
                d.ShowMessage($"{Name} esperará aquí. Vuelve y pulsa E para que te siga.", 2.5f);
            }
        }
    }
}
