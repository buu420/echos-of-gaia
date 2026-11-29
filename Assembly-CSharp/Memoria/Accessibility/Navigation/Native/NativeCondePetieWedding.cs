using System;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const int CondeAskAboutPassage = 6240;
        private const int CondeFindHighPriest = 6250;
        private const int CondeReturnToWatchmen = 6260;
        private const int CondeGateOpen = 6270;
        private const int CondeReachMountainPath = 6300;
        private const string CondeWatchmensGate = "field:1504:FBG_N28_CDPT_MAP484_CP_EXT_0";
        private const string CondeShrineDirector = "a4f7f56c065e16009e57aa023930c134da265309858a894f079b61de645facfb";
        private const string CondeStepsDirector = "a17698e5219d9308a3e43fd3e431879723329518893554781ea4cbce8cd05875";
        private const string CondeShamis = "a310f7cbb8cbe6bb18739982ff80c806738578f62e4e722d0a3070ce75796da4";
        private const string CondeDavid = "11d612f6c88310dfc80f6039ab19b5292f5f03d18958919d012a7a1ee62f5fa7";

        internal static bool ReviewCondePetieWedding(NavigationContext context, CatalogResult catalog)
        {
            if (context == null || !context.CanControl || !context.Foreground) return false;
            int scenario = context.StoryProgress;
            if (scenario != CondeAskAboutPassage && scenario != CondeFindHighPriest &&
                scenario != CondeReturnToWatchmen && scenario != CondeGateOpen)
                return false;

            var engine = NativeSceneReferences.Read<EventEngine>();
            if (engine == null || engine.gMode != 1 || !engine.GetUserControl() ||
                !(engine.GetControlChar() is Actor player) || player.uid != context.PlayerIdentity || player.model != 98)
                return false;

            int milestone = scenario == CondeGateOpen ? CondeReachMountainPath : scenario + 10;
            switch (context.LogicalMapKey)
            {
                case CondeEntrance:
                    return AppendCondeWeddingExit(context, catalog, engine, milestone, 4, 1501,
                        "d5a188f8d128d898a8eac2f4c21bdbc55475bdf60ce0161596f323e8fbedac43", "Enter Conde Petie");
                case CondeFirstCorridor:
                    return AppendCondeWeddingExit(context, catalog, engine, milestone, 9, 1507,
                        "f8bc49970663fe2fc70f7f1315ad7b3b3b0d83f99bf2840ab60937381cb1fe39", "Go to the inn stairs");
                case CondeSecondCorridor:
                    return AppendCondeWeddingExit(context, catalog, engine, milestone, 13, 1509,
                        "158fb3493adf30361ecaf76110fc335182d11719c6d7bb84f3188a5e8b1fdcce", "Go to the item shop");
                case CondeInn:
                    return AppendCondeWeddingTarget(context, catalog, milestone, CondeInnExit(context, catalog, engine),
                        "Leave the inn for the stairs");
                case CondeSteps:
                    if (scenario == CondeFindHighPriest)
                        return AppendCondeWeddingTalk(context, catalog, engine, milestone, 3, 564, CondeDavid, CondeStepsDirector,
                            "Talk to the high priest by the inn", "Follow the stairs down toward the inn. Use Story again along the landing.");
                    return AppendCondeWeddingExit(context, catalog, engine, milestone, 9, 1505,
                        "aa1e410ba33f5335637e48c219f34827b29db56ae1cb7bdec9344d67ccc92e34", "Climb the stairs to the shrine");
                case CondeShrine:
                    return ReviewCondeWeddingShrine(context, catalog, engine, milestone);
                case CondeItemShop:
                    if (scenario <= CondeFindHighPriest)
                        return AppendCondeWeddingExit(context, catalog, engine, milestone, 6, 1505,
                            "e5543bab01b7c3c1cd818b9bb80e3dd4cfb1a46602c19773a9b93b9a05a31a55",
                            scenario == CondeFindHighPriest ? "Go through the shrine toward the inn stairs" : "Go upstairs to the shrine");
                    // At 6260 the same doorway enters the watchmen's scene via the weapon shop.
                    return AppendCondeWeddingExit(context, catalog, engine, milestone, 5, 1503,
                        "ac3007105d760cc367adcde91682c923cd4d26d4471ef4e7165dce84296fc0c9",
                        scenario == CondeReturnToWatchmen ? "Return to the watchmen through the weapon shop" : "Go to the weapon shop toward the gate");
                case CondeWeaponShop:
                    return ReviewCondeWeddingWeaponShop(context, catalog, engine, player, milestone);
                case CondeWatchmensGate:
                    return scenario == CondeGateOpen && AppendCondeWeddingExit(context, catalog, engine, milestone, 6, 1550,
                        "cfea3b10b0f0605609b0af7f6ecf67722e504c7a75923e6ef59d3f51bc01248c", "Leave through the gate for the Mountain Path");
                default:
                    return false;
            }
        }

        private static bool ReviewCondeWeddingShrine(NavigationContext context, CatalogResult catalog, EventEngine engine, int milestone)
        {
            switch (context.StoryProgress)
            {
                case CondeAskAboutPassage:
                    return AppendCondeWeddingTalk(context, catalog, engine, milestone, 5, 268, CondeShamis, CondeShrineDirector,
                        "Ask the shrine gatekeeper about the passage", "Follow the shrine walkway toward the gatekeeper. Use Story again as you approach.");
                case CondeFindHighPriest:
                    return AppendCondeWeddingExit(context, catalog, engine, milestone, 9, 1507,
                        "9bc547afdee2c7876d0781a524e5491b51e3459c6f2f5650b6c6adbbe0281b91", "Go down the stairs to find the high priest");
                case CondeReturnToWatchmen:
                    return AppendCondeWeddingExit(context, catalog, engine, milestone, 10, 1509,
                        "61b5bd133ceaaa6c56c7d7fff24beb8eb8b87078b320fdbb977a91b7eb080462", "Go downstairs to the item shop toward the watchmen");
                case CondeGateOpen:
                    return AppendCondeWeddingExit(context, catalog, engine, milestone, 11, 1504,
                        "a78f88a59f099978c946b25fa0377586d1a116a6fa0f688b2f08a16760b72f2d", "Take the shrine passage to the open gate");
                default:
                    return false;
            }
        }

        private static bool ReviewCondeWeddingWeaponShop(NavigationContext context, CatalogResult catalog, EventEngine engine,
            Actor player, int milestone)
        {
            if (context.StoryProgress == CondeGateOpen)
                return AppendCondeWeddingExit(context, catalog, engine, milestone, 8, 1504,
                    "c21df93af97e462b4b9c3fe703e168b3252fd90bbad825cf4e8f8b63b4cd026b", "Take the weapon shop passage to the open gate");

            bool blocked = CondeWatchmenBlockPassage(context, catalog, engine, player);
            if (context.StoryProgress == CondeAskAboutPassage && blocked)
            {
                var watchman = CondeTalkTarget(catalog, 4);
                var other = CondeTalkTarget(catalog, 5);
                if (other != null && (watchman == null ||
                    NavigationPoint.Distance(context.Position, other.Position) < NavigationPoint.Distance(context.Position, watchman.Position)))
                    watchman = other;
                if (watchman != null)
                    return AppendCondeWeddingTarget(context, catalog, milestone, watchman, "Ask the watchman blocking the passage");
            }

            bool afterCeremony = context.StoryProgress == CondeReturnToWatchmen;
            string instruction = afterCeremony ? "Return to the item shop to approach the watchmen again" :
                "Return through the item shop toward the shrine";
            if (blocked) instruction = "The watchmen are blocking the passage. " + instruction;
            return AppendCondeWeddingExit(context, catalog, engine, milestone, 9, 1509,
                "a6b5da51c00dbaf609312e758b6fe2280922c5af336e19327fdd5261fefbd223", instruction);
        }

        private static bool AppendCondeWeddingTalk(NavigationContext context, CatalogResult catalog, EventEngine engine,
            int milestone, int uid, int model, string actorScript, string directorScript, string instruction, string approachHelp)
        {
            if (!ReviewedStockEntry(engine.GetObjUID(0), 0, directorScript) ||
                !(engine.GetObjUID(uid) is Actor actor) || actor.model != model || !ReviewedStockEntry(actor, uid, actorScript))
                return false;

            // Talking to the priest by the stairs begins the scripted scene at the altar.
            if (!AppendCondeWeddingTarget(context, catalog, milestone, CondeTalkTarget(catalog, uid), instruction))
                catalog.Targets.Add(StoryTargetCatalog.Information(context, milestone, "Explore the walkway", approachHelp));
            return true;
        }

        private static bool AppendCondeWeddingExit(NavigationContext context, CatalogResult catalog, EventEngine engine,
            int milestone, int uid, int destination, string hash, string instruction)
        {
            return AppendCondeWeddingTarget(context, catalog, milestone, CondeExit(catalog, engine, uid, destination, hash), instruction);
        }

        private static bool AppendCondeWeddingTarget(NavigationContext context, CatalogResult catalog, int milestone,
            NavigationTarget target, string instruction)
        {
            if (target == null) return false;
            catalog.Targets.Add(StoryTargetCatalog.Wrap(context, milestone, target, instruction));
            return true;
        }
    }
}
