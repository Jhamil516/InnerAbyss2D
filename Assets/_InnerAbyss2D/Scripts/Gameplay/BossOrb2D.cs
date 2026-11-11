using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>Lobbed boss orb: damages the active protagonist; in phase II leaves an acid puddle on impact.</summary>
    public sealed class BossOrb2D : MonoBehaviour
    {
        private CrimsonSentinelBoss2D owner;
        private bool puddle;
        private float life = 4f;

        public void Init(CrimsonSentinelBoss2D boss, bool leavesPuddle)
        {
            owner = boss;
            puddle = leavesPuddle;
        }

        private void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f) Destroy(gameObject);
            transform.Rotate(0f, 0f, 360f * Time.deltaTime);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var motor = other.GetComponentInParent<CharacterMotor2D>();
            if (motor != null)
            {
                if (motor.ReceivesInput && motor.TryGetComponent(out CombatHealth2D h))
                    h.ApplyDamage(1, CombatTeam2D.Hostile, new Vector2(Mathf.Sign(other.transform.position.x - transform.position.x) * 2f, 2f), this);
                if (motor.ReceivesInput) Burst();
                return;
            }
            if (other.isTrigger || other.gameObject.layer != 8) return;
            Burst();
        }

        private void Burst()
        {
            WorldArt2D.Flash("ring_cyan", transform.position, new Color(1f, .4f, .4f, .9f), 1.4f, .25f);
            if (puddle && owner != null) owner.SpawnPuddle(transform.position);
            Destroy(gameObject);
        }
    }
}
