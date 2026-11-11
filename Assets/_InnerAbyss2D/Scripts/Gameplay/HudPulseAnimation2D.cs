using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class HudPulseAnimation2D : MonoBehaviour
    {
        [SerializeField] private Graphic graphic;
        [SerializeField, Min(.1f)] private float pulseSpeed = 1.7f;
        [SerializeField, Range(0f, .3f)] private float scaleAmount = .055f;
        private Vector3 baseScale;

        private void Awake()
        {
            if (graphic == null) graphic = GetComponent<Graphic>();
            baseScale = transform.localScale;
        }

        private void Update()
        {
            float pulse = (Mathf.Sin(Time.unscaledTime * pulseSpeed * Mathf.PI * 2f) + 1f) * .5f;
            transform.localScale = baseScale * (1f + pulse * scaleAmount);
            if (graphic != null)
            {
                Color color = graphic.color;
                color.a = .72f + pulse * .28f;
                graphic.color = color;
            }
        }
    }
}
