using System.Collections;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class PowerVfx2D : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        private Coroutine animationRoutine;

        public void Play(Sprite sprite, Color tint, Vector2 worldSize, float duration, bool attached = false)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null) spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.color = tint;
            spriteRenderer.sortingOrder = 30;
            Vector2 bounds = sprite.bounds.size;
            transform.localScale = new Vector3(worldSize.x / Mathf.Max(.01f, bounds.x), worldSize.y / Mathf.Max(.01f, bounds.y), 1f);
            if (animationRoutine != null) StopCoroutine(animationRoutine);
            animationRoutine = StartCoroutine(Animate(tint, duration, attached));
        }

        private IEnumerator Animate(Color tint, float duration, bool attached)
        {
            float elapsed = 0f;
            Vector3 baseScale = transform.localScale;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float expansion = attached ? 1f + .035f * Mathf.Sin(t * Mathf.PI * 4f) : Mathf.Lerp(.58f, 1.18f, t);
                transform.localScale = baseScale * expansion;
                Color color = tint;
                color.a = attached ? .6f + .2f * Mathf.Sin(t * Mathf.PI * 4f) : Mathf.Lerp(.92f, 0f, t);
                spriteRenderer.color = color;
                yield return null;
            }
            animationRoutine = null;
            if (!attached) Destroy(gameObject);
        }
    }
}
