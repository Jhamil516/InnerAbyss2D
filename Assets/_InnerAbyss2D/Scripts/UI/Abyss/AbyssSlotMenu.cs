using System;
using InnerAbyss2D.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Save-slot selection (three slots). Empty slot → new game; existing slot → continue from the
    /// last sanctuary / link. Delete needs a second confirmation press. «Revive la decisión» appears
    /// when a slot has the protected Act IV fork save and at least one completed ending.
    /// </summary>
    public sealed class AbyssSlotMenu : MonoBehaviour
    {
        public const string FirstScene = "SC_Act1_Prototype";
        public enum SlotMode { Play, NewGame, Load }

        private SlotMode mode = SlotMode.Play;
        private AbyssMainMenu host;
        private int pendingOverwrite = -1;

        private CanvasGroup group;
        private Action onClosed;
        private readonly SlotView[] views = new SlotView[SaveSystem.SlotCount];
        private int pendingDelete = -1;

        private sealed class SlotView
        {
            public Button main;
            public TextMeshProUGUI title, detail;
            public Button delete, revive;
            public TextMeshProUGUI deleteLabel;
        }

        public static AbyssSlotMenu Open(Action closed) => Open(closed, SlotMode.Play, null);

        public static AbyssSlotMenu Open(Action closed, SlotMode slotMode, AbyssMainMenu mainMenu)
        {
            var canvas = AbyssTheme.CreateCanvas("[INNER ABYSS] Save slots", 200);
            var menu = canvas.gameObject.AddComponent<AbyssSlotMenu>();
            menu.onClosed = closed;
            menu.mode = slotMode;
            menu.host = mainMenu;
            menu.Build(canvas.transform);
            menu.Refresh();
            AbyssTheme.FadeIn(menu.group, .25f);
            AbyssTheme.Select(menu.views[0].main.gameObject);
            return menu;
        }

        private void Build(Transform canvas)
        {
            var root = AbyssTheme.Stretch("Slots", canvas);
            group = root.gameObject.AddComponent<CanvasGroup>();
            var dim = AbyssTheme.Image("Dim", root, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.04f, .01f, .02f, .93f));
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.sizeDelta = Vector2.zero;
            dim.raycastTarget = true;
            string title = mode == SlotMode.NewGame ? "NUEVA PARTIDA" : mode == SlotMode.Load ? "CARGAR PARTIDA" : "SELECCIÓN DE PARTIDA";
            AbyssTheme.TextAt("Title", root, title, 54, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -110), new Vector2(1400, 70), TextAlignmentOptions.Center);
            AbyssTheme.Divider(root, new Vector2(.5f, 1f), new Vector2(0, -156), 620);
            for (int i = 0; i < SaveSystem.SlotCount; i++)
            {
                int slot = i;
                var card = AbyssTheme.Rect($"Slot {i + 1}", root, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2((i - 1) * 560f, 10), new Vector2(520, 560));
                AbyssTheme.Panel("Card", card, i == 1 ? "panel_organic_crimson" : "panel_organic");
                var view = new SlotView();
                AbyssTheme.TextAt("Slot label", card, $"RANURA {i + 1}", 24, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -60), new Vector2(460, 34), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
                view.title = AbyssTheme.TextAt("Title", card, string.Empty, 36, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -112), new Vector2(460, 50), TextAlignmentOptions.Center);
                view.detail = AbyssTheme.TextAt("Detail", card, string.Empty, 24, false, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0, -150), new Vector2(440, 200), TextAlignmentOptions.Center);
                view.main = AbyssTheme.Button("Play", card, "JUGAR", new Vector2(420, 76), () => Play(slot));
                view.main.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -90);
                view.revive = AbyssTheme.Button("Revive", card, "REVIVE LA DECISIÓN", new Vector2(420, 66), () => Revive(slot));
                view.revive.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -170);
                view.delete = AbyssTheme.Button("Delete", card, "BORRAR", new Vector2(260, 60), () => Delete(slot));
                view.delete.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -240);
                view.deleteLabel = view.delete.GetComponentInChildren<TextMeshProUGUI>();
                view.deleteLabel.fontSize = 22;
                views[i] = view;
            }
            var back = AbyssTheme.Button("Back", root, "VOLVER", new Vector2(360, 72), Close);
            var brt = back.GetComponent<RectTransform>();
            brt.anchorMin = brt.anchorMax = new Vector2(.5f, 0f);
            brt.anchoredPosition = new Vector2(0, 90);
        }

        private void Refresh()
        {
            for (int i = 0; i < views.Length; i++)
            {
                var s = SaveSystem.Summarize(i);
                var v = views[i];
                if (s.exists)
                {
                    int minutes = Mathf.FloorToInt(s.playTimeSeconds / 60f);
                    v.title.text = $"ACTO {ToRoman(s.act)}";
                    string date = DateTime.TryParse(s.savedAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var t)
                        ? t.ToLocalTime().ToString("dd/MM/yyyy HH:mm") : string.Empty;
                    v.detail.text = $"{minutes} min de viaje\nMutágeno {s.mutagen}  ·  Fragmentos {s.memoryFragments}\nMejoras {s.upgrades}/12" +
                                    (s.endingsCompleted > 0 ? $"\nFinales vistos {s.endingsCompleted}/2" : string.Empty) +
                                    $"\n<size=80%><color=#B0A48C>{date}</color></size>";
                    v.main.GetComponentInChildren<TextMeshProUGUI>().text =
                        mode == SlotMode.NewGame ? (pendingOverwrite == i ? "¿SOBRESCRIBIR?" : "EMPEZAR AQUÍ") : "CONTINUAR";
                    v.main.interactable = true;
                }
                else
                {
                    v.title.text = "VACÍA";
                    v.detail.text = "Un despertar nuevo en el Mar Carmesí.";
                    v.main.GetComponentInChildren<TextMeshProUGUI>().text = mode == SlotMode.Load ? "VACÍA" : "NUEVA PARTIDA";
                    v.main.interactable = mode != SlotMode.Load;
                }
                v.delete.gameObject.SetActive(s.exists);
                v.revive.gameObject.SetActive(s.exists && s.hasForkSave && s.endingsCompleted > 0);
                v.deleteLabel.text = pendingDelete == i ? "¿CONFIRMAR?" : "BORRAR";
            }
        }

        private static string ToRoman(int act) => act switch { 2 => "II", 3 => "III", 4 => "IV", _ => "I" };

        private void Play(int slot)
        {
            pendingDelete = -1;
            string scene = FirstScene;
            bool exists = SaveSystem.Exists(slot);
            if (mode == SlotMode.Load && !exists) return;
            if (mode == SlotMode.NewGame && exists && pendingOverwrite != slot)
            {
                pendingOverwrite = slot;
                Refresh();
                return;
            }
            if (mode == SlotMode.NewGame && exists)
            {
                SaveSystem.Delete(slot);
                exists = false;
            }
            pendingOverwrite = -1;
            if (exists && GameSession.Load(slot))
            {
                if (!string.IsNullOrEmpty(GameSession.Data.sceneName) && Application.CanStreamedLevelBeLoaded(GameSession.Data.sceneName))
                    scene = GameSession.Data.sceneName;
            }
            else
            {
                GameSession.StartNew(slot);
                GameSession.Data.sceneName = FirstScene;
                GameSession.Save("new game");
            }
            Go(scene);
        }

        private void Go(string scene)
        {
            if (host != null)
            {
                AbyssTheme.FadeOut(group, .2f);
                host.LoadScene(scene);
            }
            else SceneManager.LoadScene(scene);
        }

        private void Revive(int slot)
        {
            // Loads the protected pre-fork save into the normal slot; the fork file itself is untouched.
            if (!GameSession.Load(slot, fromFork: true)) return;
            string scene = string.IsNullOrEmpty(GameSession.Data.sceneName) ? FirstScene : GameSession.Data.sceneName;
            Go(scene);
        }

        private void Delete(int slot)
        {
            if (pendingDelete != slot)
            {
                pendingDelete = slot;
                Refresh();
                return;
            }
            SaveSystem.Delete(slot);
            pendingDelete = -1;
            Refresh();
            AbyssTheme.Select(views[slot].main.gameObject);
        }

        private void Close()
        {
            AbyssTheme.FadeOut(group, .15f);
            Destroy(gameObject, .2f);
            onClosed?.Invoke();
        }
    }
}
