using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Vesícula gemela: a sealed living vesicle that pulses to two rhythms (green and crimson) and only
    /// bursts open to a Sincronía (F) of Cero and Kael beside it — a double mechanism, not an E prop
    /// and not a sword target. Opening is persistent (flag = id) and releases its reward (Mutágeno by
    /// default, persistent pickup id "&lt;id&gt;.reward"). Level data: entry type "sync_node", amount = reward.
    /// </summary>
    public sealed class SyncNode2D : MonoBehaviour, ISyncTarget2D
    {
        private string id;
        private int reward;
        private SpriteRenderer body;
        private SpriteRenderer glow;
        private float hintCooldown;
        private float burst = -1f;
        private Vector3 bodyScale;
        public bool IsOpen => GameSession.HasFlag(id);

        public static SyncNode2D Create(string id, Vector2 position, int reward)
        {
            // rest on the real floor wherever the data point lands
            Vector2 at = EnemyWaveSpawner2D.SafeSpawnPoint(position, false);
            var go = new GameObject($"Twin vesicle (Sincronía) [{id}]");
            go.transform.position = at;
            var node = go.AddComponent<SyncNode2D>();
            node.id = id;
            node.reward = Mathf.Max(1, reward);
            node.glow = WorldArt2D.CreateSprite("glow_soft", go.transform, new Vector3(0f, .75f, .1f), 2.6f, new Color(.7f, 1f, 1f, .35f), 1);
            node.body = WorldArt2D.CreateSprite("deco_sac", go.transform, new Vector3(0f, .7f, 0f), 1.5f, Color.white, 3);
            node.bodyScale = node.body.transform.localScale;
            var trigger = go.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 2.2f;
            trigger.offset = new Vector2(0f, .8f);
            if (node.IsOpen) node.ShowOpened();
            return node;
        }

        public bool TrySynchronize(Vector2 origin)
        {
            if (IsOpen) return false;
            GameSession.SetFlag(id);
            WorldArt2D.Flash("ring_cyan", transform.position + Vector3.up * .8f, new Color(.8f, 1f, 1f), 3.2f, .6f);
            WorldArt2D.Flash("ring_green", transform.position + Vector3.up * .8f, new Color(1f, .7f, .78f), 2.2f, .45f);
            burst = 0f;
            CollectiblePickup2D.Create(CollectibleKind2D.Mutagen, id + ".reward", (Vector2)transform.position + Vector2.up * .9f, reward);
            GameplayDirector2D.Instance?.ShowMessage("La vesícula gemela responde a los dos pulsos y se abre.", 3f);
            return true;
        }

        private void ShowOpened()
        {
            if (body != null) { body.color = new Color(.55f, .42f, .48f, .75f); body.transform.localScale = new Vector3(bodyScale.x * 1.15f, bodyScale.y * .55f, 1f); }
            if (glow != null) glow.enabled = false;
            // the reward stays until it is collected (persistent pickup id)
            if (!GameSession.IsCollected(id + ".reward"))
                CollectiblePickup2D.Create(CollectibleKind2D.Mutagen, id + ".reward", (Vector2)transform.position + Vector2.up * .9f, reward);
        }

        private void Update()
        {
            hintCooldown -= Time.deltaTime;
            if (body == null) return;
            if (burst >= 0f)
            {
                // the vesicle swells, splits and settles as an empty husk
                burst += Time.deltaTime / .5f;
                float swell = burst < .4f ? 1f + burst * .6f : Mathf.Lerp(1.24f, 1f, (burst - .4f) / .6f);
                body.transform.localScale = new Vector3(bodyScale.x * swell * Mathf.Lerp(1f, 1.15f, burst), bodyScale.y * swell * Mathf.Lerp(1f, .55f, burst), 1f);
                body.color = Color.Lerp(Color.white, new Color(.55f, .42f, .48f, .75f), burst);
                if (glow != null) glow.color = new Color(.7f, 1f, 1f, .35f * (1f - burst));
                if (burst >= 1f) { burst = -1f; if (glow != null) glow.enabled = false; }
                return;
            }
            if (IsOpen) return;
            // two rhythms that only line up now and then: Cero's quick green beat and Kael's slow crimson one
            float green = .5f + .5f * Mathf.Sin(Time.time * 4.4f);
            float crimson = .5f + .5f * Mathf.Sin(Time.time * 2.2f + 1.3f);
            body.color = Color.Lerp(new Color(1f, .78f, .82f), new Color(.75f, 1f, .85f), green * .6f);
            float beat = 1f + .05f * crimson + .03f * green;
            body.transform.localScale = new Vector3(bodyScale.x * beat, bodyScale.y * (2f - beat), 1f);
            if (glow != null) glow.color = new Color(.7f, 1f, 1f, .2f + .25f * green * crimson);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (IsOpen || hintCooldown > 0f) return;
            var director = GameplayDirector2D.Instance;
            if (director == null || !director.IsActiveProtagonist(other)) return;
            hintCooldown = 8f;
            director.ShowMessage(GameSession.HasFlag(Synchrony2D.UnlockFlag)
                ? "Una vesícula sellada late a dos ritmos: sincronizaos a su lado (F / LB)."
                : "Una vesícula sellada late a dos ritmos, como si esperara a dos.", 3.5f);
        }
    }
}
