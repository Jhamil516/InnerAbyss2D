using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>Themed, slowly scrolling credits panel.</summary>
    public sealed class AbyssCredits : MonoBehaviour
    {
        private RectTransform scroll;
        private float height;
        public Button BackButton { get; private set; }

        private const string Text =
            "<size=140%>INNER ABYSS</size>\n<color=#B0A48C>Un viaje al interior del organismo</color>\n\n" +
            "<color=#F03C50>— DIRECCIÓN Y DISEÑO —</color>\nEquipo INNER ABYSS\nProyecto académico 2026\n\n" +
            "<color=#F03C50>— PERSONAJES —</color>\nCero · Kael\nLuma · Daren · Sira · Orven\n\n" +
            "<color=#F03C50>— TECNOLOGÍA —</color>\nUnity 6000.5.5f1 · URP 2D\nInput System · Cinemachine · DOTween\n\n" +
            "<color=#F03C50>— TIPOGRAFÍAS (SIL Open Font License) —</color>\nCinzel — The Cinzel Project Authors\nAlegreya Sans — The Alegreya Sans Project Authors\n\n" +
            "<color=#F03C50>— ARTE —</color>\nIlustraciones de referencia de Cero y Kael del proyecto\nArte de interfaz, mundo y enemigos nuevos: provisional, generado para el proyecto\n\n" +
            "<color=#F03C50>— MÚSICA —</color>\n<size=80%><color=#B0A48C>Pistas de Kevin MacLeod usadas sin modificar (CC BY 4.0)</color></size>\n\n" +
            "\"Long Road Ahead\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1100588</color></size>\n\n" +
            "\"Ascending the Vale\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1600064</color></size>\n\n" +
            "\"Fairytale Waltz\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1100232</color></size>\n\n" +
            "\"Colorless Aura\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1400008</color></size>\n\n" +
            "\"Cryptic Sorrow\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1100276</color></size>\n\n" +
            "\"Halls of the Undead\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1100355</color></size>\n\n" +
            "\"Rising Game\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1100593</color></size>\n\n" +
            "\"Despair and Triumph\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1400012</color></size>\n\n" +
            "\"Five Armies\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1100875</color></size>\n\n" +
            "\"The Descent\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1200094</color></size>\n\n" +
            "\"Division\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1700027</color></size>\n\n" +
            "\"Feral Chase\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1100229</color></size>\n\n" +
            "\"Chase\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1100399</color></size>\n\n" +
            "\"At Rest\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1100748</color></size>\n\n" +
            "\"Rains Will Fall\" Kevin MacLeod (incompetech.com)\n<size=70%><color=#B0A48C>Licensed under Creative Commons: By Attribution 4.0 License\nhttp://creativecommons.org/licenses/by/4.0/ · incompetech.com/music/royalty-free/index.html?isrc=USUAN1100723</color></size>\n\n" +
            "<color=#F03C50>— SONIDO —</color>\nEfectos de sonido (CC0): Kenney Vleugels (kenney.nl) · bart · EZduzziteh (OpenGameArt)\nEfectos visuales (CC0): Kenney Vleugels · para · Mikodrak · superjoe · Soluna Software · rubberduck (OpenGameArt)\nVoces de los jefes y música procedural de respaldo: síntesis original\n\n" +
            "<color=#B0A48C>Gracias por tender la mano.</color>";

        public static AbyssCredits Create(Transform parent, Action back)
        {
            var frame = AbyssTheme.Rect("Credits", parent, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1000, 880));
            AbyssTheme.Panel("Panel", frame, "panel_organic_crimson");
            AbyssTheme.TextAt("Title", frame, "CRÉDITOS", 48, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -70), new Vector2(800, 60), TextAlignmentOptions.Center);
            AbyssTheme.Divider(frame, new Vector2(.5f, 1f), new Vector2(0, -110), 520);
            var viewport = AbyssTheme.Rect("Viewport", frame, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -10), new Vector2(880, 600));
            viewport.gameObject.AddComponent<RectMask2D>();
            var credits = frame.gameObject.AddComponent<AbyssCredits>();
            var label = AbyssTheme.Text("Text", viewport, Text, 28, false, TextAlignmentOptions.Top);
            credits.scroll = label.rectTransform;
            credits.scroll.anchorMin = new Vector2(.5f, 1f); credits.scroll.anchorMax = new Vector2(.5f, 1f);
            credits.scroll.pivot = new Vector2(.5f, 1f);
            credits.scroll.sizeDelta = new Vector2(860, 3600);
            credits.height = 3600;
            credits.scroll.anchoredPosition = new Vector2(0, -600);
            credits.BackButton = AbyssTheme.Button("Back", frame, "VOLVER", new Vector2(360, 72), () => back?.Invoke());
            credits.BackButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -360);
            return credits;
        }

        private void Update()
        {
            if (scroll == null) return;
            var p = scroll.anchoredPosition;
            p.y += Time.unscaledDeltaTime * 45f;
            if (p.y > height - 200f) p.y = -600f;
            scroll.anchoredPosition = p;
        }
    }
}
