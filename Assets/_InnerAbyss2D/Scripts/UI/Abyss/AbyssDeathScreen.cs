using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>Death screen: respawn at the last checkpoint (no scene reload) or return to menu.</summary>
    public sealed class AbyssDeathScreen : AbyssScreen
    {
        public override bool PausesTime => false;
        public override bool ClosableByBack => false;
        private Button respawn;
        private TextMeshProUGUI title;

        protected override void Build()
        {
            var dim = AbyssTheme.Image("Dim", transform, "vignette", new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.4f, .05f, .08f, 1f));
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.sizeDelta = Vector2.zero;
            dim.preserveAspect = false; dim.raycastTarget = true;
            var shade = AbyssTheme.Image("Shade", transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.03f, 0f, .01f, .55f));
            shade.rectTransform.anchorMin = Vector2.zero; shade.rectTransform.anchorMax = Vector2.one; shade.rectTransform.sizeDelta = Vector2.zero;
            title = AbyssTheme.TextAt("Title", transform, "EL PULSO SE APAGA", 72, true, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 170), new Vector2(1400, 90), TextAlignmentOptions.Center, AbyssTheme.Health);
            AbyssTheme.Divider(transform, new Vector2(.5f, .5f), new Vector2(0, 112), 620);
            AbyssTheme.TextAt("Body", transform, "El organismo aún los sostiene. Despertarán en el último pulso registrado; lo que ya descubrieron permanece.",
                28, false, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 50), new Vector2(1100, 80), TextAlignmentOptions.Center);
            respawn = AbyssTheme.Button("Respawn", transform, "DESPERTAR EN EL ÚLTIMO PULSO", new Vector2(640, 80), () =>
            {
                Close();
                Root.Director.RespawnAtCheckpoint();
            });
            respawn.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -70);
            var menu = AbyssTheme.Button("Menu", transform, "MENÚ PRINCIPAL", new Vector2(640, 80), () => Root.Director.ReturnToMenu());
            menu.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -170);
        }

        protected override void OnOpened()
        {
            title.transform.localScale = Vector3.one * 1.12f;
            title.transform.DOScale(1f, 1.2f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
            AbyssTheme.Select(respawn.gameObject);
        }
    }
}
