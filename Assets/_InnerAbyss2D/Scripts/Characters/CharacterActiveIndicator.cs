using UnityEngine;

namespace InnerAbyss2D.Characters
{
    /// <summary>
    /// Marks the protagonist under the player's control: a small luminous mote in the character's
    /// colour floating above the head (gentle bob). Hidden on the companion.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterIdentity2D))]
    public sealed class CharacterActiveIndicator : MonoBehaviour
    {
        public const string MarkerName = "Active Character Marker";

        [SerializeField] private Vector3 localOffset = new Vector3(0f, 1.75f, 0f);
        [SerializeField, Min(0.05f)] private float scale = 0.28f;

        private SpriteRenderer markerRenderer;
        private Transform marker;

        private void Awake()
        {
            marker = new GameObject(MarkerName).transform;
            marker.SetParent(transform, false);
            marker.localPosition = localOffset;
            var color = GetComponent<CharacterIdentity2D>().Id == CharacterId.Cero
                ? new Color(0.45f, 1f, 0.75f, 1f)
                : new Color(1f, 0.45f, 0.5f, 1f);
            markerRenderer = InnerAbyss2D.Gameplay.WorldArt2D.CreateSprite("fx_mote", marker, Vector3.zero, scale, color, 10);
            markerRenderer.enabled = false;
        }

        private void LateUpdate()
        {
            if (marker == null || markerRenderer == null || !markerRenderer.enabled) return;
            float t = Time.unscaledTime;
            marker.localPosition = localOffset + Vector3.up * (Mathf.Sin(t * 2.6f) * .06f);
            float pulse = 1f + Mathf.Sin(t * 5.2f) * .08f;
            marker.localScale = Vector3.one * pulse;
        }

        public void SetActive(bool active)
        {
            if (markerRenderer != null) markerRenderer.enabled = active;
        }
    }
}
