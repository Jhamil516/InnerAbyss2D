using System.Collections.Generic;
using InnerAbyss2D.Core;
using UnityEngine;

namespace InnerAbyss2D.Gameplay
{
    /// <summary>
    /// TEMPORARY · testing aid (2026-11-25, requested by the user «por el momento»): start a test game at the beginning of any
    /// act or at a key moment of the Act IV. It always uses the test slot (<see cref="SaveSystem.DebugSlot"/>), never one of
    /// the player's slots: the story of the earlier acts is marked as lived (the same flags the automated tests use), the
    /// abilities and powers of those acts are unlocked and the game wakes at the chosen point. Remove before release.
    /// </summary>
    public static class ActSelect2D
    {
        public sealed class StartPoint
        {
            public string Id, Title, Detail;
            public int Act;
            public Vector2 Position;
            public bool HasPosition = true;
            /// <summary>null before D2; "cero" / "kael" after it.</summary>
            public string Route;
            public string[][] FlagGroups;
        }

        private const string Scene = "SC_Act1_Prototype";

        private static readonly string[] Act1Done =
        {
            "act1.dialogue.alone", GameSession.CeroSwordFlag, SisterSwordCeremony2D.MeetingFlag, "act1.coop.first_steps", Synchrony2D.UnlockFlag,
            "act1.reveal.heart", "act1.boss.crimson_sentinel", "act1.complete",
            // the act's objectives (Resources/Levels objectives.doneFlag): without them the HUD kept "Llega a la Aldea del Flujo"
            "act1.dialogue.village", "act1.npc.daren", "act1.dialogue.conduits_enter", "act1.conduits.flow_restored",
            "act1.dialogue.village_return", "act1.barrier.stabilized"
        };

        private static readonly string[] Act2Done =
        {
            "act2.entered", "act2.mirador", "ability.double_jump", "act2.synchrony_solved", "act2.boss.spore_mother", "act2.boss_defeated", "act2.complete",
            "act2.rest.first"
        };

        private static readonly string[] Act3Done =
        {
            "A3_ArrivalSeen", "A3_CityEntryAuthorized", "A3_CityHubVisited", "ability.triple_jump", "A3_GuardianDefeated", "act3.boss.threshold_guardian",
            "A3_OriginRevealed", "A3_HealingAttemptDisasterComplete", "A3_CityAftermathSeen", "A3_ExitConversationSeen", "Act3Completed",
            "A3_ClinicVisited", "A3_LabEntranceOpen", "act3.gate.sample_sphincter", "A3_ArchiveFragmentsRead", "act3.gate.threshold",
            "A3_AfterTruthDialogue",
            // the return to the Aldea del Flujo (2026-12-07): the vein, the scene with Luma and Daren, the way back
            "act3.conduit.village", "A3_VillageReturnSeen", "act3.conduit.village_back"
        };

        private static readonly string[] Act4CommonDone =
        {
            "Act4Entered", "A4_VeinsEchoSeen", "SisterBladesEchoSeen", "A4_PulseWaitSeen", "EchoVillageSeen", "EchoForestSeen", "EchoInfirmarySeen",
            "A4_LastSyncTalkSeen", "act4.lift.ventricle", "act4.seal.diastole", "act4.seal.systole", "act4.gate.last_sync", "LastSyncGateOpen",
            "KaelInjectionDiscovered", "KaelInjected", "A4_CannotSaveSameWay"
        };

        private static readonly string[] CeroRoute = { "FinalChoiceAvailable", "PreFinalChoiceSnapshot", "A4_TwoThresholdsSeen", "FinalRouteCero", "FinalChoiceCommitted", "FinalSeparationDone" };
        private static readonly string[] KaelRoute = { "FinalChoiceAvailable", "PreFinalChoiceSnapshot", "A4_TwoThresholdsSeen", "FinalRouteKael", "FinalChoiceCommitted", "FinalSeparationDone" };
        private static readonly string[] CeroChaseDone = { "A4C_ConduitSeen", "A4C_SpineSeen", "act4.c01.veil_a", "act4.c01.veil_b", "act4.c04.rupture_wall", "act4.chase.green" };
        private static readonly string[] KaelChaseDone = { "A4K_ContainmentSeen", "A4K_ColumnsSeen", "act4.k04.crust", "act4.k04.anchor", "act4.chase.cyan" };
        private static readonly string[] CeroBeforeEscape = { "A4C_ConduitSeen", "A4C_SpineSeen", "act4.c01.veil_a", "act4.c01.veil_b", "act4.c04.rupture_wall" };
        private static readonly string[] KaelBeforeEscape = { "A4K_ContainmentSeen", "A4K_ColumnsSeen", "act4.k04.crust", "act4.k04.anchor" };

        public static readonly StartPoint[] Points =
        {
            new StartPoint { Id = "act1", Act = 1, Title = "ACTO I · MAR CARMESÍ", Detail = "Desde el principio (prólogo incluido)", HasPosition = false, FlagGroups = new string[0][] },
            new StartPoint { Id = "act2", Act = 2, Title = "ACTO II · BOSQUE RESPIRANTE", Detail = "Entrada del Bosque", Position = new Vector2(90f, -3.15f),
                             FlagGroups = new[] { Act1Done } },
            new StartPoint { Id = "act3", Act = 3, Title = "ACTO III · CIUDAD DE CARNE", Detail = "Llegada a la Ciudad", Position = new Vector2(310.6f, 27.2f),
                             FlagGroups = new[] { Act1Done, Act2Done } },
            new StartPoint { Id = "act4", Act = 4, Title = "ACTO IV · SANTUARIO DEL PULSO", Detail = "Umbral de la Ciudad Herida (IV00)", Position = new Vector2(658.2f, 37.8f),
                             FlagGroups = new[] { Act1Done, Act2Done, Act3Done } },
            new StartPoint { Id = "act4.thresholds", Act = 4, Title = "ACTO IV · DOS UMBRALES", Detail = "Justo antes de la decisión D2 (IV08)", Position = new Vector2(830.4f, 37.8f),
                             FlagGroups = new[] { Act1Done, Act2Done, Act3Done, Act4CommonDone } },
            new StartPoint { Id = "act4.cero", Act = 4, Title = "ACTO IV · RUTA DE CERO", Detail = "C01, tras elegir a Cero", Position = new Vector2(855.6f, 45.8f), Route = "cero",
                             FlagGroups = new[] { Act1Done, Act2Done, Act3Done, Act4CommonDone, CeroRoute } },
            new StartPoint { Id = "act4.kael", Act = 4, Title = "ACTO IV · RUTA DE KAEL", Detail = "K01, tras elegir a Kael", Position = new Vector2(855.2f, 37.8f), Route = "kael",
                             FlagGroups = new[] { Act1Done, Act2Done, Act3Done, Act4CommonDone, KaelRoute } },
            new StartPoint { Id = "act4.escape.cero", Act = 4, Title = "ACTO IV · HUIDA DE CERO", Detail = "C05, el Derrumbe Verde (tramos A–F)", Position = new Vector2(925.0f, 53.8f), Route = "cero",
                             FlagGroups = new[] { Act1Done, Act2Done, Act3Done, Act4CommonDone, CeroRoute, CeroBeforeEscape } },
            new StartPoint { Id = "act4.escape.kael", Act = 4, Title = "ACTO IV · HUIDA DE KAEL", Detail = "K05, el Derrumbe Cian (tramos A–F)", Position = new Vector2(929.6f, 35.8f), Route = "kael",
                             FlagGroups = new[] { Act1Done, Act2Done, Act3Done, Act4CommonDone, KaelRoute, KaelBeforeEscape } },
            new StartPoint { Id = "act4.duel.cero", Act = 4, Title = "ACTO IV · DUELO (CERO)", Detail = "Antesala de la Espada, antes de B01", Position = new Vector2(1062.0f, 37.8f), Route = "cero",
                             FlagGroups = new[] { Act1Done, Act2Done, Act3Done, Act4CommonDone, CeroRoute, CeroChaseDone } },
            new StartPoint { Id = "act4.duel.kael", Act = 4, Title = "ACTO IV · DUELO (KAEL)", Detail = "Último Respiro, antes de B01", Position = new Vector2(992.5f, 37.8f), Route = "kael",
                             FlagGroups = new[] { Act1Done, Act2Done, Act3Done, Act4CommonDone, KaelRoute, KaelChaseDone } },
        };

        /// <summary>Capacity pickups of each act (Resources/Levels entries capacity_health / capacity_energy).</summary>
        private static readonly (string id, int act, bool health)[] Capacities =
        {
            ("act1.capacity.health1", 1, true), ("act1.capacity.health2", 1, true), ("act1.capacity.energy1", 1, false),
            ("act2.capacity.silent", 2, true), ("act2.capacity.echo", 2, false),
            ("act3.capacity.keys", 3, true), ("act3.capacity.tower", 3, false)
        };

        public static StartPoint Find(string id)
        {
            foreach (var p in Points) if (p.Id == id) return p;
            return null;
        }

        /// <summary>
        /// Prepares the test slot for <paramref name="point"/> (D1: <paramref name="regenerate"/> chooses «regenerar» or
        /// «contener» from the Act III on) and returns the scene to load. The player's own slots are never touched.
        /// </summary>
        public static string Prepare(StartPoint point, bool regenerate)
        {
            GameSession.StartNew(SaveSystem.DebugSlot);
            var data = GameSession.Data;
            data.sceneName = Scene;
            data.act = point.Act;
            foreach (var group in point.FlagGroups)
                foreach (var f in group) GameSession.SetFlag(f);
            if (point.Act >= 3)
            {
                GameSession.SetFlag(regenerate ? MembraneChoice2D.RegenerateFlag : MembraneChoice2D.ContainFlag);
                GameSession.SetFlag(regenerate ? MembraneChoice2D.RegeneratedMembraneFlag : MembraneChoice2D.ContainedMembraneFlag);
                data.decisionActII = regenerate ? 0 : 1;
            }
            foreach (var id in PowerIds.Cero) if (PowerIds.UnlockAct(id) < point.Act || PowerIds.UnlockAct(id) <= 1) GameSession.UnlockPower(id);
            foreach (var id in PowerIds.Kael) if (PowerIds.UnlockAct(id) < point.Act || PowerIds.UnlockAct(id) <= 1) GameSession.UnlockPower(id);
            // the capacities a playthrough has found by then: starting Act IV with the opening 3 health made the final duel
            // a matter of three hits
            foreach (var (id, act, health) in Capacities)
                if (act < point.Act && GameSession.MarkCollected(id))
                {
                    if (health) GameSession.IncreaseMaxHealth();
                    else GameSession.IncreaseMaxEnergy();
                }
            if (point.HasPosition)
            {
                if (point.Route != null)
                {
                    // the protected pre-decision snapshot exists too, so «Revive la decisión» works from a route
                    var fork = data.Clone();
                    fork.flags.RemoveAll(f => f == FinalRoute2D.CommittedFlag || f == FinalRoute2D.CeroFlag || f == FinalRoute2D.KaelFlag
                                              || f == FinalRoute2D.SeparationFlag || f.StartsWith("A4C_") || f.StartsWith("A4K_") || f.StartsWith("act4.chase")
                                              || f.StartsWith("act4.c0") || f.StartsWith("act4.k0"));
                    fork.decisionActIV = -1;
                    fork.hasRespawn = true;
                    fork.respawnId = "dev.thresholds";
                    fork.respawnX = 831f;
                    fork.respawnY = 37.8f;
                    SaveSystem.WriteFork(SaveSystem.DebugSlot, fork);
                    data.decisionActIV = point.Route == "kael" ? 1 : 0;
                }
                GameSession.SetPersistentRespawn(Scene, "dev." + point.Id, point.Position);
            }
            GameSession.Save("dev." + point.Id);
            GameSession.PendingSpawnFromSave = point.HasPosition;
            return Scene;
        }
    }
}
