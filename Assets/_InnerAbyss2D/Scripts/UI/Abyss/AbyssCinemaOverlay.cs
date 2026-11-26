using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Acto IV · the cinematic layer under the dialogue box: letterbox bars, and illustrated close-ups (the expressions and
    /// poses of Kael, panels of the storyboards) that breathe and push in slowly, with soft edges; a «memory» look
    /// (desaturated, a white veil at the edges) for the recollections of the Act I. The dialogue reads on top of it.
    /// Driven by the scenes (FinalDuel2D, FinalEnding2D); it never takes input.
    /// </summary>
    public sealed class AbyssCinemaOverlay : AbyssScreen
    {
        public enum Side { Left, Center, Right }

        public override bool PausesTime => false;
        public override bool ClosableByBack => false;

        private RectTransform barTop, barBottom;
        private Image dim, closeUp, memoryVeil;
        private TextMeshProUGUI note;
        private float barTarget, closeTarget, dimTarget, memoryTarget, closeT, closeSeconds = 6f, scale0 = 1f, scale1 = 1.06f;
        private Vector2 basePos;

        public bool Letterboxed => barTarget > 0f;
        public Sprite CurrentCloseUp => closeUp != null && closeTarget > 0f ? closeUp.sprite : null;
        public int CloseUpsShown { get; private set; }

        protected override void Build()
        {
            dim = AbyssTheme.Image("Dim", transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0f));
            Stretch(dim.rectTransform);
            closeUp = AbyssTheme.Image("Close-up", transform, null, new Vector2(.5f, .5f), Vector2.zero, new Vector2(900, 900), new Color(1f, 1f, 1f, 0f));
            closeUp.preserveAspect = true;
            closeUp.raycastTarget = false;
            memoryVeil = AbyssTheme.Image("Memory veil", transform, "vignette", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(1f, .97f, .92f, 0f));
            memoryVeil.preserveAspect = false;   // the veil covers the whole screen, never a box
            memoryVeil.type = Image.Type.Simple;
            Stretch(memoryVeil.rectTransform);
            barTop = AbyssTheme.Image("Bar top", transform, null, new Vector2(.5f, 1f), Vector2.zero, new Vector2(0, 0), Color.black).rectTransform;
            barTop.anchorMin = new Vector2(0f, 1f); barTop.anchorMax = new Vector2(1f, 1f); barTop.pivot = new Vector2(.5f, 1f);
            barBottom = AbyssTheme.Image("Bar bottom", transform, null, new Vector2(.5f, 0f), Vector2.zero, new Vector2(0, 0), Color.black).rectTransform;
            barBottom.anchorMin = new Vector2(0f, 0f); barBottom.anchorMax = new Vector2(1f, 0f); barBottom.pivot = new Vector2(.5f, 0f);
            note = AbyssTheme.TextAt("Skip note", transform, string.Empty, 18, false, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30, -22), new Vector2(560, 26),
                TextAlignmentOptions.Right, new Color(1f, 1f, 1f, .55f));
        }

        private static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset); rt.offsetMax = new Vector2(-inset, -inset);
        }

        private void EnsureOpen() { if (!IsOpen) Open(); }

        /// <summary>Cinema bars in (true) or out.</summary>
        public void Letterbox(bool on, string skipHint = null)
        {
            EnsureOpen();
            barTarget = on ? 120f : 0f;
            note.text = on ? (skipHint ?? string.Empty) : string.Empty;
        }

        /// <summary>An illustrated close-up on one side of the screen (null hides it). <paramref name="memory"/>: a recollection.</summary>
        public void CloseUp(Sprite sprite, Side side = Side.Center, float height = 820f, bool memory = false, float seconds = 6f, bool darken = true)
        {
            EnsureOpen();
            if (sprite == null) { closeTarget = 0f; dimTarget = 0f; memoryTarget = 0f; return; }
            CloseUpsShown++;
            closeUp.sprite = sprite;
            float aspect = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
            closeUp.rectTransform.sizeDelta = new Vector2(height * aspect, height);
            basePos = side == Side.Left ? new Vector2(-460f, -20f) : side == Side.Right ? new Vector2(460f, -20f) : new Vector2(0f, -20f);
            closeUp.rectTransform.anchoredPosition = basePos;
            closeUp.color = memory ? new Color(.86f, .86f, .9f, 0f) : new Color(1f, 1f, 1f, 0f);
            closeTarget = 1f;
            dimTarget = darken ? .55f : 0f;
            memoryTarget = memory ? .55f : 0f;
            closeT = 0f;
            closeSeconds = Mathf.Max(1f, seconds);
            scale0 = 1f; scale1 = 1.07f;
        }

        /// <summary>
        /// A small close-up at one side, over the fight (the bars stay out, nothing is darkened): the face reads for a
        /// moment and the arena stays visible. <paramref name="left"/>: the corner away from the rival.
        /// </summary>
        public void Inset(Sprite sprite, bool left, float height = 330f, float seconds = 2f)
        {
            if (sprite == null) return;
            CloseUp(sprite, left ? Side.Left : Side.Right, height, false, seconds, false);
            basePos = new Vector2(left ? -640f : 640f, 110f);   // under the HUD of the upper corners, above the boss bar
            closeUp.rectTransform.anchoredPosition = basePos;
        }

        public void Clear()
        {
            closeTarget = 0f; dimTarget = 0f; memoryTarget = 0f;
        }

        public void End()
        {
            Clear();
            Letterbox(false);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float h = Mathf.MoveTowards(barTop.sizeDelta.y, barTarget, 260f * dt);
            barTop.sizeDelta = new Vector2(0f, h);
            barBottom.sizeDelta = new Vector2(0f, h);
            var c = closeUp.color;
            c.a = Mathf.MoveTowards(c.a, closeTarget, dt * 1.4f);
            closeUp.color = c;
            var d = dim.color; d.a = Mathf.MoveTowards(d.a, dimTarget, dt * 1.2f); dim.color = d;
            var m = memoryVeil.color; m.a = Mathf.MoveTowards(m.a, memoryTarget, dt * 1.2f); memoryVeil.color = m;
            if (closeTarget > 0f)
            {
                // breathing and a slow push-in: the close-up is alive, never a still card
                closeT += dt;
                float u = Mathf.Clamp01(closeT / closeSeconds);
                float s = Mathf.Lerp(scale0, scale1, u * u * (3f - 2f * u)) * (1f + .006f * Mathf.Sin(closeT * 1.7f));
                closeUp.rectTransform.localScale = Vector3.one * s;
                closeUp.rectTransform.anchoredPosition = basePos + new Vector2(0f, 4f * Mathf.Sin(closeT * 1.1f));
            }
            if (barTarget <= 0f && h <= 0f && c.a <= 0f && d.a <= 0f && m.a <= 0f && IsOpen) Close();
        }
    }
}
