using System.Collections.Generic;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>Loads enemy sprites from Resources/Enemies (provisional generated / recoloured art).</summary>
    public static class EnemyArt2D
    {
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => cache.Clear();

        public static Sprite Get(string name, float pixelsPerUnit = 100f)
        {
            if (cache.TryGetValue(name, out var sprite) && sprite != null) return sprite;
            var texture = Resources.Load<Texture2D>("Enemies/" + name);
            var normal = texture != null ? Resources.Load<Texture2D>("Enemies/" + name + "_n") : null;
            var secondary = normal != null
                ? new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = normal } }
                : System.Array.Empty<SecondarySpriteTexture>();
            sprite = texture != null
                ? Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f), pixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.zero, false, secondary)
                : WorldArt2D.Get(name);
            cache[name] = sprite;
            return sprite;
        }
    }

    /// <summary>Anything the enemy animator can read.</summary>
    public interface IAnimatedEnemy2D
    {
        /// <summary>Lower-case state name (idle, patrol, detect, chase, windup, attack, recover, hurt, stunned, dead, ...).</summary>
        string AnimationState { get; }
        bool IsTelegraphing { get; }
    }
}
