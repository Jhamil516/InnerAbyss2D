using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Soft contact shadow under an actor (protagonist, enemy, boss): an ellipse projected onto the
    /// first solid surface below, shrinking and fading with height. Grounds the characters in the
    /// organic terrain and gives a cue of depth. Purely visual: no collider, never blocks anything.
    /// Drawn just above the terrain (orders -8..-5) and below every actor (orders 10+).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ContactShadow2D : MonoBehaviour
    {
        private const int Order = 9;
        private const float MaxHeight = 4.5f;

        private Transform shadow;
        private SpriteRenderer shadowRenderer;
        private float width = 1f, footOffset, opacity = .42f;
        private readonly RaycastHit2D[] hits = new RaycastHit2D[8];
        private Collider2D[] own;
        private Characters.CutoutRig2D rig;

        /// <summary>Adds (or reconfigures) a shadow. width: ellipse width in units at ground contact.</summary>
        public static ContactShadow2D Attach(GameObject owner, float width, float footOffset = 0f, float opacity = .42f)
        {
            if (owner == null) return null;
            if (!owner.TryGetComponent(out ContactShadow2D s)) s = owner.AddComponent<ContactShadow2D>();
            s.width = width;
            s.footOffset = footOffset;
            s.opacity = opacity;
            return s;
        }

        private void Start()
        {
            own = GetComponentsInChildren<Collider2D>(true);
            rig = GetComponent<Characters.CutoutRig2D>();
            var go = new GameObject("Contact shadow");
            shadow = go.transform;   // not parented: the actor flips/rotates, the shadow must not
            shadowRenderer = go.AddComponent<SpriteRenderer>();
            shadowRenderer.sprite = WorldArt2D.Get("glow_soft");
            shadowRenderer.sortingOrder = Order;
            shadowRenderer.color = new Color(.05f, .01f, .03f, 0f);
            var r = GetComponentInChildren<Renderer>();
            if (r != null) shadowRenderer.sortingLayerID = r.sortingLayerID;
        }

        private void OnDisable() { if (shadowRenderer != null) shadowRenderer.enabled = false; }
        private void OnEnable() { if (shadowRenderer != null) shadowRenderer.enabled = true; }
        private void OnDestroy() { if (shadow != null) Destroy(shadow.gameObject); }

        private bool IsGround(Collider2D c)
        {
            if (c == null || c.isTrigger) return false;
            if (own != null) foreach (var o in own) if (o == c) return false;
            // actors never receive shadows (a shadow on Kael's head would read as a glitch)
            return c.GetComponentInParent<CombatHealth2D>() == null;
        }

        private void LateUpdate()
        {
            if (shadow == null || shadowRenderer.sprite == null) return;
            if (!ViewCull2D.InView(transform.position, 4f)) return;   // off screen: no ray (refreshed as soon as it is seen)
            Vector2 origin = (Vector2)transform.position + new Vector2(0f, footOffset + .3f);
            int count = Physics2D.RaycastNonAlloc(origin, Vector2.down, hits, MaxHeight + .3f);
            float best = float.MaxValue;
            Vector2 point = default;
            for (int i = 0; i < count; i++)
                if (hits[i].distance < best && IsGround(hits[i].collider)) { best = hits[i].distance; point = hits[i].point; }
            if (best == float.MaxValue)
            {
                shadowRenderer.color = new Color(.05f, .01f, .03f, 0f);
                return;
            }
            float h = Mathf.Max(0f, best - .3f);
            float k = 1f - Mathf.Clamp01(h / MaxHeight);
            float w = width * Mathf.Lerp(.45f, 1f, k);
            float spriteW = Mathf.Max(.01f, shadowRenderer.sprite.bounds.size.x);
            shadow.position = new Vector3(transform.position.x, point.y + .02f, 0f);
            shadow.localScale = new Vector3(w / spriteW, w * .22f / spriteW, 1f);
            float visible = 1f;
            if (rig != null && rig.Renderers.Count > 0 && rig.Renderers[0] != null)
                visible = rig.Renderers[0].enabled ? rig.Renderers[0].color.a : 0f;   // companion regroup fades
            shadowRenderer.color = new Color(.05f, .01f, .03f, opacity * k * k * visible);
        }
    }
}
