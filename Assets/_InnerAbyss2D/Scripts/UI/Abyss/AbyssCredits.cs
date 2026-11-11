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
            "<color=#F03C50>— SONIDO —</color>\nSíntesis procedural original\n\n" +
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
            credits.scroll.sizeDelta = new Vector2(860, 1400);
            credits.height = 1400;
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
