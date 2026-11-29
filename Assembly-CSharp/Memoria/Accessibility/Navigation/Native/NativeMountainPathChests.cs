using System;
using System.Collections.Generic;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const string MountainPathChestVines = "5110b471ead1956d96e31c8559b3fa2ac63e162ea407d9aa9c4076d7f926cdf1";
        private const string MountainPathChestMiddleExit = "4bde3c4c014b22136bc4521276463ac57000b3ba41ff7bab15a8512f9117d838";
        private const string MountainPathChestLowerExit = "a8e206f43bc87936822f3c63720fad6812a738577f6ca6bb1534af01fba15684";

        internal static void ReviewMountainPathChests(NavigationContext context, CatalogResult catalog)
        {
            if (context == null || !context.CanControl || context.StoryProgress < 6300 || catalog == null)
                return;

            bool fork = context.LogicalMapKey == MountainScenes[7].Map;
            var scene = MountainScenes[fork ? 7 : 0];
            if (context.LogicalMapKey != scene.Map)
                return;

            var middleChest = PresentedMountainPathChest(catalog, scene.Map, fork ? 6 : 11);
            var vineChest = fork ? null : PresentedMountainPathChest(catalog, scene.Map, 12);
            if (middleChest == null && vineChest == null)
                return;

            var engine = NativeSceneReferences.Read<EventEngine>();
            var player = engine?.GetControlChar() as Actor;
            var field = player?.fieldMapActorController?.fieldMap;
            if (!ReviewedPromptScene(context, engine, field, player, scene.PlayerUid, scene.Player, scene.Mesh, scene.Background, 98))
                return;

            var geometry = ReadGeometryForStory(context);
            if (geometry == null || geometry.Radius != 80 || geometry.Triangles.Length != (fork ? 190 : 142) ||
                geometry.ActiveTriangle != player.fieldMapActorController.activeTri)
                return;
            var connected = MountainPathConnected(geometry, context.Position);
            if (connected == null)
                return;

            if (fork)
            {
                if (MatchesMountainPathChest(engine, middleChest, 6,
                    "bd1570c816588632b829c70d1cb2ffb77cbd56027ebdda409e991bcda33ecd51", 767, -2721.952f, 6903))
                {
                    middleChest.Label = "Chest on the upper ledge";
                    if (connected.Contains(157) && !connected.Contains(132) && CanOpenMountainPathChest(engine, 6, 7380))
                        RouteToMountainPathPrerequisite(engine, catalog, geometry, connected, middleChest, TargetKind.FieldExit, 3,
                            MountainForkLowerReturn, MountainForkUpperDetour);
                }
                return;
            }

            // These supports belong to three separate walking trails in the original
            // Area 1 mesh. The vine connects the lower and high trails through native input.
            bool lower = connected.Contains(129);
            bool middle = connected.Contains(138);
            bool high = connected.Contains(108);

            if (MatchesMountainPathChest(engine, middleChest, 11,
                "f06b93aa7a3e022b41948cac41baf6dc394164d60f395bf2b86282a91626780a", 1269, 793, 736))
            {
                middleChest.Label = "Chest on the Area 2 return path";
                if (!middle && CanOpenMountainPathChest(engine, 11, 7383))
                {
                    if (high)
                        RouteToMountainPathPrerequisite(engine, catalog, geometry, connected, middleChest, TargetKind.FieldActor, 9,
                            MountainPathChestVines, "Climb down the vines, then take the lower trail to Area 2.");
                    else if (lower)
                        RouteToMountainPathPrerequisite(engine, catalog, geometry, connected, middleChest, TargetKind.FieldExit, 8,
                            MountainPathChestLowerExit, "Take the lower trail to Area 2, climb the root, then return on the middle trail.");
                    else
                        ExplainMountainPathPrerequisite(middleChest, "Approach from the middle trail returning from Area 2.");
                }
            }

            if (MatchesMountainPathChest(engine, vineChest, 12,
                "573c2c7237d4c626ad4efcba70a20dffb8efcaecf710ea1c2f90aeb71f04fdf6", -707, 1645, 1330))
            {
                vineChest.Label = "Chest above the vines";
                if (!high && CanOpenMountainPathChest(engine, 12, 7382))
                {
                    if (lower)
                        RouteToMountainPathPrerequisite(engine, catalog, geometry, connected, vineChest, TargetKind.FieldActor, 9,
                            MountainPathChestVines, "Climb the vines here, then select the chest again at the top.");
                    else if (middle)
                        RouteToMountainPathPrerequisite(engine, catalog, geometry, connected, vineChest, TargetKind.FieldExit, 7,
                            MountainPathChestMiddleExit, "Take the middle trail to Area 2 and climb down the root. Return by the lower trail and climb the vines.");
                    else
                        ExplainMountainPathPrerequisite(vineChest, "Approach from the top of the vines in this area.");
                }
            }
        }

        private static NavigationTarget PresentedMountainPathChest(CatalogResult catalog, string map, int uid)
        {
            var target = catalog.Find(new TargetIdentity(TargetKind.FieldActor, map, uid));
            return target != null && (target.Evidence == VisibilityEvidence.RenderedActor ||
                target.Evidence == VisibilityEvidence.NativeInteractionIcon) ? target : null;
        }

        private static bool MatchesMountainPathChest(EventEngine engine, NavigationTarget target, int uid, string script, float x, float y, float z)
        {
            if (target == null || target.PhysicalIdentity.Kind != TargetKind.FieldActor || target.PhysicalIdentity.NativeId != uid ||
                Math.Abs(target.Position.X - x) >= 1 || Math.Abs(target.Position.Y - y) >= 1 || Math.Abs(target.Position.Z - z) >= 1)
                return false;
            var actor = engine.GetObjUID(uid) as Actor;
            return actor?.model == 75 && ReviewedStockEntry(actor, uid, script);
        }

        private static bool CanOpenMountainPathChest(EventEngine engine, int uid, int collectedBit)
        {
            var globals = FF9StateSystem.EventState.gEventGlobal;
            var chest = engine.GetObjUID(uid);
            int localByte = 4 * chest.vofs;
            return globals != null && globals.Length > (collectedBit >> 3) &&
                (globals[collectedBit >> 3] & (1 << (collectedBit & 7))) == 0 &&
                chest.buffer != null && localByte >= 0 && localByte < chest.buffer.Length && chest.buffer[localByte] == 1;
        }

        private static void RouteToMountainPathPrerequisite(EventEngine engine, CatalogResult catalog, FieldGeometrySnapshot geometry,
            HashSet<int> connected, NavigationTarget target, TargetKind kind, int uid, string script, string instruction)
        {
            var identity = new TargetIdentity(kind, target.Id.MapKey, uid);
            var source = catalog.Find(identity);
            if (source == null || !source.PhysicalIdentity.Equals(identity) || !source.IsInteractive ||
                source.Generation != target.Generation || source.ApproachCandidates == null ||
                (kind == TargetKind.FieldExit ? source.NextFields == null || source.NextFields.Length == 0 :
                    !source.UseApprovedApproaches || source.InteractionUid != uid) ||
                !ReviewedStockEntry(engine.GetObjUID(uid) as Quad, uid, script))
            {
                ExplainMountainPathPrerequisite(target, instruction);
                return;
            }

            // Use the published view of the current native prompt or exit. It already
            // checks presentation and the live selector, and retains the normal input.
            foreach (var point in source.ApproachCandidates)
            {
                var support = geometry.At(point);
                if (support == null || !connected.Contains(support.Id))
                    continue;

                target.PhysicalId = identity;
                target.Label += ". " + instruction.TrimEnd('.');
                target.Availability = source.Availability;
                target.Position = source.Position;
                target.Evidence = source.Evidence;
                target.ApproachCandidates = source.ApproachCandidates;
                target.ActorInteractionRange = source.ActorInteractionRange;
                target.InteractionUid = source.InteractionUid;
                target.InteractionRegion = source.InteractionRegion;
                target.UseApprovedApproaches = source.UseApprovedApproaches;
                target.UseViewingPoint = false;
                target.IsInteractive = source.IsInteractive;
                target.RequireInwardApproach = source.RequireInwardApproach;
                target.ExitContinuation = source.ExitContinuation;
                target.DestinationApproaches = source.DestinationApproaches;
                target.NextFields = source.NextFields;
                return;
            }

            ExplainMountainPathPrerequisite(target, instruction);
        }

        private static void ExplainMountainPathPrerequisite(NavigationTarget target, string instruction)
        {
            target.Label += ". " + instruction.TrimEnd('.');
            target.Availability = instruction;
            target.UseApprovedApproaches = true;
            target.ApproachCandidates = new NavigationPoint[0];
        }
    }
}
