using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// A fragment of the Crimson Sentinel's chest shell, thrown when the shell opens at the start of phase II: it flies
    /// out, spins, falls and fades in about a second (a VFX piece, no collider, never touches gameplay).
    /// </summary>
    public sealed class SentinelShard2D : MonoBehaviour
    {
        private Vector2 velocity;
        private float spin, age;
        private SpriteRenderer sprite;
        private const float Life = 1.25f, Gravity = 16f;

        public void Launch(Vector2 initialVelocity, float degreesPerSecond)
        {
            velocity = initialVelocity;
            spin = degreesPerSecond;
            sprite = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            velocity.y -= Gravity * dt;
            velocity *= 1f - Mathf.Clamp01(1.2f * dt);
            transform.position += (Vector3)(velocity * dt);
            transform.Rotate(0f, 0f, spin * dt);
            if (sprite != null)
            {
                var c = sprite.color;
                c.a = 1f - Mathf.Clamp01((age - Life * .55f) / (Life * .45f));
                sprite.color = c;
            }
            if (age >= Life) Destroy(gameObject);
        }
    }
}
