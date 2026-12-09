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

        // ------------------------------------------------------------------ the player's own engagement
        private float lastPlayerAction = -100f;
        private bool trackingPlayer;

        /// <summary>The player swung, used a power, defended or was hit within the last seconds (not standing idle).</summary>
        public bool PlayerEngaged
        {
            get
            {
                EnsurePlayerTracking();
                return Time.time - lastPlayerAction < 6f;
            }
        }

        private void EnsurePlayerTracking()
        {
            if (trackingPlayer || director == null || director.Cero == null || director.Kael == null) return;
            trackingPlayer = true;
            foreach (var m in new[] { director.Cero, director.Kael })
            {
                var motor = m;
                if (motor.TryGetComponent(out MeleeAttack2D melee)) melee.SwingStarted += _ => { if (motor.ReceivesInput) lastPlayerAction = Time.time; };
                if (motor.TryGetComponent(out CharacterPower2D power)) power.Activated += () => { if (motor.ReceivesInput) lastPlayerAction = Time.time; };
                if (motor.TryGetComponent(out CombatHealth2D health)) health.Damaged += (_, _, _) => { if (motor.ReceivesInput) lastPlayerAction = Time.time; };
                if (motor.TryGetComponent(out ProtagonistDefense2D defence)) defence.DefenseEvent += (_, _) => { if (motor.ReceivesInput) lastPlayerAction = Time.time; };
            }
        }

        private readonly RaycastHit2D[] lineHits = new RaycastHit2D[8];

        /// <summary>No solid terrain between the two points (one-way platforms do not count): no cuts through walls.</summary>
        private bool ClearLine(Vector2 a, Vector2 b)
        {
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = 1 << LevelGeometry2D.GroundLayer };
            int n = Physics2D.Linecast(a, b, filter, lineHits);
            for (int i = 0; i < n; i++)
                if (lineHits[i].collider != null && !lineHits[i].collider.usedByEffector) return false;
            return true;
        }

        public Transform FindAssistTarget(Vector2 companion, Vector2 active, bool protector, out bool canStrikeNow, out bool strikeUp)
        {
            canStrikeNow = strikeUp = false;
            if (director == null || director.IsLocked || director.Companion == null) return null;
            if (!director.Companion.TryGetComponent(out MeleeAttack2D melee) || !melee.WeaponAvailable) return null;
            RefreshHostiles();
            bool engaged = PlayerEngaged;
            CombatHealth2D best = null;
            float bestScore = float.MaxValue, bestDistance = float.MaxValue;
            foreach (var h in hostiles)
            {
                if (h == null || h.IsDead || !h.isActiveAndEnabled) continue;
                Vector2 p = h.transform.position;
                h.TryGetComponent(out WaveEnemy2D we);
                bool aerial = we != null && we.IsAerial;
                float dSelf = Vector2.Distance(p, companion), dActive = Vector2.Distance(p, active);
                bool selfDefence = dSelf <= 2.2f;
                // the player not fighting (no blow, power, defence or hit for a while) and the enemy not on top of the
                // player: the companion only defends itself — it does not clear the level alone
                if (!engaged && !selfDefence && dActive > 3f) continue;
                // the player's fight, not a chase across the level
                if (dActive > (protector ? 6f : 7.5f) && !selfDefence) continue;
                float dy = p.y - companion.y;
                if (dSelf > 8.5f || (aerial ? dy < -1.5f || dy > 4f : Mathf.Abs(dy) > 2.2f)) continue;
                if (!ClearLine(companion + Vector2.up * .8f, p + Vector2.up * .3f)) continue;   // never through walls
                float score = dSelf;
                if (protector) score += dActive * .6f - (dActive < 2.8f ? 2.5f : 0f);          // what presses the player
                else if (we != null && (we.State == EnemyState2D.Recover || we.State == EnemyState2D.Stunned
                                        || we.State == EnemyState2D.Exposed || we.State == EnemyState2D.Hurt)) score -= 2.2f;   // openings
                if (we != null && we.IsTelegraphing && dSelf < 2.6f) score += 1.5f;            // not into a windup
                if (score >= bestScore) continue;
                best = h;
                bestScore = score;
                bestDistance = dSelf;
            }
            if (best == null) return null;
            Vector2 bp = best.transform.position;
            float ddx = Mathf.Abs(bp.x - companion.x), ddy = bp.y - companion.y;
            // an upward cut reaches a flyer hovering over the companion's head; a forward cut one at its own height
            // (the upward cut's box is ~1.1 u wide and reaches ~2.5 u up; a flyer's body adds ~0.4 u around its centre)
            strikeUp = ddx < .85f && ddy > .7f && ddy < 2.6f;
            canStrikeNow = strikeUp || (bestDistance < 1.6f && Mathf.Abs(ddy) < .9f);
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

        public bool TryGetBossPlan(Vector2 companion, out CompanionBossPlan2D plan)
        {
            plan = default;
            var boss = director != null ? director.ActiveBoss : null;
            if (boss == null || !boss.Engaged || boss.Health == null || boss.Health.IsDead) return false;
            plan.ArenaMin = boss.ArenaMinX;
            plan.ArenaMax = boss.ArenaMaxX;
            plan.Boss = boss.transform.position;
            plan.StrikePoint = plan.Boss;
            plan.StrikeReachable = true;
            if (boss.TryGetComponent(out CrimsonSentinelBoss2D sentinel))
            {
                plan.Opening = sentinel.State == BossState2D.Stunned;
                plan.Danger = sentinel.State == BossState2D.Telegraph || sentinel.State == BossState2D.Attack;
            }
            else if (boss.TryGetComponent(out SporeMotherBoss2D mother))
            {
                plan.Danger = mother.State == MotherState2D.Telegraph || mother.State == MotherState2D.Active;
                // only an open nodule a blade can reach from the floor (no hits "through the body" from anywhere)
                plan.StrikeReachable = false;
                if (mother.Vulnerable)
                {
                    float best = float.MaxValue;
                    foreach (var n in mother.Nodules)
                    {
                        if (n == null || n.Broken || !n.IsOpen) continue;
                        Vector2 np = n.transform.position;
                        if (np.y - mother.FloorY > 2.5f) continue;
                        float d = Mathf.Abs(np.x - companion.x);
                        if (d >= best) continue;
                        best = d;
                        plan.StrikePoint = np;
                        plan.StrikeReachable = true;
                        plan.StrikeUp = np.y - mother.FloorY > 1.3f;
                    }
                }
                plan.Opening = mother.Vulnerable && plan.StrikeReachable;
            }
            else if (boss.TryGetComponent(out ThresholdGuardianBoss2D guardian))
            {
                // its windows only: the frontal guard and the riposte are never provoked by the companion
                plan.Opening = guardian.Vulnerable && !guardian.Invulnerable;
                plan.Danger = guardian.State == GuardianState2D.Telegraph || guardian.State == GuardianState2D.Active || guardian.State == GuardianState2D.Riposte;
            }
            else return false;
            int reserve = Mathf.Max(2, Mathf.CeilToInt(boss.Health.MaximumHealth * .12f));
            plan.MayStrike = PlayerEngaged && boss.Health.CurrentHealth > reserve;
            return true;
        }

        /// <summary>Spores already in flight: one whose path crosses the companion's body within the horizon.</summary>
        public bool ProjectileIncoming(Vector2 companion, float horizon, out Vector2 from)
        {
            from = default;
            var live = EnemyProjectile2D.Live;
            for (int i = 0; i < live.Count; i++)
            {
                var p = live[i];
                if (p == null || !p.TryGetComponent(out Rigidbody2D rb)) continue;
                Vector2 pos = rb.position, v = rb.linearVelocity;
                if (v.sqrMagnitude < .5f) continue;
                Vector2 center = companion + Vector2.up * .8f;
                Vector2 to = center - pos;
                float t = Vector2.Dot(to, v) / v.sqrMagnitude;   // time of closest approach
                if (t < 0f || t > horizon) continue;
                if (Vector2.Distance(pos + v * t, center) > .9f) continue;
                from = pos;
                return true;
            }
            return false;
        }

        private void RefreshHostiles()
        {
            if (Time.time < hostilesRefreshTime) return;
            hostilesRefreshTime = Time.time + .5f;
            hostiles.Clear();
            foreach (var h in Object.FindObjectsByType<CombatHealth2D>())
                if (h.Team == CombatTeam2D.Hostile && h.GetComponent<BossEncounter2D>() == null) hostiles.Add(h);
        }

        /// <summary>
        /// A fight is going on around the point: an engaged boss, or a living hostile within the radius of the point or
        /// of the player. The incapacitated companion rises only after this has been false for a while.
        /// </summary>
        public bool FightAround(Vector2 point, float radius)
        {
            if (director == null) return false;
            var boss = director.ActiveBoss;
            if (boss != null && boss.Engaged && boss.Health != null && !boss.Health.IsDead) return true;
            RefreshHostiles();
            Vector2 active = director.Active != null ? (Vector2)director.Active.transform.position : point;
            foreach (var h in hostiles)
            {
                if (h == null || h.IsDead || !h.isActiveAndEnabled) continue;
                Vector2 p = h.transform.position;
                if (Vector2.Distance(p, point) <= radius || Vector2.Distance(p, active) <= radius) return true;
            }
            return false;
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

        public bool TrySwing(GameObject companion, bool up = false) =>
            companion != null && companion.TryGetComponent(out MeleeAttack2D melee)
            && melee.TryAutomatedAttack(up ? MeleeDirection2D.Up : MeleeDirection2D.Forward);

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
    /// Damage rule for the two protagonists (2026-12-08). An attack hurts every protagonist body it physically reaches —
    /// the player and the companion alike — each through its own health, defence and invulnerability frames (one hit per
    /// body per blow; no damage is copied from one to the other). Attacks keep aiming at the player: the companion is hurt
    /// only when it stands where a blow lands. A companion is not exposed when it is absent (after D2), already down, or
    /// not a protagonist (the B01 rival). Projectiles already hit whichever protagonist they touch.
    /// </summary>
    public static class ProtagonistBodies2D
    {
        public static CharacterMotor2D ExposedCompanion()
        {
            var d = GameplayDirector2D.Instance;
            if (d == null || d.CompanionAbsent || d.IsDeathSequence) return null;
            var c = d.Companion;
            if (c == null || !c.gameObject.activeInHierarchy) return null;
            var h = d.HealthOf(c);
            if (h == null || h.IsDead || h.Team != CombatTeam2D.Protagonists) return null;
            return c;
        }

        /// <summary>The feet-anchored body box the bosses test their blows against.</summary>
        public static bool BodyOverlaps(CharacterMotor2D m, Rect box)
        {
            Vector2 feet = m.transform.position;
            return Rect.MinMaxRect(feet.x - .32f, feet.y, feet.x + .32f, feet.y + 1.75f).Overlaps(box);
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
