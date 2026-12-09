using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Phase-II organic orb: a readable ballistic arc that lands exactly on the point marked during
    /// the wind-up. Hitting the active protagonist hurts once; touching the floor bursts into a
    /// temporary acid puddle (the boss caps how many exist at once).
    /// </summary>
    public sealed class BossOrb2D : MonoBehaviour
    {
        private CrimsonSentinelBoss2D owner;
        private Rigidbody2D body;
        private SpriteRenderer visual;
        private float life = 3.5f;
        private float trailTimer;
        private bool done;

        public void Launch(CrimsonSentinelBoss2D boss, Vector2 landing, float flightTime)
        {
            owner = boss;
            visual = gameObject.AddComponent<SpriteRenderer>();
            visual.sprite = EnemyArt2D.Get("boss_projectile");
            visual.sortingOrder = 30;
            transform.localScale = Vector3.one * (.6f / Mathf.Max(.01f, visual.sprite != null ? visual.sprite.bounds.size.x : 1f));
            body = gameObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 1.4f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            float t = Mathf.Max(.5f, flightTime);
            float g = Mathf.Abs(Physics2D.gravity.y) * body.gravityScale;
            Vector2 p = transform.position;
            body.linearVelocity = new Vector2((landing.x - p.x) / t, (landing.y - p.y + .5f * g * t * t) / t);
            var col = gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = .26f / Mathf.Max(.01f, transform.localScale.x);
            WorldPickup2D.AddGlow(gameObject, new Color(1f, .45f, .4f), 1.3f, .9f);
        }

        private void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) { Destroy(gameObject); return; }
            transform.Rotate(0f, 0f, 300f * Time.deltaTime);
            trailTimer -= Time.deltaTime;
            if (trailTimer <= 0f)
            {
                trailTimer = .05f;
                BossVfx2D.Sparks(transform.position, new Color(1f, .5f, .45f, .6f), 1);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (done) return;
            if (owner != null && other.transform.IsChildOf(owner.transform)) return;   // never bursts on its own boss
            var motor = other.GetComponentInParent<CharacterMotor2D>();
            if (motor != null)
            {
                // it hunts the player, but bursts on whichever protagonist body it touches (ProtagonistBodies2D rule)
                if (!motor.ReceivesInput && motor != ProtagonistBodies2D.ExposedCompanion()) return;
                if (motor.TryGetComponent(out CombatHealth2D h))
                    h.ApplyDamage(1, CombatTeam2D.Hostile, new Vector2(Mathf.Sign(other.transform.position.x - transform.position.x) * 2.5f, 3f), owner != null ? owner : (Component)this);
                Burst(false);
                return;
            }
            if (other.isTrigger || other.gameObject.layer != LevelGeometry2D.GroundLayer || other.usedByEffector) return;
            Burst(true);
        }

        private void Burst(bool onGround)
        {
            done = true;
            BossVfx2D.Ring(transform.position, new Color(1f, .45f, .4f, .9f), 1.6f, .3f, false);
            BossVfx2D.Dust(transform.position, 5, .7f);
            if (onGround && owner != null) owner.SpawnPuddle(transform.position);
            Destroy(gameObject);
        }
    }
}
