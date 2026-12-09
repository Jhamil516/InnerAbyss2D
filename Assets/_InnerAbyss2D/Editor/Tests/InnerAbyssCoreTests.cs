using System.IO;
using InnerAbyss2D.Core;
using InnerAbyss2D.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace InnerAbyss2D.EditorTests
{
    /// <summary>EditMode tests for pure progression systems (no scenes are opened or modified).</summary>
    public sealed class InnerAbyssCoreTests
    {
        private string tempRoot;

        [SetUp]
        public void SetUp()
        {
            tempRoot = Path.Combine(Path.GetTempPath(), "InnerAbyssTests_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.RootOverride = tempRoot;
            GameSession.UseData(GameSaveData.CreateNew());
        }

        [TearDown]
        public void TearDown()
        {
            SaveSystem.RootOverride = null;
            GameSession.UseData(null);
            if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true);
        }

        [Test]
        public void NewSave_UsesSpecStartingValues()
        {
            var data = GameSaveData.CreateNew();
            Assert.AreEqual(3, data.maxHealth);
            Assert.AreEqual(3, data.maxEnergy);
            Assert.Contains(PowerIds.CeroPulse, data.powers);
            Assert.Contains(PowerIds.KaelBarrier, data.powers);
            Assert.IsFalse(data.powers.Contains(PowerIds.CeroInfiltration));
        }

        [Test]
        public void SaveAndLoad_RoundTripsAllSlots()
        {
            for (int slot = 0; slot < SaveSystem.SlotCount; slot++)
            {
                var data = GameSaveData.CreateNew();
                data.mutagen = 7 + slot;
                data.collected.Add("act1.mutagen.rise");
                data.markers.Add(new MapMarkerData { scene = "S", x = 1, y = 2, type = 0 });
                Assert.IsTrue(SaveSystem.Write(slot, data));
                var loaded = SaveSystem.Read(slot);
                Assert.NotNull(loaded);
                Assert.AreEqual(7 + slot, loaded.mutagen);
                Assert.Contains("act1.mutagen.rise", loaded.collected);
                Assert.AreEqual(1, loaded.markers.Count);
            }
        }

        [Test]
        public void EndingsProfile_IsGlobalAtomicAndSummarised()
        {
            Assert.AreEqual(string.Empty, EndingsProfile.Summary(), "no ending seen yet");
            Assert.IsTrue(EndingsProfile.Unlock(EndingsProfile.Kael));
            Assert.IsTrue(EndingsProfile.Unlock(EndingsProfile.Kael), "unlocking twice is harmless");
            Assert.AreEqual(1, EndingsProfile.All.Count);
            StringAssert.Contains("EL CICLO CONTINÚA", EndingsProfile.Summary());
            SaveSystem.Delete(0);
            Assert.IsTrue(EndingsProfile.Has(EndingsProfile.Kael), "deleting a slot never takes an ending away");
            Assert.IsTrue(EndingsProfile.Unlock(EndingsProfile.Cero));
            StringAssert.Contains("LA CREACIÓN", EndingsProfile.Summary());
            Assert.IsFalse(System.IO.File.Exists(EndingsProfile.FilePath + ".tmp"), "written atomically (no temp left behind)");
        }

        [Test]
        public void ForkSave_IsNeverOverwrittenByNormalSaveOrLoad()
        {
            var data = GameSaveData.CreateNew();
            data.mutagen = 5;
            Assert.IsTrue(SaveSystem.WriteFork(0, data));
            data.mutagen = 99;
            Assert.IsTrue(SaveSystem.Write(0, data));
            Assert.AreEqual(5, SaveSystem.Read(0, fork: true).mutagen);

            Assert.IsTrue(GameSession.Load(0, fromFork: true));
            GameSession.AddMutagen(10);
            Assert.IsTrue(GameSession.Save("test"));
            Assert.AreEqual(5, SaveSystem.Read(0, fork: true).mutagen, "fork file must stay untouched");
            Assert.AreEqual(15, SaveSystem.Read(0).mutagen, "loading from fork writes to the normal slot");
        }

        [Test]
        public void CorruptSave_FallsBackToBackup()
        {
            var data = GameSaveData.CreateNew();
            data.mutagen = 3;
            SaveSystem.Write(1, data);
            data.mutagen = 4;
            SaveSystem.Write(1, data); // previous file becomes .bak
            File.WriteAllText(SaveSystem.PathFor(1), "{ not json");
            var loaded = SaveSystem.Read(1);
            Assert.NotNull(loaded);
            Assert.AreEqual(3, loaded.mutagen);
        }

        [Test]
        public void Sanitize_ClampsOutOfRangeValues()
        {
            var data = GameSaveData.CreateNew();
            data.maxHealth = 99;
            data.maxEnergy = -4;
            data.energy = 50;
            data.collected = null;
            data.Sanitize();
            Assert.AreEqual(BalanceConfig.HealthCap, data.maxHealth);
            Assert.AreEqual(1, data.maxEnergy);
            Assert.AreEqual(1, data.energy);
            Assert.NotNull(data.collected);
        }

        [Test]
        public void EnergyCharge_GrantsWholeSpheresAndRespectsMax()
        {
            // energy is each protagonist's own (save v2): empty the active protagonist's reserve
            Assert.IsTrue(GameSession.TrySpendEnergy(GameSession.Energy));
            GameSession.AddEnergyCharge(1f / 3f);
            GameSession.AddEnergyCharge(1f / 3f);
            Assert.AreEqual(0, GameSession.Energy);
            GameSession.AddEnergyCharge(1f / 3f);
            Assert.AreEqual(1, GameSession.Energy);
            for (int i = 0; i < 30; i++) GameSession.AddEnergyCharge(.5f);
            Assert.AreEqual(GameSession.MaxEnergy, GameSession.Energy);
            Assert.AreEqual(0f, GameSession.EnergyCharge, 1e-4f);
            Assert.IsTrue(GameSession.TrySpendEnergy(1));
            Assert.AreEqual(GameSession.MaxEnergy - 1, GameSession.Energy);
        }

        [Test]
        public void CapacityFragments_StopAtSpecCaps()
        {
            for (int i = 0; i < 40; i++)
            {
                GameSession.IncreaseMaxHealth();
                GameSession.IncreaseMaxEnergy();
            }
            Assert.AreEqual(15, GameSession.MaxHealth);
            Assert.AreEqual(13, GameSession.MaxEnergy);
        }

        [Test]
        public void UpgradeCatalog_HasTwelveUpgradesWithSpecCosts()
        {
            Assert.AreEqual(12, UpgradeCatalog.All.Count);
            int tree = 0;
            var perAct = new int[5];
            foreach (var def in UpgradeCatalog.All)
            {
                Assert.AreEqual(def.Tier == 1 ? 4 : 8, def.Cost, def.Id);   // rebalance 2026-12-03
                tree += def.Cost;
                perAct[def.MinAct]++;
                if (def.Tier == 2) Assert.GreaterOrEqual(def.MinAct, 2, def.Id + ": no tier 2 in Act I");
            }
            Assert.AreEqual(72, tree, "the whole tree");
            Assert.AreEqual(4, perAct[1], "Act I opens four tier-1 upgrades");
            Assert.AreEqual(4, perAct[2], "Act II four more");
            Assert.AreEqual(4, perAct[3], "Act III the last four");
            int cero = 0, kael = 0;
            foreach (var def in UpgradeCatalog.All) if (def.Owner == "Cero") cero++; else kael++;
            Assert.AreEqual(6, cero);
            Assert.AreEqual(6, kael);
        }

        [Test]
        public void UpgradePurchase_RequiresTierOrderAndMutagen()
        {
            var data = GameSession.Data;
            data.flags.Add("Act3Completed");                 // story act IV: every act gate open
            data.powers.Add(PowerIds.KaelBarrier);
            data.mutagen = 20;
            Assert.AreEqual(UpgradePurchaseResult.RequiresPreviousTier, UpgradeCatalog.TryPurchase(data, "kael.combate.2"));
            Assert.AreEqual(UpgradePurchaseResult.Ok, UpgradeCatalog.TryPurchase(data, "kael.combate.1"));
            Assert.AreEqual(16, data.mutagen);
            Assert.AreEqual(UpgradePurchaseResult.AlreadyOwned, UpgradeCatalog.TryPurchase(data, "kael.combate.1"));
            Assert.AreEqual(UpgradePurchaseResult.Ok, UpgradeCatalog.TryPurchase(data, "kael.combate.2"));
            Assert.AreEqual(8, data.mutagen);
            data.mutagen = 3;
            Assert.AreEqual(UpgradePurchaseResult.NotEnoughMutagen, UpgradeCatalog.TryPurchase(data, "cero.movilidad.1"));
        }

        [Test]
        public void UpgradePurchase_RespectsStoryActAndPowers_KeepsOldPurchases()
        {
            var data = GameSession.Data;
            data.mutagen = 99;
            data.powers.Clear();   // a new game starts with the Pulse and the Barrier: take them away to see the gate
            Assert.AreEqual(1, UpgradeCatalog.StoryAct(data), "a new game is in Act I");
            // Act I: only the four tier-1 upgrades of the act; the Pulse passive waits for the Pulse
            Assert.AreEqual(UpgradePurchaseResult.RequiresLaterAct, UpgradeCatalog.TryPurchase(data, "kael.combate.1"));
            Assert.AreEqual(UpgradePurchaseResult.RequiresLaterAct, UpgradeCatalog.TryPurchase(data, "cero.supervivencia.1"));
            Assert.AreEqual(UpgradePurchaseResult.RequiresPower, UpgradeCatalog.TryPurchase(data, "cero.evolucion.1"));
            data.powers.Add(PowerIds.CeroPulse);
            foreach (var id in new[] { "cero.evolucion.1", "cero.movilidad.1", "kael.defensa.1", "kael.resistencia.1" })
                Assert.AreEqual(UpgradePurchaseResult.Ok, UpgradeCatalog.TryPurchase(data, id), id);
            Assert.AreEqual(99 - 16, data.mutagen, "Act I spends at most 16");
            Assert.AreEqual(UpgradePurchaseResult.RequiresLaterAct, UpgradeCatalog.TryPurchase(data, "cero.movilidad.2"));
            // Act II (entering it, or closing Act I)
            data.flags.Add("act1.complete");
            Assert.AreEqual(2, UpgradeCatalog.StoryAct(data));
            Assert.AreEqual(UpgradePurchaseResult.Ok, UpgradeCatalog.TryPurchase(data, "cero.movilidad.2"));
            Assert.AreEqual(UpgradePurchaseResult.RequiresLaterAct, UpgradeCatalog.TryPurchase(data, "cero.evolucion.2"));
            // Act III opens the rest; Barrera sostenida also needs the Barrier
            data.flags.Add("A3_ArrivalSeen");
            Assert.AreEqual(3, UpgradeCatalog.StoryAct(data));
            Assert.AreEqual(UpgradePurchaseResult.Ok, UpgradeCatalog.TryPurchase(data, "cero.evolucion.2"));
            Assert.AreEqual(UpgradePurchaseResult.Ok, UpgradeCatalog.TryPurchase(data, "kael.combate.1"));
            Assert.AreEqual(UpgradePurchaseResult.RequiresPower, UpgradeCatalog.TryPurchase(data, "kael.combate.2"));
            // an old save keeps what it bought under the old rules (nothing is taken away)
            var old = new GameSaveData();
            old.upgrades.Add("cero.supervivencia.2");
            old.upgrades.Add("cero.supervivencia.1");
            old.Sanitize();
            Assert.Contains("cero.supervivencia.2", old.upgrades, "bought upgrades survive the rebalance");
            Assert.AreEqual(UpgradePurchaseResult.AlreadyOwned, UpgradeCatalog.CanPurchase(old, "cero.supervivencia.2"));
        }

        [Test]
        public void MemoryCore_ConsumesFragmentsOnce()
        {
            GameSession.AddMemoryFragment();
            Assert.IsFalse(GameSession.TryActivateMemoryCore("core", 2));
            GameSession.AddMemoryFragment();
            Assert.IsTrue(GameSession.TryActivateMemoryCore("core", 2));
            Assert.AreEqual(0, GameSession.Data.memoryFragments);
            GameSession.AddMemoryFragment();
            GameSession.AddMemoryFragment();
            Assert.IsFalse(GameSession.TryActivateMemoryCore("core", 2), "a core activates only once");
        }

        [Test]
        public void MapGrid_KeysRoundTripAndRevealIsPersistentAndIdempotent()
        {
            var key = MapGrid.Key("SC_Test", new Vector2Int(-3, 7));
            Assert.IsTrue(MapGrid.TryParse(key, out var scene, out var cell));
            Assert.AreEqual("SC_Test", scene);
            Assert.AreEqual(new Vector2Int(-3, 7), cell);
            int first = MapGrid.Reveal("SC_Test", new Vector2(10f, 2f));
            Assert.Greater(first, 0);
            Assert.AreEqual(0, MapGrid.Reveal("SC_Test", new Vector2(10f, 2f)));
            Assert.IsTrue(GameSession.IsCellVisited(MapGrid.Key("SC_Test", MapGrid.CellOf(new Vector2(10f, 2f)))));
        }

        [Test]
        public void Act1Layout_ParsesWithUniqueIdsAndKnownTypes()
        {
            var layout = LevelLayout2D.Load("SC_Act1_Prototype");
            Assert.NotNull(layout, "Resources/Levels/SC_Act1_Prototype.json must load");
            Assert.AreEqual(1, layout.act);
            Assert.NotNull(layout.boss);
            Assert.AreEqual("Centinela Carmesí", layout.boss.name);
            var known = new[] { "sanctuary", "checkpoint", "mutagen", "memory", "capacity_health", "capacity_energy",
                "node_health", "node_energy", "memory_core", "npc", "blocked", "sync_node", "story", "spore_mother", "membrane_choice", "diseased_root", "threshold_guardian",
                "healing_attempt", "vein_conduit", "echo", "injection_scene", "final_snapshot", "final_threshold", "crumble", "collapse_chase", "collapse_section", "falling_hazard", "pressure_gate", "final_duel", "spit_pod", "collapse_wave" };
            var ids = new System.Collections.Generic.HashSet<string>();
            int fragments = 0, sanctuaries = 0, checkpoints = 0;
            foreach (var e in layout.entries)
            {
                CollectionAssert.Contains(known, e.type, e.id);
                if (!string.IsNullOrEmpty(e.id)) Assert.IsTrue(ids.Add(e.id), "duplicate id " + e.id);
                if (e.type == "memory") fragments++;
                if (e.type == "sanctuary") sanctuaries++;
                if (e.type == "checkpoint") checkpoints++;
            }
            Assert.GreaterOrEqual(fragments, BalanceConfig.MemoryCoreFragmentCost);
            Assert.GreaterOrEqual(sanctuaries, 1);
            Assert.GreaterOrEqual(checkpoints, 1);
            Assert.AreEqual("Aldea del Flujo", layout.AreaNameAt(52f));
        }

        [Test]
        public void SisterSword_FlagPersistsAndOldSavesKeepTheSword()
        {
            var fresh = GameSaveData.CreateNew();
            Assert.IsFalse(fresh.flags.Contains(GameSession.CeroSwordFlag), "a new game starts unarmed");
            fresh.flags.Add(GameSession.CeroSwordFlag);
            Assert.IsTrue(SaveSystem.Write(0, fresh));
            Assert.IsTrue(SaveSystem.Read(0).flags.Contains(GameSession.CeroSwordFlag), "the hand-off survives save/load");

            // a slot written before the hand-off existed, already past the meeting
            var old = GameSaveData.CreateNew();
            old.flags.Add("act1.dialogue.awakening");
            Assert.IsTrue(SaveSystem.Write(1, old));
            Assert.IsTrue(SaveSystem.Read(1).flags.Contains(GameSession.CeroSwordFlag), "migration keeps Cero armed");

            // a slot before the meeting stays unarmed
            var early = GameSaveData.CreateNew();
            Assert.IsTrue(SaveSystem.Write(2, early));
            Assert.IsFalse(SaveSystem.Read(2).flags.Contains(GameSession.CeroSwordFlag));
        }

        [Test]
        public void Act1Layout_SwordCeremonyReplacesTheOldSwordDialogue()
        {
            var layout = LevelLayout2D.Load("SC_Act1_Prototype");
            LayoutDialogue2D meeting = null;
            foreach (var d in layout.dialogues)
            {
                Assert.AreNotEqual("act1.dialogue.sister_sword", d.id, "the hand-off is part of the meeting, not a later trigger");
                if (d.id == SisterSwordCeremony2D.MeetingFlag) meeting = d;
            }
            Assert.NotNull(meeting);
            Assert.AreEqual("sister_sword", meeting.sequence);
            Assert.GreaterOrEqual(meeting.lines.Length, 6, "hand, talk, sword and combat tutorial lines");
            int gated = 0;
            foreach (var e in layout.enemies)
                if (e.requiresFlag == GameSession.CeroSwordFlag) gated++;
            Assert.GreaterOrEqual(gated, 2, "melee enemies near the start only appear once Cero is armed");
        }

        [Test]
        public void Act1Map_IsAConnectedNetworkWithLoopsShortcutsAndSecrets()
        {
            var layout = LevelLayout2D.Load("SC_Act1_Prototype");
            var rooms = new System.Collections.Generic.Dictionary<string, LayoutRoom2D>();
            foreach (var r in layout.rooms) Assert.IsTrue(rooms.TryAdd(r.id, r), "duplicate room " + r.id);
            int act1Rooms = 0, act2Rooms = 0, act3Rooms = 0, act4Rooms = 0;
            // each escape (C05, K05) is one space of the guion drawn on the map as six sections (a4c05a…f, a4k05a…f)
            var act4Spaces = new System.Collections.Generic.HashSet<string>();
            foreach (var r in rooms.Values) { if (r.area == "roots") act2Rooms++; else if (r.area == "city") act3Rooms++; else if (r.area == "sanctuary") act4Spaces.Add(r.id.StartsWith("a4c05") ? "a4c05" : r.id.StartsWith("a4k05") ? "a4k05" : r.id); else act1Rooms++; }
            act4Rooms = act4Spaces.Count;
            Assert.LessOrEqual(act4Rooms, 22, "Acto IV (Santuario del Pulso): 22 unique spaces (9 common, 6 + 6 per route, the arena)");
            Assert.LessOrEqual(act3Rooms, 25, "Acto III (Ciudad de Carne) grows by increments toward its 25 rooms");
            Assert.That(act1Rooms, Is.InRange(20, 26), "Act I with the Deep Conduits: 20-26 rooms");
            Assert.LessOrEqual(act2Rooms, 19, "Acto II (Bosque Respirante) grows by zones toward its 19 rooms");
            var adjacency = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.HashSet<string>>();
            foreach (var id in rooms.Keys) adjacency[id] = new System.Collections.Generic.HashSet<string>();
            int shortcuts = 0, secrets = 0;
            foreach (var l in layout.links)
            {
                Assert.IsTrue(rooms.ContainsKey(l.a) && rooms.ContainsKey(l.b), $"link {l.a}-{l.b} uses unknown rooms");
                adjacency[l.a].Add(l.b);
                adjacency[l.b].Add(l.a);
                if (l.kind == "shortcut") { shortcuts++; Assert.IsFalse(string.IsNullOrEmpty(l.requiresFlag), "shortcut flag " + l.a + "-" + l.b); }
                if (l.kind == "secret") secrets++;
            }
            // connected from the capsule
            var seen = new System.Collections.Generic.HashSet<string> { "pod" };
            var queue = new System.Collections.Generic.Queue<string>(seen);
            while (queue.Count > 0)
                foreach (var n in adjacency[queue.Dequeue()])
                    if (seen.Add(n)) queue.Enqueue(n);
            Assert.AreEqual(rooms.Count, seen.Count, "every room is connected");
            int edges = 0;
            foreach (var set in adjacency.Values) edges += set.Count;
            edges /= 2;
            int independentLoops = edges - rooms.Count + 1;
            Assert.GreaterOrEqual(independentLoops, 4, "not a single chain: several circuits");
            int junctions = 0;
            foreach (var set in adjacency.Values) if (set.Count >= 3) junctions++;
            Assert.GreaterOrEqual(junctions, 4, "several rooms offer a choice of routes");
            Assert.GreaterOrEqual(shortcuts, 3, "shortcuts back to earlier sectors");
            Assert.GreaterOrEqual(secrets, 2, "secrets that need future abilities");
            int secretRooms = 0;
            foreach (var r in rooms.Values) if (r.secret) secretRooms++;
            Assert.GreaterOrEqual(secretRooms, 2);
            Assert.GreaterOrEqual(layout.geometry.movers.Length, 2, "moving platforms / lift");
            Assert.GreaterOrEqual(layout.geometry.gates.Length, 3, "ability barriers");
            foreach (var area in new[] { "awakening", "conduits", "village", "barrier" })
            {
                bool found = false;
                foreach (var r in rooms.Values) found |= r.area == area;
                Assert.IsTrue(found, "the four Mar Carmesí zones are kept: " + area);
            }
        }

        [Test]
        public void ProvisionalArt_IsPresentInResources()
        {
            foreach (var name in new[] { "orb_health", "orb_energy", "orb_empty", "portrait_cero", "portrait_kael", "frame_portrait_cero",
                         "frame_portrait_kael", "boss_frame", "panel_organic", "button", "mutagen_crystal", "icon_pulse", "icon_barrier" })
                Assert.NotNull(Resources.Load<Texture2D>("UI/Abyss/" + name), name);
            foreach (var name in new[] { "sanctuary", "checkpoint", "pickup_mutagen", "pickup_memory", "npc_cell", "shield_arc", "gate_veil", "gate_dense", "gate_cyst", "mover_bladder" })
                Assert.NotNull(Resources.Load<Texture2D>("World/" + name), name);
            Assert.NotNull(Resources.Load<Font>("Fonts/Cinzel"));
            Assert.NotNull(Resources.Load<Font>("Fonts/AlegreyaSans-Regular"));
        }
    }
}
