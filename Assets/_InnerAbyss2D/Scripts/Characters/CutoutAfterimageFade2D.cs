using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace InnerAbyss2D.Characters
{
    /// <summary>Fades and destroys an afterimage created by <see cref="CutoutRig2D.SpawnAfterimage"/>.</summary>
    public sealed class CutoutAfterimageFade2D : MonoBehaviour
    {
        public void Begin(List<SpriteRenderer> parts, Color tint, float seconds) => StartCoroutine(Fade(parts, tint, seconds));

        private IEnumerator Fade(List<SpriteRenderer> parts, Color tint, float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float a = Mathf.Lerp(tint.a, 0f, t / seconds);
                foreach (var p in parts)
                    if (p != null) p.color = new Color(tint.r, tint.g, tint.b, a);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
