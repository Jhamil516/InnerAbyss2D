using InnerAbyss2D.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>Act results: narrative closing line plus exploration stats; saves on completion.</summary>
    public sealed class AbyssResultsScreen : AbyssScreen
    {
        public override bool PausesTime => false;
        public override bool ClosableByBack => false;
        private TextMeshProUGUI body, stats;
        private Button first;

        protected override void Build()
        {
            var dim = AbyssTheme.Image("Dim", transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.04f, .01f, .02f, .86f));
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.sizeDelta = Vector2.zero;
            dim.raycastTarget = true;
            var frame = AbyssTheme.Rect("Frame", transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1240, 760));
            AbyssTheme.Panel("Panel", frame);
            AbyssTheme.TextAt("Act", frame, "ACTO I", 30, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -80), new Vector2(1000, 40), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
            AbyssTheme.TextAt("Title", frame, "MAR CARMESÍ · EL DESPERTAR", 54, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -136), new Vector2(1140, 70), TextAlignmentOptions.Center);
            AbyssTheme.Divider(frame, new Vector2(.5f, 1f), new Vector2(0, -184), 640);
            body = AbyssTheme.TextAt("Body", frame, string.Empty, 30, false, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0, -220), new Vector2(1040, 160), TextAlignmentOptions.Center);
            stats = AbyssTheme.TextAt("Stats", frame, string.Empty, 26, true, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, -60), new Vector2(1040, 120), TextAlignmentOptions.Center, AbyssTheme.Mutagen);
            AbyssTheme.TextAt("Next", frame, "El Acto II — Bosque Respirante — está en producción.", 22, false, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, 190), new Vector2(1000, 30), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
            first = AbyssTheme.Button("Menu", frame, "MENÚ PRINCIPAL", new Vector2(520, 78), () => Root.Director.ReturnToMenu());
            first.GetComponent<RectTransform>().anchoredPosition = new Vector2(-280, -290);
            var replay = AbyssTheme.Button("Replay", frame, "SEGUIR EXPLORANDO", new Vector2(520, 78), () =>
            {
                Close();
                Root.Director.Unlock("results");
            });
            replay.GetComponent<RectTransform>().anchoredPosition = new Vector2(280, -290);
        }

        public void Show(string text)
        {
            body.text = text;
            var d = GameSession.Data;
            if (d != null)
            {
                int minutes = Mathf.FloorToInt(d.playTimeSeconds / 60f);
                stats.text = $"TIEMPO {minutes} MIN   ·   MUTÁGENO {d.mutagen}   ·   FRAGMENTOS {d.memoryFragments}\nMEJORAS {d.upgrades.Count}/12   ·   VIDA MÁX. {d.maxHealth}   ·   ENERGÍA MÁX. {d.maxEnergy}";
                Root.Director.SnapshotHealthToSave();
                if (GameSession.Slot != SaveSystem.DebugSlot) GameSession.Save("act1.complete");
            }
            Open();
            AbyssTheme.Select(first.gameObject);
        }
    }
}
