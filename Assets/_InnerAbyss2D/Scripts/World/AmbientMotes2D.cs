using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// Lightweight pooled ambient particles inside a rectangle: drifting cells (motes) or falling
    /// fluid drops (drips). Only simulates while near the camera to keep the cost negligible.
    /// </summary>
    public sealed class AmbientMotes2D : MonoBehaviour
    {
        private Vector2 area;
        private bool drips;
        private Transform[] items;
        private SpriteRenderer[] renderers;
        private Vector2[] velocity;
        private float[] life;
        private Color tint;
        private Camera cam;

        public void Setup(Vector2 size, int count, Color color, int order, bool falling)
        {
            area = size;
            drips = falling;
            tint = color;
            count = Mathf.Clamp(count, 1, 60);
            items = new Transform[count];
            renderers = new SpriteRenderer[count];
            velocity = new Vector2[count];
            life = new float[count];
            var sprite = WorldArt2D.Get(falling ? "fx_drop" : "fx_mote");
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(falling ? "drop" : "mote");
                go.transform.SetParent(transform, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = sprite;
                r.sortingOrder = order;
                float s = falling ? Random.Range(.08f, .14f) : Random.Range(.06f, .18f);
                go.transform.localScale = Vector3.one * (s / Mathf.Max(.01f, sprite.bounds.size.x));
                items[i] = go.transform;
                renderers[i] = r;
                Respawn(i, true);
            }
        }

        private void Respawn(int i, bool anywhere)
        {
            float x = Random.Range(-area.x * .5f, area.x * .5f);
            float y = drips ? (anywhere ? Random.Range(-area.y * .5f, area.y * .5f) : area.y * .5f) : Random.Range(-area.y * .5f, area.y * .5f);
            items[i].localPosition = new Vector3(x, y, 0f);
            velocity[i] = drips ? new Vector2(0f, -Random.Range(2.5f, 4.5f)) : new Vector2(Random.Range(-.25f, .25f), Random.Range(.05f, .3f));
            life[i] = drips ? Random.Range(.2f, 2.5f) : Random.Range(3f, 7f);
            if (drips && !anywhere) life[i] = Random.Range(.4f, 2.2f); // wait before falling
        }

        private void Update()
        {
            if (items == null) return;
            if (cam == null) cam = Camera.main;
            if (cam != null && Mathf.Abs(cam.transform.position.x - transform.position.x) > area.x * .5f + 16f) return;
            float dt = Time.deltaTime;
            for (int i = 0; i < items.Length; i++)
            {
                life[i] -= dt;
                var p = (Vector2)items[i].localPosition;
                if (drips)
                {
                    if (life[i] > 0f && p.y >= area.y * .5f - .01f) { renderers[i].color = new Color(tint.r, tint.g, tint.b, .0f); continue; }
                    p += velocity[i] * dt;
                    renderers[i].color = tint;
                    if (p.y < -area.y * .5f) { Respawn(i, false); continue; }
                }
                else
                {
                    p += velocity[i] * dt + new Vector2(Mathf.Sin(Time.time + i) * .1f * dt, 0f);
                    float a = Mathf.Clamp01(Mathf.Min(life[i], 1.5f) / 1.5f) * .7f;
                    renderers[i].color = new Color(tint.r, tint.g, tint.b, a * tint.a);
                    if (life[i] <= 0f || Mathf.Abs(p.y) > area.y * .5f) { Respawn(i, true); continue; }
                }
                items[i].localPosition = p;
            }
        }
    }
}
