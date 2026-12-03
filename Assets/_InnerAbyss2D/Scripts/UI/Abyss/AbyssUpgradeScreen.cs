using System.Collections.Generic;
using InnerAbyss2D.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InnerAbyss2D.UI
{
    /// <summary>
    /// Mutagen trees: Cero (Evolución, Movilidad, Supervivencia) and Kael (Defensa, Combate,
    /// Resistencia), two passive upgrades per branch. Purchases are only possible at a sanctuary.
    /// </summary>
    public sealed class AbyssUpgradeScreen : AbyssScreen
    {
        private bool allowPurchase;
        private TextMeshProUGUI mutagenText, detailTitle, detailBody, modeText;
        private readonly Dictionary<string, (Button button, Image icon, Image ring)> nodes = new Dictionary<string, (Button, Image, Image)>();
        private Button firstNode;
        private readonly Dictionary<string, Image> vines = new Dictionary<string, Image>();   // keyed by upgrade id (vine leading INTO the node)
        private float pulse;
        private string focused;

        protected override void Build()
        {
            var dim = AbyssTheme.Image("Dim", transform, null, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero, new Color(.04f, .01f, .02f, .9f));
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.sizeDelta = Vector2.zero;
            dim.raycastTarget = true;
            var frame = AbyssTheme.Rect("Frame", transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(1720, 920));
            AbyssTheme.Panel("Panel", frame);
            AbyssTheme.TextAt("Title", frame, "MUTÁGENO", 52, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -66), new Vector2(1000, 64), TextAlignmentOptions.Center);
            AbyssTheme.Divider(frame, new Vector2(.5f, 1f), new Vector2(0, -108), 560);
            modeText = AbyssTheme.TextAt("Mode", frame, string.Empty, 22, false, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -136), new Vector2(1200, 30), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
            AbyssTheme.Image("Crystal", frame, "mutagen_crystal", new Vector2(1f, 1f), new Vector2(-250, -70), new Vector2(84, 84));
            mutagenText = AbyssTheme.TextAt("Count", frame, "0", 40, true, new Vector2(1f, 1f), new Vector2(0f, .5f), new Vector2(-200, -70), new Vector2(160, 50), TextAlignmentOptions.Left, AbyssTheme.Mutagen);

            BuildTree(frame, "Cero", new Vector2(-430, 60), AbyssTheme.CeroAccent, "portrait_cero", "frame_portrait_cero");
            BuildTree(frame, "Kael", new Vector2(430, 60), AbyssTheme.KaelAccent, "portrait_kael", "frame_portrait_kael");

            var detail = AbyssTheme.Rect("Detail", frame, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0, 40), new Vector2(1500, 170));
            AbyssTheme.Panel("Detail bg", detail, "panel_soft");
            detailTitle = AbyssTheme.TextAt("Detail title", detail, string.Empty, 30, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -40), new Vector2(1400, 40), TextAlignmentOptions.Center);
            detailBody = AbyssTheme.TextAt("Detail body", detail, string.Empty, 26, false, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0, -68), new Vector2(1400, 90), TextAlignmentOptions.Center);
        }

        private void BuildTree(Transform frame, string owner, Vector2 center, Color accent, string portrait, string portraitFrame)
        {
            var tree = AbyssTheme.Rect($"Tree {owner}", frame, new Vector2(.5f, .5f), new Vector2(.5f, .5f), center, new Vector2(760, 520));
            var plate = AbyssTheme.Panel("Tree plate", tree, owner == "Cero" ? "panel_organic_green" : "panel_organic_crimson");
            plate.rectTransform.offsetMin = new Vector2(-20, -40); plate.rectTransform.offsetMax = new Vector2(20, 30);
            plate.color = new Color(1f, 1f, 1f, .9f);
            plate.raycastTarget = false;
            AbyssTheme.Image("Portrait", tree, portrait, new Vector2(.5f, 1f), new Vector2(0, -60), new Vector2(100, 100));
            AbyssTheme.Image("Portrait frame", tree, portraitFrame, new Vector2(.5f, 1f), new Vector2(0, -60), new Vector2(124, 124));
            AbyssTheme.TextAt("Owner", tree, owner.ToUpperInvariant(), 34, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(0, -132), new Vector2(400, 44), TextAlignmentOptions.Center, accent);
            var branches = new List<string>();
            foreach (var def in UpgradeCatalog.All)
                if (def.Owner == owner && !branches.Contains(def.Branch)) branches.Add(def.Branch);
            for (int b = 0; b < branches.Count; b++)
            {
                float x = (b - 1) * 240f;
                AbyssTheme.TextAt("Branch", tree, branches[b].ToUpperInvariant(), 22, true, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(x, -186), new Vector2(240, 30), TextAlignmentOptions.Center, AbyssTheme.IvoryDim);
                // organic vines: portrait → tier 1 → tier 2
                Vine(tree, new Vector2(0, -110), new Vector2(x, -202), $"{owner}.{b}.root");
                foreach (var def in UpgradeCatalog.All)
                    if (def.Owner == owner && def.Branch == branches[b])
                    {
                        if (def.Tier == 1) vines[def.Id] = Vine(tree, new Vector2(x, -206), new Vector2(x, -260 + 58), def.Id);
                        else vines[def.Id] = Vine(tree, new Vector2(x, -260 - 58), new Vector2(x, -410 + 58), def.Id);
                    }
                foreach (var def in UpgradeCatalog.All)
                {
                    if (def.Owner != owner || def.Branch != branches[b]) continue;
                    float y = def.Tier == 1 ? -260f : -410f;
                    var rt = AbyssTheme.Rect(def.Id, tree, new Vector2(.5f, 1f), new Vector2(.5f, .5f), new Vector2(x, y), new Vector2(116, 116));
                    var ring = rt.gameObject.AddComponent<Image>();
                    ring.sprite = AbyssTheme.Sprite("orb_empty");
                    var icon = AbyssTheme.Image("Icon", rt, owner == "Cero" ? (b == 0 ? "icon_pulse" : b == 1 ? "icon_leaf" : "icon_infiltration")
                        : (b == 0 ? "icon_shield" : b == 1 ? "icon_cut" : "icon_barrier"), new Vector2(.5f, .5f), Vector2.zero, new Vector2(70, 70));
                    var cost = AbyssTheme.TextAt("Cost", rt, def.Cost.ToString(), 22, true, new Vector2(.5f, 0f), new Vector2(.5f, .5f), new Vector2(0, -14), new Vector2(60, 28), TextAlignmentOptions.Center, AbyssTheme.Mutagen);
                    var button = rt.gameObject.AddComponent<Button>();
                    button.targetGraphic = ring;
                    string id = def.Id;
                    button.onClick.AddListener(() => TryBuy(id));
                    var hover = rt.gameObject.AddComponent<UpgradeNodeFocus>();
                    hover.OnFocus = () => Focus(id);
                    rt.gameObject.AddComponent<AbyssButtonFeedback>();
                    nodes[id] = (button, icon, ring);
                    if (firstNode == null) firstNode = button;
                }
            }
        }

        private Image Vine(Transform tree, Vector2 a, Vector2 b, string name)
        {
            var mid = (a + b) * .5f;
            var line = AbyssTheme.Image("Vine " + name, tree, null, new Vector2(.5f, 1f), mid, new Vector2((b - a).magnitude, 6f), new Color(1f, 1f, 1f, .25f));
            line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            line.transform.SetAsFirstSibling();
            line.transform.SetSiblingIndex(1);
            return line;
        }

        private void Update()
        {
            if (!IsOpen) return;
            pulse += Time.unscaledDeltaTime;
            float k = .75f + .25f * Mathf.Sin(pulse * 5f);
            foreach (var pair in nodes)
            {
                if (!allowPurchase || UpgradeCatalog.CanPurchase(GameSession.Data, pair.Key) != UpgradePurchaseResult.Ok) continue;
                pair.Value.ring.color = new Color(1f, 1f, 1f, k);
                pair.Value.ring.transform.localScale = Vector3.one * (1f + .04f * Mathf.Sin(pulse * 5f));
            }
        }

        public void Show(bool purchasesAllowed)
        {
            allowPurchase = purchasesAllowed;
            Open();
        }

        protected override void OnOpened()
        {
            modeText.text = allowPurchase
                ? "Santuario: elige una mejora pasiva. Ninguna es obligatoria para terminar el viaje."
                : "Solo puedes evolucionar descansando en un santuario.";
            Refresh();
            Focus(focused ?? "cero.evolucion.1");
            AbyssTheme.Select(firstNode != null ? firstNode.gameObject : null);
        }

        private void Refresh()
        {
            mutagenText.text = GameSession.Mutagen.ToString();
            foreach (var pair in nodes)
            {
                var state = UpgradeCatalog.CanPurchase(GameSession.Data, pair.Key);
                bool owned = state == UpgradePurchaseResult.AlreadyOwned;
                // closed for now: the previous tier, a later act or a power not yet earned
                bool lockedTier = state == UpgradePurchaseResult.RequiresPreviousTier || state == UpgradePurchaseResult.RequiresLaterAct
                                  || state == UpgradePurchaseResult.RequiresPower;
                bool isCero = pair.Key.StartsWith("cero");
                pair.Value.ring.sprite = AbyssTheme.Sprite(owned ? (isCero ? "orb_energy" : "orb_health") : "orb_empty");
                pair.Value.ring.color = owned ? new Color(1, 1, 1, .8f) : Color.white;
                pair.Value.icon.color = owned ? Color.white : lockedTier ? new Color(1, 1, 1, .18f) : new Color(1, 1, 1, .6f);
                pair.Value.ring.transform.localScale = Vector3.one;
                if (vines.TryGetValue(pair.Key, out var vine))
                {
                    Color accent = isCero ? AbyssTheme.CeroAccent : AbyssTheme.KaelAccent;
                    vine.color = owned ? accent : lockedTier ? new Color(1f, 1f, 1f, .12f) : new Color(accent.r, accent.g, accent.b, .35f);
                }
            }
        }

        private void Focus(string id)
        {
            focused = id;
            var def = UpgradeCatalog.Get(id);
            if (def == null) return;
            var state = UpgradeCatalog.CanPurchase(GameSession.Data, id);
            string status = state switch
            {
                UpgradePurchaseResult.AlreadyOwned => "ADQUIRIDA",
                UpgradePurchaseResult.RequiresPreviousTier => "Requiere la mejora anterior de la rama",
                UpgradePurchaseResult.RequiresLaterAct => $"Coste {def.Cost} · Disponible desde el Acto {Roman(def.MinAct)}",
                UpgradePurchaseResult.RequiresPower => $"Coste {def.Cost} · Requiere {PowerName(def.RequiresPower)}",
                UpgradePurchaseResult.NotEnoughMutagen => $"Coste {def.Cost} · Mutágeno insuficiente",
                _ => allowPurchase ? $"Coste {def.Cost} · Pulsa para evolucionar" : $"Coste {def.Cost} · Disponible en un santuario"
            };
            detailTitle.text = $"{def.Owner.ToUpperInvariant()} · {def.Branch.ToUpperInvariant()} · {def.Name.ToUpperInvariant()}";
            detailBody.text = $"{def.Description}\n<size=80%><color=#B0A48C>{status}</color></size>";
        }

        private static string Roman(int act) => act switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", _ => act.ToString() };

        private static string PowerName(string power) => power switch
        {
            PowerIds.CeroPulse => "el Pulso infeccioso",
            PowerIds.KaelBarrier => "la Barrera de contención",
            _ => "un poder que aún no ha despertado"
        };

        private void TryBuy(string id)
        {
            Focus(id);
            if (!allowPurchase) return;
            var result = GameSession.PurchaseUpgrade(id);
            if (result == UpgradePurchaseResult.Ok)
            {
                Gameplay.Act1ProceduralAudio2D.Instance?.Play(Gameplay.Act1AudioCue2D.Pickup);
                // Persist immediately: purchases happen at a sanctuary, which is a save point.
                GameSession.Save("upgrade");
            }
            Refresh();
            Focus(id);
        }
    }

}
