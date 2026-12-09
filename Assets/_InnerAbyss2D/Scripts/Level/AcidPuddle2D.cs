using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>Temporary acid puddle (boss phase II). Hurts the active protagonist standing in it, then evaporates.</summary>
    public sealed class AcidPuddle2D : MonoBehaviour
    {
        private SpriteRenderer visual;
        private float life, total;
        /// <summary>Level hazard (acid channel) that never evaporates and survives boss resets.</summary>
        public bool Permanent { get; private set; }

        public static AcidPuddle2D CreatePermanent(Vector2 groundPoint)
        {
            var p = Create(groundPoint, 1e7f);
            p.Permanent = true;
            p.name = "Acid channel";
            return p;
        }

        /// <summary>Green blight left by the healing attempt (Acto III): permanent, the same hazard in Cero's colour.</summary>
        public static AcidPuddle2D CreateBlight(Vector2 groundPoint)
        {
            var p = CreatePermanent(groundPoint);
            p.name = "Green blight";
            p.tint = new Color(.55f, 1f, .45f);
            var glow = p.GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
            if (glow != null) glow.color = new Color(.45f, 1f, .35f);
            return p;
        }

        private Color tint = Color.white;

        /// <summary>A temporary pool of green contagion (Nexo Infeccioso): the same hazard, evaporating.</summary>
        public static AcidPuddle2D CreateContagion(Vector2 groundPoint, float seconds)
        {
            var p = Create(groundPoint, seconds);
            p.name = "Green contagion";
            p.tint = new Color(.55f, 1f, .45f);
            var glow = p.GetComponentInChildren<UnityEngine.Rendering.Universal.Light2D>();
            if (glow != null) glow.color = new Color(.45f, 1f, .35f);
            return p;
        }

        public static AcidPuddle2D Create(Vector2 groundPoint, float seconds)
        {
            var go = new GameObject("Acid puddle");
            go.transform.position = groundPoint;
            var p = go.AddComponent<AcidPuddle2D>();
            p.life = p.total = seconds;
            var vis = new GameObject("Visual");
            vis.transform.SetParent(go.transform, false);
            p.visual = vis.AddComponent<SpriteRenderer>();
            p.visual.sprite = EnemyArt2D.Get("acid_puddle");
            p.visual.sortingOrder = 6;
            float w = p.visual.sprite.bounds.size.x;
            vis.transform.localScale = Vector3.one * (1.8f / Mathf.Max(.01f, w));
            vis.transform.localPosition = new Vector3(0f, .06f, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.6f, .35f);
            box.offset = new Vector2(0f, .15f);
            WorldPickup2D.AddGlow(go, new Color(1f, .3f, .4f), 1.2f, .6f);
            return p;
        }

        private void Update()
        {
            life -= Time.deltaTime;
            float k = Mathf.Clamp01(life / Mathf.Max(.01f, total));
            if (visual != null)
            {
                visual.color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(k * 3f));
                visual.transform.localScale = new Vector3(visual.transform.localScale.x, visual.transform.localScale.x * (.9f + .1f * Mathf.Sin(Time.time * 6f)), 1f);
            }
            if (life <= 0f) Destroy(gameObject);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            var motor = other.GetComponentInParent<CharacterMotor2D>();
            // any protagonist body standing in it (ProtagonistBodies2D rule); the downed / absent companion is not hurt
            if (motor == null || (!motor.ReceivesInput && motor != ProtagonistBodies2D.ExposedCompanion()) || !motor.TryGetComponent(out CombatHealth2D h)) return;
            h.ApplyDamage(1, CombatTeam2D.Hostile, new Vector2(0f, 2.5f), this);
        }
    }
}
