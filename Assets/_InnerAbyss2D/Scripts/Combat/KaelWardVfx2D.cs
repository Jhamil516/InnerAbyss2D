using InnerAbyss2D.Characters;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Kael's containment barrier while it lasts: a looping cyan forcefield bubble (Resources/Fx/fx_ward_loop, CC0)
    /// drawn just behind Kael so he and the enemies' attacks stay readable, with the old ward ring as a faint rim in
    /// front. It fades in fast, breathes gently and fades out over the last moments of the ward, so the bubble is
    /// visible exactly while the barrier protects. Gameplay (duration, cost, the negated damage) stays in
    /// <see cref="CharacterPower2D"/>; this is presentation only.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KaelWardVfx2D : MonoBehaviour
    {
        public static readonly Color ShellTint = new Color(.5f, .97f, 1f, .9f);
        public const float ShellSize = 2.9f;
        public const float RimSize = 2.45f;
        private const float FadeIn = .12f, FadeOut = .22f;

        private SpriteRenderer shell, rim;
        private Fx2D.Sheet loop;
        private float duration, elapsed;

        /// <summary>The bubble is drawn (tests).</summary>
        public bool ShellVisible => shell != null && shell.enabled && shell.sprite != null && shell.color.a > .01f;
        public SpriteRenderer Shell => shell;
        public int Frame { get; private set; }

        /// <summary>Starts the barrier look for <paramref name="seconds"/> (the ward's duration).</summary>
        public void Play(Sprite ringSprite, float seconds)
        {
            duration = Mathf.Max(.1f, seconds);
            elapsed = 0f;
            int layer = 0, behind = 1;
            var rig = GetComponentInParent<CutoutRig2D>();
            if (rig != null && rig.Sorting != null) { layer = rig.Sorting.sortingLayerID; behind = rig.Sorting.sortingOrder - 1; }

            loop = Fx2D.Get("fx_ward_loop");
            if (loop != null && loop.Frames.Length > 0)
            {
                shell = NewRenderer("Barrier bubble", layer, behind);
                shell.sprite = loop.Frames[0];
                shell.transform.localScale = Vector3.one * ShellSize;   // one cell is one unit high
            }
            if (ringSprite != null)
            {
                rim = NewRenderer("Barrier rim", layer, 30);
                rim.sprite = ringSprite;
                Vector2 b = ringSprite.bounds.size;
                rim.transform.localScale = new Vector3(RimSize / Mathf.Max(.01f, b.x), RimSize / Mathf.Max(.01f, b.y), 1f);
            }
            Apply();
        }

        private SpriteRenderer NewRenderer(string name, int layer, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            var m = Fx2D.Material;
            if (m != null) r.sharedMaterial = m;   // unlit: the barrier glows the same under every 2D light
            r.sortingLayerID = layer;
            r.sortingOrder = order;
            return r;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            Apply();
        }

        private void Apply()
        {
            float remaining = duration - elapsed;
            float a = Mathf.Clamp01(elapsed / FadeIn) * Mathf.Clamp01(remaining / FadeOut);
            float breathe = 1f + .03f * Mathf.Sin(elapsed * 9f);
            if (shell != null && loop != null)
            {
                Frame = (int)(elapsed * loop.Fps) % loop.Frames.Length;
                shell.sprite = loop.Frames[Frame];
                shell.color = new Color(ShellTint.r, ShellTint.g, ShellTint.b, ShellTint.a * a);
                shell.transform.localScale = Vector3.one * (ShellSize * breathe);
            }
            if (rim != null)
            {
                rim.color = new Color(.8f, 1f, 1f, .38f * a * (.85f + .15f * Mathf.Sin(elapsed * 9f)));
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, elapsed * 40f);
            }
        }
    }
}
