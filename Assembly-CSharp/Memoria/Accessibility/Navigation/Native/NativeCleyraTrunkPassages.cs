using System;
using System.Linq;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const string CleyraBridge = "field:1010:FBG_N18_GTRE_MAP370_GT_DUN_7";
        private const string CleyraFork = "field:1011:FBG_N18_GTRE_MAP371_GT_DUN_8";
        private const string CleyraSplitRoom = "field:1012:FBG_N18_GTRE_MAP372_GT_DUN_9";
        private const string CleyraLeverRoom = "field:1013:FBG_N18_GTRE_MAP373_GT_DUN_A";
        private const string CleyraWhirlpools = "field:1014:FBG_N18_GTRE_MAP374_GT_DUN_B";
        private const int CleyraLeverMilestone = 4700;

        private static bool? ReadCleyraLeverPulled(NavigationContext context)
        {
            if (!context.CanControl || context.StoryProgress < 4660 || context.StoryProgress >= CleyraLeverMilestone)
                return null;
            var globals = FF9StateSystem.EventState.gEventGlobal;
            if (globals == null || globals.Length <= 482 || (globals[482] & 0xc0) != 0xc0)
                return null;
            // The stock sandfall and door bits share this byte with the fork lever (G1[3861]).
            return (globals[482] & 0x20) != 0;
        }

        private static NavigationTarget CleyraExit(CatalogResult catalog, EventEngine engine, int uid, int destination,
            string script, string label = null)
        {
            if (!(engine.GetObjUID(uid) is Quad quad) || !ReviewedStockEntry(quad, uid, script))
                return null;
            var exit = catalog.Targets.FirstOrDefault(target => target.PhysicalIdentity.Kind == TargetKind.FieldExit &&
                target.PhysicalIdentity.NativeId == uid && target.ApproachCandidates?.Length > 0 &&
                target.NextFields != null && Array.IndexOf(target.NextFields, destination) >= 0);
            if (exit != null && label != null)
                exit.Label = label;
            return exit;
        }

        private static bool? OnCleyraLeverSide(NavigationContext context, int leverSide, int otherSide)
        {
            var mesh = ReadGeometryForStory(context);
            var support = mesh?.Find(mesh.ActiveTriangle);
            if (support == null || !mesh.Permitted(support) || !support.Contains(context.Position) ||
                Math.Abs(support.Height(context.Position) - context.Position.Y) > 1)
                return null;
            var connected = FieldActorApproaches.Connected(mesh);
            bool leverReachable = connected.Contains(leverSide);
            bool otherReachable = connected.Contains(otherSide);
            return leverReachable == otherReachable ? (bool?)null : leverReachable;
        }

        private static bool AppendCleyraPassage(NavigationContext context, CatalogResult catalog, NavigationTarget exit, string instruction)
        {
            // The reviewed passage can be absent during a scrolling transition.
            // Keep Story quiet until it is presented so the room graph cannot request another doorway.
            if (exit != null)
                catalog.Targets.Add(StoryTargetCatalog.Wrap(context, CleyraLeverMilestone, exit, instruction));
            return true;
        }

        private static bool ReadCleyraWhirlpoolPassage(NavigationContext context, CatalogResult catalog, EventEngine engine, FieldMap field, Actor player)
        {
            if (!ReviewedPromptScene(context, engine, field, player, 17,
                "6e71c7ae700169cb15bf3bdc7995035666fea0cb9c0eb756a0a19ff11f90d0be",
                "fb9123a863c3b091edd6505fcd05c6a5944c3e49fb8e9c52b2c587e6c93327f2",
                "5b270c25b8ff353eca321b47ad6da413b6f9f370db6a5481b29075cf3717149a", 98) ||
                !ReviewedStockEntry(engine.GetObjUID(10), 10, "5a05e9513a8b9237657b1dad29ac647bdc8cbe1bf57086f8f95a32302db9ae3b") ||
                !ReviewedStockEntry(engine.GetObjUID(11), 11, "12646f6a97bb8a6bee46c5a2bf7782ffb459a0cdeffbec3948997fbdfec6569d") ||
                !ReviewedStockEntry(engine.GetObjUID(12), 12, "6f6e567db7b5511a426176c9f24bf538eedb3e1b575361856309eb567a5962d2"))
                return false;

            // These are the supported triangles inside the clear west exit
            // landing at the stock body radius. The east path meets the sand.
            int triangle = player.fieldMapActorController.activeTri;
            if (triangle >= 0 && triangle <= 3)
                return AppendCleyraPassage(context, catalog,
                    CleyraExit(catalog, engine, 15, 1015, "a7f800957cf5aab3504638dbdbe836fae74b5ffc49a456f1d0397d7d13d3f8fd"),
                    "Continue through the west passage toward the settlement");

            catalog.Targets.Add(StoryTargetCatalog.Information(context, CleyraLeverMilestone, "Cross the whirlpool room",
                "Head toward the west passage. If the sand catches you, face the far side and tap Confirm repeatedly to jump free. Use Story again on the west landing."));
            return true;
        }

        internal static bool ReviewCleyraTrunkPassages(NavigationContext context, CatalogResult catalog)
        {
            string map = context.LogicalMapKey;
            if (map != CleyraBridge && map != CleyraFork && map != CleyraSplitRoom && map != CleyraLeverRoom && map != CleyraWhirlpools)
                return false;
            var leverState = ReadCleyraLeverPulled(context);
            if (!leverState.HasValue)
                return false;
            bool leverPulled = leverState.Value;
            var engine = NativeSceneReferences.Read<EventEngine>();
            var player = engine?.GetControlChar() as Actor;
            var field = player?.fieldMapActorController?.fieldMap;

            switch (map)
            {
                case CleyraBridge:
                    if (!ReviewedPromptScene(context, engine, field, player, 5,
                        "32ee12f1953af6d018d256707a68864c0ab1828a65b6e3caf55c0c91aca16dc4",
                        "2b8fb222f2fb504839fa90b39de2a8de9523286e88ac650a7687ff328f95acc5",
                        "8ca644fccbfd05fd782feb3d67593eaca06029a5dd5f5c30fda49f29bb3bd7af", 98))
                        return false;
                    return AppendCleyraPassage(context, catalog,
                        CleyraExit(catalog, engine, 3, 1011, "222070a15eec6b9b7d613284a4ae66832951f8328d2e8942e7a573bc01c04b9e"),
                        "Cross the bridge to Tree Trunk, Area 8");

                case CleyraFork:
                    if (!ReviewedPromptScene(context, engine, field, player, 12,
                        "972a2b5f1c187ce0ab8b8a011c42ab3b76dabd87e477402d9cc5bebd139cdca0",
                        "09beb9c493c39abd50fa400b004aa99becc8661edd77c4ccf66bb05af9a4dc48",
                        "bce534544e94296730a0b613696be4b30177c3c204bd12db6335666c0957f2d4", 98))
                        return false;
                    var sandPassage = CleyraExit(catalog, engine, 9, 1012, "836c5e30e98b93ea9492a292829b818047cdbc9222d9a7d385e6f8558ca00ed1",
                        "Passage to the sandfall side of Tree Trunk, Area 9");
                    var leverPassage = CleyraExit(catalog, engine, 10, 1012, "cfd55c0238cb5d1529a1e4efa64516d28337b457ec58b53ca7e79049d8db7422",
                        "Passage to the lever side of Tree Trunk, Area 9");
                    return leverPulled
                        ? AppendCleyraPassage(context, catalog, sandPassage, "Take the sandfall passage toward the whirlpool room")
                        : AppendCleyraPassage(context, catalog, leverPassage, "Take the lever-side passage to Tree Trunk, Area 9");

                case CleyraSplitRoom:
                    if (!ReviewedPromptScene(context, engine, field, player, 15,
                        "237311ccf47545b62ac87e8589a67f8d2cc8e696b1a2e3ab9b05a0612a28f98b",
                        "aaddb0abddb9bd6a16410cea58c13aad558627188b120b753b4fa56e124bcd24",
                        "1b1c0dab95e8f092df0f2854d261a17127a0411d0db1206a02f0a27e86b4859a", 98))
                        return false;
                    CleyraExit(catalog, engine, 10, 1013, "b805fc7dc72f1bc301cfeb7d406439dedd215336f139a9e134b737f7c1aa8769",
                        "Passage to the ledge in Tree Trunk, Area 10");
                    var lever = CleyraExit(catalog, engine, 11, 1013, "d130cf18a89a8ea853fcf0e4fe2f3fc865f8ebd39e39c6d8c1a5a847cbdca5f6",
                        "Passage to the sand fork lever in Tree Trunk, Area 10");
                    bool? leverSide = OnCleyraLeverSide(context, 21, 205);
                    if (!leverSide.HasValue)
                        return true;
                    if (leverSide.Value)
                        return leverPulled
                            ? AppendCleyraPassage(context, catalog,
                                CleyraExit(catalog, engine, 13, 1011, "f8bfcd3e12466d0e206153d8ab4f44174bf19b2f8dbe9b2c46491ff64d642cff"),
                                "Return to Tree Trunk, Area 8 for the path to the whirlpools")
                            : AppendCleyraPassage(context, catalog, lever, "Enter Tree Trunk, Area 10 on the lever side");
                    return leverPulled
                        ? AppendCleyraPassage(context, catalog,
                            CleyraExit(catalog, engine, 9, 1014, "aa56527d795d87208d036779ec662137bc89fa066d23b8fa3a25d29838a21bb2"),
                            "Continue to the whirlpool room")
                        : AppendCleyraPassage(context, catalog,
                            CleyraExit(catalog, engine, 12, 1011, "ac603a4be187a1a2bb26b27c81040cf072980a773b5edd6be77da2e564809b47"),
                            "Return to Tree Trunk, Area 8 and take the passage to the lever side");

                case CleyraWhirlpools:
                    return leverPulled && ReadCleyraWhirlpoolPassage(context, catalog, engine, field, player);

                default:
                    if (!ReviewedPromptScene(context, engine, field, player, 8,
                        "b9481d149f416c4e0f032c00d7442850d23d9eed2a5d100cd96b51f222d25347",
                        "b9576917b4be4eb236ff9f2a87821197c47261b4026fd0ca56baa7f8cfc9e0ec",
                        "9f29dd1655bbfb1912b9c0be6fe97822375f2ff77762efaac68cbb451ca6079d", 98))
                        return false;
                    bool? atLever = OnCleyraLeverSide(context, 40, 5);
                    if (!atLever.HasValue)
                        return true;
                    if (atLever.Value && !leverPulled)
                        return false;
                    var back = atLever.Value
                        ? CleyraExit(catalog, engine, 7, 1012, "3acba0e126014d25c8cb493056257c01ad3c01a2435febed1749856a6e98a841")
                        : CleyraExit(catalog, engine, 6, 1012, "9c9addc27fa5020472cb710be2723a84a077b175e5ace783f2b5785998786eeb");
                    string instruction = leverPulled ? "Return to Tree Trunk, Area 9 toward the whirlpool room" :
                        "Return to Tree Trunk, Area 9 to reach the lever by the other passage";
                    return AppendCleyraPassage(context, catalog, back, instruction);
            }
        }
    }
}
