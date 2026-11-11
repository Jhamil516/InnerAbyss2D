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
            GameSession.Data.energy = 0;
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
            foreach (var def in UpgradeCatalog.All)
                Assert.AreEqual(def.Tier == 1 ? 2 : 4, def.Cost, def.Id);
            int cero = 0, kael = 0;
            foreach (var def in UpgradeCatalog.All) if (def.Owner == "Cero") cero++; else kael++;
            Assert.AreEqual(6, cero);
            Assert.AreEqual(6, kael);
        }

        [Test]
        public void UpgradePurchase_RequiresTierOrderAndMutagen()
        {
            var data = GameSession.Data;
            data.mutagen = 10;
            Assert.AreEqual(UpgradePurchaseResult.RequiresPreviousTier, UpgradeCatalog.TryPurchase(data, "kael.combate.2"));
            Assert.AreEqual(UpgradePurchaseResult.Ok, UpgradeCatalog.TryPurchase(data, "kael.combate.1"));
            Assert.AreEqual(8, data.mutagen);
            Assert.AreEqual(UpgradePurchaseResult.AlreadyOwned, UpgradeCatalog.TryPurchase(data, "kael.combate.1"));
            Assert.AreEqual(UpgradePurchaseResult.Ok, UpgradeCatalog.TryPurchase(data, "kael.combate.2"));
            Assert.AreEqual(4, data.mutagen);
            data.mutagen = 1;
            Assert.AreEqual(UpgradePurchaseResult.NotEnoughMutagen, UpgradeCatalog.TryPurchase(data, "cero.movilidad.1"));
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
                "node_health", "node_energy", "memory_core", "npc", "blocked" };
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
        public void ProvisionalArt_IsPresentInResources()
        {
            foreach (var name in new[] { "orb_health", "orb_energy", "orb_empty", "portrait_cero", "portrait_kael", "frame_portrait_cero",
                         "frame_portrait_kael", "boss_frame", "panel_organic", "button", "mutagen_crystal", "icon_pulse", "icon_barrier" })
                Assert.NotNull(Resources.Load<Texture2D>("UI/Abyss/" + name), name);
            foreach (var name in new[] { "sanctuary", "checkpoint", "pickup_mutagen", "pickup_memory", "npc_cell", "shield_arc" })
                Assert.NotNull(Resources.Load<Texture2D>("World/" + name), name);
            Assert.NotNull(Resources.Load<Font>("Fonts/Cinzel"));
            Assert.NotNull(Resources.Load<Font>("Fonts/AlegreyaSans-Regular"));
        }
    }
}
