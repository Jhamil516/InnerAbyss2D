using UnityEngine;

namespace InnerAbyss2D.Characters
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterIdentity2D))]
    public sealed class CharacterActiveIndicator : MonoBehaviour
    {
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 1.75f, 0f);
        [SerializeField, Min(0.05f)] private float scale = 0.28f;

        private SpriteRenderer markerRenderer;

        private void Awake()
        {
            var visual = GetComponentInChildren<SpriteRenderer>();
            if (visual == null || visual.sprite == null) return;

            var marker = new GameObject("TEMP Active Character Marker");
            marker.transform.SetParent(transform, false);
            marker.transform.localPosition = localOffset;
            marker.transform.localScale = Vector3.one * scale;
            markerRenderer = marker.AddComponent<SpriteRenderer>();
            markerRenderer.sprite = visual.sprite;
            markerRenderer.color = GetComponent<CharacterIdentity2D>().Id == CharacterId.Cero
                ? new Color(0.22f, 1f, 0.62f, 1f)
                : new Color(1f, 0.32f, 0.38f, 1f);
            markerRenderer.sortingOrder = 10;
            markerRenderer.enabled = false;
        }

        public void SetActive(bool active)
        {
            if (markerRenderer != null) markerRenderer.enabled = active;
        }
    }
}
