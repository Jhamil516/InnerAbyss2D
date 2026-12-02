using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CombatHealth2D))]
    public sealed class WorldHealthBar2D : MonoBehaviour
    {
        [SerializeField, Min(.1f)] private float width = 1.15f;
        [SerializeField, Min(.02f)] private float height = .09f;
        [SerializeField, Min(0f)] private float verticalOffset = 1.45f;

        private CombatHealth2D health;
        private Transform barRoot;
        private Transform fill;
        private static Sprite pixelSprite;

        private void Awake()
        {
            health = GetComponent<CombatHealth2D>();
            if (health.Team != CombatTeam2D.Hostile) { enabled = false; return; }
            CreateBar();
            health.HealthChanged += Refresh;
            health.Died += OnDied;
            Refresh(health);
        }

        /// <summary>
        /// The bar sits just above the body, wherever it is. The fixed offsets of the wave prefabs were measured on their
        /// first sprites (2.55 u for the Macrófago): with the final art the bar floated a metre over the enemy.
        /// </summary>
        public const float GapAboveBody = .45f;

        private void LateUpdate()
        {
            if (barRoot == null || !barRoot.gameObject.activeSelf) return;
            if (enemy == null) enemy = GetComponent<WaveEnemy2D>();
            if (enemy != null && enemy.Dormant) return;   // asleep off-screen: nothing to place (the 60 fps rule)
            if (body == null) body = GetComponent<Collider2D>();
            if (body == null) return;
            float top = body.bounds.max.y + GapAboveBody;
            barRoot.position = new Vector3(body.bounds.center.x, top, transform.position.z - .1f);
        }

        /// <summary>World position of the bar (tests).</summary>
        public Vector3 BarPosition => barRoot != null ? barRoot.position : transform.position;

        private Collider2D body;
        private WaveEnemy2D enemy;

        private void OnDestroy()
        {
            if (health != null)
            {
                health.HealthChanged -= Refresh;
                health.Died -= OnDied;
            }
        }

        private void CreateBar()
        {
            if (pixelSprite == null)
                pixelSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(.5f, .5f), 1f);
            var root = new GameObject("Enemy Vitality - Inner Abyss");
            barRoot = root.transform;
            barRoot.SetParent(transform, false);
            barRoot.localPosition = new Vector3(0f, verticalOffset, -.1f);
            var background = MakeBarPart("Membrane frame", new Color(.045f, .025f, .055f, .92f), width + .08f, height + .06f);
            background.transform.SetParent(barRoot, false);
            background.transform.localScale = new Vector3(width + .08f, height + .06f, 1f);
            var fillObject = MakeBarPart("Crimson vitality", new Color(1f, .25f, .4f), width, height);
            fill = fillObject.transform;
            fill.SetParent(barRoot, false);
            fill.localPosition = new Vector3(-width * .5f, 0f, -.01f);
            fill.localScale = new Vector3(width, height, 1f);
            fillObject.GetComponent<SpriteRenderer>().sortingOrder = 26;
        }

        private GameObject MakeBarPart(string objectName, Color color, float partWidth, float partHeight)
        {
            var go = new GameObject(objectName);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = pixelSprite;
            renderer.color = color;
            go.transform.localScale = new Vector3(partWidth, partHeight, 1f);
            renderer.sortingOrder = 25;
            return go;
        }

        private void Refresh(CombatHealth2D source)
        {
            if (source == null || fill == null) return;
            float ratio = source.MaximumHealth > 0 ? (float)source.CurrentHealth / source.MaximumHealth : 0f;
            fill.localScale = new Vector3(width * ratio, height, 1f);
            fill.localPosition = new Vector3(-width * (1f - ratio) * .5f, 0f, -.01f);
        }

        private void OnDied(CombatHealth2D source)
        {
            if (barRoot != null) barRoot.gameObject.SetActive(false);
        }
    }
}
