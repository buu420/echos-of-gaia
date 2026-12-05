using System;
using System.Collections.Generic;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const int PalaceLights = 9825;
        private const int PalaceBoss = 9830;
        private const string PalaceTopLevel = "field:2222:FBG_N38_SDPL_MAP657_SP_MBS_0";
        private static readonly ReviewedStoryPrompt PalaceAltar = new ReviewedStoryPrompt
        {
            Uid = 5,
            Script = "b5485c0dce99e182a996fb14e8a30bf0aaaafb9cc37874d3e2c4b3ccd2e2c8fb",
            Background = "f9f44ff6e14dba2fa2ee40fb7f774341b03c6259c9747f780e598cc615f8abbe",
            Support = new[] { 37, 38, 39 },
            WaitForTouch = true
        };

        internal static bool ReviewDesertPalacePassages(NavigationContext context, CatalogResult catalog)
        {
            if (context.StoryProgress < PalaceLights || context.StoryProgress >= PalaceBoss)
                return false;

            int map = FF9StateSystem.Common.FF9.fldMapNo;
            if (map != 2215 && map != 2217 && map != 2220 && map != 2221 && map != 2222)
                return false;
            var engine = NativeSceneReferences.Read<EventEngine>();
            var field = (engine?.GetControlChar() as Actor)?.fieldMapActorController?.fieldMap;
            if (!IsPalaceWalkmesh(context, engine, field, map))
                return false;

            var mesh = ReadGeometryForStory(context);
            var standing = mesh?.Find(mesh.ActiveTriangle);
            if (standing == null || !mesh.Permitted(standing) || !standing.Contains(context.Position) ||
                Math.Abs(standing.Height(context.Position) - context.Position.Y) > 1)
                return false;

            byte[] globals = FF9StateSystem.EventState.gEventGlobal;
            bool Lit(int bit) => PalaceLightIsLit(globals, bit);
            bool libraryPair = Lit(3564) && !Lit(3563);
            bool farPair = Lit(3562) && !Lit(3561);
            bool shadowStairsOpen = libraryPair && farPair;
            bool topLevelLit = PalaceAltarIsLit(globals);
            var connected = FieldActorApproaches.Connected(mesh);
            if (map == 2220)
            {
                // The bookshelf covers these openings until its own candle
                // raises it. The glass-side passage opens with the landing light.
                for (int index = catalog.Targets.Count - 1; index >= 0; index--)
                {
                    var id = catalog.Targets[index].PhysicalIdentity;
                    if (id.Kind == TargetKind.FieldExit &&
                        (id.NativeId == 10 && !Lit(3570) || id.NativeId == 11 && !Lit(3569) ||
                         id.NativeId == 12 && !Lit(3568) || id.NativeId == 13 && !Lit(3566)))
                        catalog.Targets.RemoveAt(index);
                }
            }
            var exits = new Dictionary<int, NavigationTarget>();
            var objects = new Dictionary<int, NavigationTarget>();
            foreach (var target in catalog.Targets)
            {
                var identity = target.PhysicalIdentity;
                if (identity.Kind == TargetKind.FieldExit && target.Category == NavigationCategory.Exits)
                {
                    int uid = identity.NativeId;
                    string closed = ClosedPassage(uid);
                    target.ApproachCandidates = closed == null
                        ? OnPalaceLanding(target.ApproachCandidates, mesh, connected)
                        : new NavigationPoint[0];
                    if (target.ApproachCandidates.Length == 0)
                    {
                        target.DestinationApproaches = null;
                        target.Availability = closed ?? "No walkable approach from this landing";
                        continue;
                    }
                    if (target.DestinationApproaches != null)
                    {
                        var byDestination = new Dictionary<int, NavigationPoint[]>();
                        foreach (var pair in target.DestinationApproaches)
                        {
                            var local = OnPalaceLanding(pair.Value, mesh, connected);
                            if (local.Length > 0)
                                byDestination.Add(pair.Key, local);
                        }
                        target.DestinationApproaches = byDestination;
                    }
                    if (!exits.ContainsKey(uid))
                        exits.Add(uid, target);
                }
                else if (identity.Kind == TargetKind.FieldActor && target.UseApprovedApproaches && target.IsInteractive &&
                    (map == 2217 && identity.NativeId >= 11 && identity.NativeId <= 14 ||
                     map == 2220 && identity.NativeId >= 1 && identity.NativeId <= 5 ||
                     map == 2221 && identity.NativeId >= 2 && identity.NativeId <= 5 ||
                     map == 2222 && (identity.NativeId == 5 || identity.NativeId == 6)))
                {
                    target.ApproachCandidates = OnPalaceLanding(target.ApproachCandidates, mesh, connected);
                    // Candle 1 (UID 2) uses global 3564, through candle 4 (UID 5) at 3561.
                    if (map == 2221 && String.IsNullOrEmpty(target.Availability))
                        target.Availability = Lit(3566 - identity.NativeId) ? "Lit" : "Unlit";
                    if (map == 2220 && identity.NativeId <= 4 && String.IsNullOrEmpty(target.Availability))
                        target.Availability = Lit(3567 + identity.NativeId) ? "Lit" : "Unlit";
                    if (target.ApproachCandidates.Length > 0)
                        objects[identity.NativeId] = target;
                }
            }

            if (map == 2215)
                return Lit(3581) && Exit(9, "Take the open Fire Chamber doorway into the hall");

            if (map == 2217)
            {
                if (!Lit(3567) && Candle(11) || !Lit(3566) && Candle(13) || !Lit(3565) && Candle(12))
                    return true;
                if (context.Position.Y < 1300 &&
                    (context.Position.X > 1800 && Exit(7, "Return to the Fire Chamber through the second doorway") ||
                     Exit(6, "Return to the Fire Chamber through the first doorway") ||
                     Exit(7, "Return to the Fire Chamber through the second doorway")))
                    return true;
                if (connected.Contains(260))
                {
                    if (Exit(2, "Follow the lower balcony to the Library") ||
                        Stage(2, 288, "Follow the lower balcony around the corner"))
                        return true;
                    return Guidance("Follow the lower balcony to the Library", "The Library doorway is around the balcony.");
                }
                if (connected.Contains(88) && !Lit(3565))
                {
                    if (Stage(12, 114, "Climb the stairs to the upper landing"))
                        return true;
                    return Guidance("Climb the stairs to the upper landing", "Follow the stairs to the next candelabrum.");
                }
                if (connected.Contains(191) && !Lit(3566))
                    return Stage(13, 191, "Walk to the end of the lower landing") ||
                        Guidance("Light the candelabrum on the lower landing", "Follow this landing away from the Library door.");
                if (Lit(3565) && !Lit(3560) && Exit(10, "Follow the upper stairs to the final candelabrum"))
                    return true;
                if (connected.Contains(88) && Lit(3565) && !Lit(3560))
                    return Stage(10, 114, "Climb to the upper Stairwell landing") ||
                        Guidance("Follow the upper stairs to the final candelabrum", "Keep climbing from this landing to the Top Level doorway.");
                // These two doors share a detached landing. Each leads to a
                // different side of the Shadow Chamber.
                if (connected.Contains(335) || connected.Contains(340))
                    return farPair
                        ? Exit(8, "Take the doorway to the Library side of the Shadow Chamber") ||
                          Guidance("Return to the Library side of the Shadow Chamber", "Use the doorway to the Library side on this landing.")
                        : Exit(9, "Take the doorway to the far side of the Shadow Chamber") ||
                          Guidance("Cross to the far side of the Shadow Chamber", "Use the doorway to the far-side candelabra on this landing.");
                if (Exit(4, "Return to the Library through the middle shelf passage") ||
                    Exit(3, "Return to the Library through the lower shelf passage") ||
                    Exit(5, "Return to the Library through the upper shelf passage"))
                    return true;
                if (connected.Contains(88) && Stage(4, 98, "Descend to the Library landing"))
                    return true;
                return Exit(8, "Enter the Shadow Chamber from this landing") ||
                    Exit(9, "Enter the Shadow Chamber from this landing") ||
                    Guidance("Continue through the Stairwell", "Use an open doorway on this landing.");
            }

            if (map == 2221)
            {
                // The native director creates a different set of candles and
                // doors on each bank. The two correct pairs raise the stairs.
                if (engine.GetObjUID(12) is Quad)
                    return Lit(3561) && Candle(5, true) || !Lit(3562) && Candle(4) ||
                        farPair && Exit(12, "Return to the Stairwell to reach the Library side") ||
                        Guidance("Set the far-side candelabra", "The third candelabrum should be lit and the fourth unlit.");

                if (Lit(3563) && Candle(3, true) || !Lit(3564) && Candle(2))
                    return true;
                if (!libraryPair)
                    return Guidance("Set the Library-side candelabra", "The first candelabrum should be lit and the second unlit.");
                if (!topLevelLit)
                    return Exit(14, "Return to the Library for the remaining lights") ||
                        Guidance("Return to the Library for the remaining lights", "Follow the ground-floor passage on the Library side.");
                if (!farPair)
                    return Exit(11, "Take the Stairwell passage to reach the far-side candelabra") ||
                        Guidance("Reach the far-side candelabra", "Use the Stairwell passage to cross to the other side.");
                return Exit(13, "Climb the stairs formed by the shadows") ||
                    Guidance("Climb the stairs formed by the shadows", "The shadow stairs lead to the Palace Top Level.");
            }

            if (map == 2222)
            {
                if (!Lit(3560) && Candle(6))
                    return true;
                if (topLevelLit && objects.TryGetValue(5, out var boss))
                {
                    catalog.Targets.Add(StoryTargetCatalog.Wrap(context, PalaceBoss, boss, "Approach the lit altar and press Confirm"));
                    return true;
                }
                return Exit(3, "Return down the Stairwell toward the Shadow Chamber") ||
                    !topLevelLit && Exit(2, "Return down the shadow stairs for the remaining lights") ||
                    Guidance("Continue on the Palace Top Level", "Follow this landing toward the next lit candelabrum or the altar.");
            }

            if (!Lit(3571) && Candle(4) ||
                !Lit(3568) && Candle(1) ||
                !Lit(3569) && Candle(2))
                return true;
            if ((!Lit(3565) || !Lit(3560)) && Lit(3569))
            {
                if (Exit(11, "Take the middle shelf passage to the upper candelabra"))
                    return true;
                // On re-entry the lower shelf can be raised across the
                // middle corridor even though its candle is already lit.
                if (!mesh.Permitted(mesh.Find(162)))
                {
                    if (Lit(3570) && (!Lit(3566) && Exit(10, "Take the lower shelf passage to the stairway candelabrum") ||
                        Candle(3, true)))
                        return true;
                    if (!Lit(3570) && Candle(2, true))
                        return true;
                }
                return Stage(11, 153, "Climb the Library stairs to the middle shelf") ||
                    Guidance("Reach the middle shelf passage", "Follow the Library stairs to the raised middle shelf.");
            }
            if (!Lit(3567) && Exit(9, "Take the lower balcony passage to the landing candelabrum") ||
                !Lit(3570) && Candle(3) ||
                !Lit(3566) && Exit(10, "Take the lower shelf passage to the stairway candelabrum") ||
                Exit(13, "Go through the stained glass passage toward the save moogle and Shadow Chamber"))
                return true;

            return Guidance("Continue through the Library", "Use an unlit candelabrum or an open shelf passage on this level.");

            string ClosedPassage(int uid)
            {
                if (map == 2215 && (uid == 10 && !Lit(3588) || uid == 11 && !Lit(3587)))
                    return "Closed by the Fire Chamber puzzle";
                if (map == 2221 && uid == 13 && !shadowStairsOpen)
                    return "The shadow stairs have not formed";
                return null;
            }

            bool Guidance(string label, string help)
            {
                catalog.Targets.Add(StoryTargetCatalog.Information(context, PalaceBoss, label, help));
                return true;
            }

            bool Stage(int uid, int support, string label)
            {
                var triangle = mesh.Find(support);
                if (!connected.Contains(support) || !mesh.Permitted(triangle))
                    return false;
                var point = triangle.Center;
                if (!mesh.IsSegmentClear(point, point) || engine.NavigationTouchQuadAt(point.X, point.Z) != null)
                    return false;
                var target = new NavigationTarget
                {
                    Id = new TargetIdentity(TargetKind.FieldActor, context.LogicalMapKey, 4096 + uid),
                    Generation = context.Generation,
                    Position = point,
                    ApproachCandidates = new[] { point },
                    UseApprovedApproaches = true,
                    UseViewingPoint = true,
                    Evidence = VisibilityEvidence.ReviewedBackground
                };
                catalog.Targets.Add(StoryTargetCatalog.Wrap(context, PalaceBoss, target, label));
                return true;
            }

            bool Candle(int uid, bool extinguish = false)
            {
                if (!objects.TryGetValue(uid, out var target))
                    return false;
                string action = extinguish ? "Put out the " : "Light the ";
                catalog.Targets.Add(StoryTargetCatalog.Wrap(context, PalaceBoss, target, action + target.Label.ToLowerInvariant()));
                return true;
            }

            bool Exit(int uid, string label)
            {
                if (!exits.TryGetValue(uid, out var target))
                    return false;
                catalog.Targets.Add(StoryTargetCatalog.Wrap(context, PalaceBoss, target, label));
                return true;
            }
        }

        private static NavigationPoint[] OnPalaceLanding(NavigationPoint[] candidates, FieldGeometrySnapshot mesh, HashSet<int> connected)
        {
            if (candidates == null || connected == null)
                return new NavigationPoint[0];
            return Array.FindAll(candidates, point =>
            {
                var support = mesh.At(point);
                return support != null && connected.Contains(support.Id) && Math.Abs(support.Height(point) - point.Y) < 1;
            });
        }

        private static bool PalaceLightIsLit(byte[] globals, int bit) => (globals[bit >> 3] & (1 << (bit & 7))) != 0;

        private static bool PalaceAltarIsLit(byte[] globals) =>
            globals != null && globals.Length > (3567 >> 3) &&
            PalaceLightIsLit(globals, 3560) && PalaceLightIsLit(globals, 3565) && PalaceLightIsLit(globals, 3567);

        private static ReviewedStoryPrompt FindPalaceAltarPrompt(NavigationContext context, EventEngine engine, FieldMap field, Actor player, Quad quad)
        {
            if (context.LogicalMapKey != PalaceTopLevel || context.StoryProgress < PalaceLights || context.StoryProgress >= PalaceBoss ||
                !context.CanControl || player == null || player.uid != context.PlayerIdentity || !IsPalaceWalkmesh(context, engine, field, 2222) ||
                field.scene?.ebgBin == null || Fingerprint(field.scene.ebgBin) != PalaceAltar.Background ||
                !ReviewedPromptQuad(quad, PalaceAltar.Uid, PalaceAltar.Script) || !PalaceAltarIsLit(FF9StateSystem.EventState.gEventGlobal))
                return null;
            return PalaceAltar;
        }

        private static bool IsPalaceWalkmesh(NavigationContext context, EventEngine engine, FieldMap field, int map)
        {
            if (engine == null || engine.gMode != 1 || field == null)
                return false;
            switch (map)
            {
                case 2215:
                    return context.LogicalMapKey == "field:2215:FBG_N38_SDPL_MAP652_SP_MT1_0" &&
                        ReviewedStockEntry(engine.GetObjUID(0), 0, "59fb5207f75f710fa46b5db205cd6bdc9eec7f69ac5003fbc1e5fe04a76ebfd8") &&
                        CurrentBgiHash(field) == "3727b236c13f2db35a619edea3bca0af0996259679fd433b569bd65872c4a2b7";
                case 2217:
                    return context.LogicalMapKey == "field:2217:FBG_N38_SDPL_MAP654_SP_MHL_0" &&
                        ReviewedStockEntry(engine.GetObjUID(0), 0, "94ae9e2b59c9b17a44682fe2c8e04f86d105e3b9005a91810b342488d71c792a") &&
                        CurrentBgiHash(field) == PalaceDoorways.StairwellMesh;
                case 2220:
                    return context.LogicalMapKey == "field:2220:FBG_N38_SDPL_MAP655_SP_MT2_0" &&
                        ReviewedStockEntry(engine.GetObjUID(0), 0, "96b435e9762cb58816b8a1b9fc9117514cbeee721160140eb6fe502694bd3b99") &&
                        CurrentBgiHash(field) == PalaceDoorways.LibraryMesh;
                case 2221:
                    return context.LogicalMapKey == "field:2221:FBG_N38_SDPL_MAP656_SP_MT3_0" &&
                        ReviewedStockEntry(engine.GetObjUID(0), 0, "fe542ff51e6d94b68ab42c2714a11c9d70e2eb5d581e342a01ff83aed52f8e78") &&
                        CurrentBgiHash(field) == PalaceDoorways.ShadowChamberMesh;
                case 2222:
                    return context.LogicalMapKey == PalaceTopLevel &&
                        ReviewedStockEntry(engine.GetObjUID(0), 0, "60b6b465d54d506b6ebc4dd2c8c70b67f3bdffdd5475958b23739d21444fb936") &&
                        CurrentBgiHash(field) == PalaceDoorways.TopLevelMesh;
                default:
                    return false;
            }
        }
    }
}
