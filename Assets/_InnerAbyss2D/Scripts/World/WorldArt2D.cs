using System.Collections.Generic;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Loads PROVISIONAL world sprites from Resources/World (generated, original placeholder art).
    /// Falls back to Texture2D→Sprite if the importer was not set to Sprite, and to a soft dot if missing.
    /// </summary>
    public static class WorldArt2D
    {
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        private static Sprite fallback;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cache.Clear();
            fallback = null;
        }

        public static Sprite Get(string name, float pixelsPerUnit = 128f)
        {
            if (cache.TryGetValue(name, out var sprite) && sprite != null) return sprite;
            sprite = Resources.Load<Sprite>("World/" + name);
            if (sprite == null)
            {
                var texture = Resources.Load<Texture2D>("World/" + name);
                if (texture != null)
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), pixelsPerUnit);
            }
            if (sprite == null) sprite = Fallback();
            cache[name] = sprite;
            return sprite;
        }

        private static Sprite Fallback()
        {
            if (fallback != null) return fallback;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "WorldArt fallback dot" };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(size / 2f, size / 2f)) / (size / 2f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d)));
                }
            texture.Apply();
            fallback = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
            return fallback;
        }

        /// <summary>Creates a sprite object sized in world units.</summary>
        public static SpriteRenderer CreateSprite(string name, Transform parent, Vector3 localPosition, float worldHeight,
            Color tint, int sortingOrder = 6)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = Get(name);
            renderer.color = tint;
            renderer.sortingOrder = sortingOrder;
            float h = Mathf.Max(.01f, renderer.sprite.bounds.size.y);
            go.transform.localScale = Vector3.one * (worldHeight / h);
            return renderer;
        }

        /// <summary>One-shot expanding ring/flash at a world position.</summary>
        public static void Flash(string spriteName, Vector3 position, Color tint, float size, float duration)
        {
            var go = new GameObject("FX - " + spriteName);
            go.transform.position = position;
            go.AddComponent<PowerVfx2D>().Play(Get(spriteName), tint, Vector2.one * size, duration, false);
        }
    }
}
