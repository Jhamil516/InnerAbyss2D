using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// A living cell-home of the Aldea del Flujo (decor type "home", style = luma | daren | sira | orven |
    /// common). Built from layered, normal-mapped parts (Resources/Npcs/Homes): membrane shell with a warm
    /// doorway, glowing pores, anchoring roots, a spore vent breathing motes and hanging lantern pods, plus
    /// an owner detail (Luma's lumen flowers, Daren's banner, Sira's memory orbs, Orven's moss). The shell
    /// breathes slowly and the pores pulse out of phase so the village reads as inhabited, not pasted on.
    /// Homes with order &lt;= -16 are "far" homes: smaller, darker and bluer for depth.
    /// </summary>
    public sealed class VillageHome2D : MonoBehaviour
    {
        private Transform shell;
        private Vector3 shellScale;
        private SpriteRenderer[] pores;
        private Transform[] pods;
        private float phase;

        public static bool Available => NpcArt2D.Exists("Homes/home_common");

        public static VillageHome2D Create(GeoDecor2D d, Transform parent)
        {
            string style = string.IsNullOrEmpty(d.style) ? "common" : d.style;
            if (!NpcArt2D.Exists($"Homes/home_{style}")) style = "common";
            var home = parent.gameObject.AddComponent<VillageHome2D>();
            home.phase = Mathf.Abs(d.x * .37f) % 6.28f;
            bool far = d.order <= -16;
            float h = d.h * d.scale;
            Color tint = !string.IsNullOrEmpty(d.color) && ColorUtility.TryParseHtmlString(d.color, out var c) ? c : Color.white;
            if (far) tint *= new Color(.62f, .62f, .78f, 1f);
            int o = d.order;

            var shellTex = Resources.Load<Texture2D>($"Npcs/Homes/home_{style}");
            float ppu = shellTex != null ? shellTex.height / h : 200f;
            float w = shellTex != null ? shellTex.width / ppu : h;

            // roots anchoring the shell into the floor: behind the membrane, only their tips show at the sides
            NpcArt2D.Part("Homes/roots", parent, new Vector2(.5f, .55f), new Vector2(0f, .1f), ppu * .42f, 1f, o - 2, tint * new Color(.75f, .7f, .72f, 1f));
            var s = NpcArt2D.Part($"Homes/home_{style}", parent, new Vector2(.5f, .01f), Vector2.zero, ppu, 1f, o, tint);
            home.shell = s.transform;
            home.shellScale = home.shell.localScale;

            // glowing pores (windows) on the membrane, avoiding the doorway
            int poreCount = style == "orven" ? 3 : 2;
            home.pores = new SpriteRenderer[poreCount];
            for (int i = 0; i < poreCount; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float px = side * w * (.22f + .06f * (i / 2));
                float py = h * (.42f + .1f * ((i + (int)(d.x * 3f)) % 2));
                home.pores[i] = NpcArt2D.Part("Homes/pore", home.shell, new Vector2(.5f, .5f), new Vector2(px, py), ppu * 1.3f, 1f, o + 1, far ? new Color(.8f, .75f, .8f) : Color.white);
            }

            // spore vent on the crown (behind the shell) breathing motes
            if (style != "daren")
            {
                var vent = NpcArt2D.Part("Homes/vent", parent, new Vector2(.5f, .05f), new Vector2(w * .18f * (style == "sira" ? -1f : 1f), h * .78f), ppu * 1.1f, 1f, o - 1, tint);
                if (!far)
                {
                    var motes = new GameObject("Vent spores");
                    motes.transform.SetParent(parent, false);
                    motes.transform.localPosition = new Vector3(vent.transform.localPosition.x, h * 1.25f, 0f);
                    motes.AddComponent<AmbientMotes2D>().Setup(new Vector2(.8f, 1.2f), 5, new Color(1f, .8f, .6f, .7f), o + 3, false);
                }
            }

            // hanging lantern pods at the eaves
            int podCount = far ? 1 : 2;
            home.pods = new Transform[podCount];
            for (int i = 0; i < podCount; i++)
            {
                float side = i == 0 ? 1f : -1f;
                var pod = NpcArt2D.Part("Homes/pod", parent, new Vector2(.5f, .98f), new Vector2(side * w * .44f, h * .5f), ppu * 1.6f, 1f, o + 3);
                home.pods[i] = pod.transform;
                if (!far) WorldPickup2D.AddGlow(pod.gameObject, new Color(1f, .78f, .5f), 1.2f, .45f);
            }

            switch (style)
            {
                case "daren":
                {
                    var banner = NpcArt2D.Part("Homes/banner", parent, new Vector2(.5f, .98f), new Vector2(-w * .36f, h * .95f), ppu * 1.1f, 1f, o + 1);
                    banner.gameObject.AddComponent<DecorAnimator2D>().Setup(DecorAnimator2D.Mode.Sway, .7f, banner);
                    break;
                }
                case "sira":
                {
                    for (int i = 0; i < 3; i++)
                    {
                        var orb = WorldArt2D.CreateSprite("glow_soft", parent, new Vector3((i - 1) * w * .25f, h * (1.05f + .12f * (i % 2)), 0f), .3f, new Color(.6f, 1f, .95f, .85f), o + 3);
                        orb.gameObject.AddComponent<DecorAnimator2D>().Setup(DecorAnimator2D.Mode.Breathe, 1.2f + i * .3f, orb);
                    }
                    break;
                }
                case "orven":
                {
                    for (int i = 0; i < 4; i++)
                    {
                        var moss = WorldArt2D.CreateSprite("deco_tendrils", parent, new Vector3((i - 1.5f) * w * .2f, h * .02f, 0f), .45f + .1f * (i % 2), new Color(.5f, .75f, .4f, 1f), o + 2);
                        moss.gameObject.AddComponent<DecorAnimator2D>().Setup(DecorAnimator2D.Mode.Sway, .6f + .2f * i, moss);
                    }
                    break;
                }
            }

            // warm light spilling out of the doorway
            var door = new GameObject("Doorway light");
            door.transform.SetParent(parent, false);
            door.transform.localPosition = new Vector3(0f, h * .15f, 0f);
            WorldPickup2D.AddGlow(door, new Color(1f, .7f, .42f), (far ? 1.4f : 2.4f) * d.scale, far ? .35f : .75f);
            return home;
        }

        private void Update()
        {
            float t = Time.time + phase;
            if (shell != null)
            {
                float b = Mathf.Sin(t * .9f);
                shell.localScale = new Vector3(shellScale.x * (1f + .012f * b), shellScale.y * (1f - .01f * b), 1f);
            }
            if (pores != null)
                for (int i = 0; i < pores.Length; i++)
                    if (pores[i] != null)
                    {
                        var c = pores[i].color;
                        c.a = .75f + .25f * Mathf.Sin(t * 1.6f + i * 2.1f);
                        pores[i].color = c;
                    }
            if (pods != null)
                for (int i = 0; i < pods.Length; i++)
                    if (pods[i] != null) pods[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f + i * 1.9f) * 7f);
        }
    }
}
