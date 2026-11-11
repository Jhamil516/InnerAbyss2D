using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>Cheap ambient animation for decor: pulse, sway, breathe, flowing conduits, flickering lights.</summary>
    public sealed class DecorAnimator2D : MonoBehaviour
    {
        public enum Mode { Pulse, Sway, Breathe, Flow, Light }
        private Mode mode;
        private float speed = 1f, phase;
        private SpriteRenderer target;
        private Light2D light2D;
        private Vector3 baseScale;
        private float baseIntensity;
        private Vector2 baseSize;

        public void Setup(Mode animationMode, float animationSpeed, SpriteRenderer renderer)
        {
            mode = animationMode;
            speed = animationSpeed <= 0f ? 1f : animationSpeed;
            target = renderer;
            phase = Random.Range(0f, 6.28f);
            baseScale = renderer.transform.localScale;
            baseSize = renderer.size;
        }

        public void SetupLight(Light2D light, float animationSpeed)
        {
            mode = Mode.Light;
            light2D = light;
            speed = animationSpeed <= 0f ? 1f : animationSpeed;
            baseIntensity = light.intensity;
            phase = Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            float t = Time.time * speed + phase;
            switch (mode)
            {
                case Mode.Pulse:
                    if (target == null) return;
                    float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2.2f)), 6f);
                    target.transform.localScale = baseScale * (1f + .06f * beat + .015f * Mathf.Sin(t));
                    target.color = new Color(target.color.r, target.color.g, target.color.b, .85f + .15f * beat);
                    break;
                case Mode.Sway:
                    if (target == null) return;
                    target.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * .9f) * 4f);
                    break;
                case Mode.Breathe:
                    if (target == null) return;
                    target.transform.localScale = baseScale * (1f + .02f * Mathf.Sin(t * 1.3f));
                    break;
                case Mode.Flow:
                    if (target == null) return;
                    // travelling pulse of brightness (blood/fluid flowing through the conduit)
                    float flow = .5f + .5f * Mathf.Sin(t * 3f);
                    target.color = new Color(.82f + .18f * flow, .78f + .1f * flow, .8f + .1f * flow, 1f);
                    break;
                case Mode.Light:
                    if (light2D != null) light2D.intensity = baseIntensity * (.85f + .15f * Mathf.Sin(t * 2.7f) + .05f * Mathf.Sin(t * 7.3f));
                    break;
            }
        }
    }
}
