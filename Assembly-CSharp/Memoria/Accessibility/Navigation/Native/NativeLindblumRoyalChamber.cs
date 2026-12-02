using System;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const string LindblumCastleHall = "field:2170:FBG_N11_LDBM_MAP185_LB_HFC_0";
        private const int RoyalChamberDoorUid = 7;
        private const int RoyalChamberPermissionByte = 25;

        internal static void ReviewLindblumRoyalChamberAccess(NavigationContext context, CatalogResult catalog)
        {
            if (catalog == null || !IsRoyalChamberAccessContext(context)) return;

            var doorId = new TargetIdentity(TargetKind.FieldExit, LindblumCastleHall, RoyalChamberDoorUid);
            var door = catalog.Find(doorId);
            if (door == null || !door.PhysicalIdentity.Equals(doorId) || door.Generation != context.Generation ||
                door.Evidence != VisibilityEvidence.NativeDoorTile || !door.IsInteractive ||
                door.ApproachCandidates == null || door.ApproachCandidates.Length != 0 ||
                (door.NextFields != null && door.NextFields.Length != 0))
                return;

            var engine = NativeSceneReferences.Read<EventEngine>();
            var field = NativeSceneReferences.Read<FieldMap>();
            var player = engine?.GetControlChar() as Actor;
            var map = engine?.GetMapVar();
            // UID7's Push requires M5[25] == 1. Only these two guards' native
            // Talk handlers grant it. Run the normal exit proof after that.
            if (map == null || map.Length <= RoyalChamberPermissionByte || map[RoyalChamberPermissionByte] != 0 ||
                !ReviewedPromptScene(context, engine, field, player, 9,
                    "24a4ad561ce7b3a7ce1498c85e5aadd2dc751800af2bf83b0745a3acd102e598",
                    "846ec7524af6bdf920f9ce5883d34bf35f55704c71fa28fddc12ed02dabc19f2",
                    "26e9a5948af02e36aa9a091a987432cc5cd7148366eff234e2f1a15a3c1f87cf", 98) ||
                !ReviewedStockEntry(engine.GetObjUID(0), 0, "fe2b349b5a3deafac4ee8f371a9a60591bfa90778253dba7913f59daf2612c24") ||
                !ReviewedStockEntry(engine.GetObjUID(RoyalChamberDoorUid) as Quad, RoyalChamberDoorUid,
                    "24c2f539b0f08c00d957cefd8fcd65509016f4dadd82c387c45a251bc49239ac"))
                return;

            // Try the same guard first throughout a route, so walking across
            // the hall does not switch destinations when both guards are visible.
            var geometry = ReadGeometryForStory(context);
            var guard = PresentedRoyalChamberGuard(context, catalog, engine, player, geometry, 4,
                "40c13012e912b7f81503a72d2522fb190b7b7408b6268d2509e013cab4b80aac", out var approach) ??
                PresentedRoyalChamberGuard(context, catalog, engine, player, geometry, 5,
                    "d1d6586c87e5c53d27eee776d2859e281b75479064fc4659f524b4cd86e1c83a", out approach);
            if (guard == null)
            {
                door.Availability = "Talk to a guarding soldier at the chamber entrance to open the door";
                return;
            }

            // The logical selection is still the exit. Its only current
            // movement and Confirm target is the ordinary published actor.
            door.Label = "Royal Chamber via the guarding soldier";
            door.Availability = "Talk to the soldier with Confirm. The chamber opens after the conversation. Select this exit again";
            door.PhysicalId = guard.PhysicalIdentity;
            door.Position = guard.Position;
            door.Evidence = guard.Evidence;
            door.ApproachCandidates = new[] { approach };
            door.UseApprovedApproaches = true;
            door.ActorInteractionRange = guard.ActorInteractionRange;
            door.InteractionUid = guard.InteractionUid;
            door.InteractionRegion = guard.InteractionRegion;
            door.UseViewingPoint = false;
            door.RequireInwardApproach = false;
        }

        // The native Talk arc reaches around the outside of the guard. The
        // route can finish on the reviewed side while ordinary Confirm is
        // available throughout its native range.
        internal static bool RoyalChamberGuardApproachPending(NavigationContext context, NavigationTarget target)
        {
            if (!IsRoyalChamberAccessContext(context) || target == null || target.Generation != context.Generation ||
                !target.Id.Equals(new TargetIdentity(TargetKind.FieldExit, LindblumCastleHall, RoyalChamberDoorUid)) ||
                !target.UseApprovedApproaches || target.ApproachCandidates?.Length != 1)
                return false;

            var actor = target.PhysicalIdentity;
            if (actor.Kind != TargetKind.FieldActor || actor.MapKey != LindblumCastleHall ||
                (actor.NativeId != 4 && actor.NativeId != 5))
                return false;

            var approach = RoyalChamberGuardApproach(actor.NativeId);
            float arrival = FieldAnalogMovement.ArrivalRadius(80, 1);
            return target.ApproachCandidates[0].Equals(approach) &&
                (FieldGeometrySnapshot.Horizontal(context.Position, approach) > arrival ||
                 Math.Abs(context.Position.Y - approach.Y) > arrival);
        }

        private static bool IsRoyalChamberAccessContext(NavigationContext context)
        {
            return context != null && context.LogicalMapKey == LindblumCastleHall && context.CanControl &&
                context.PlayerIdentity == 9 && (context.StoryProgress == 9300 || context.StoryProgress == 9330);
        }

        private static NavigationPoint RoyalChamberGuardApproach(int uid)
        {
            return new NavigationPoint(uid == 4 ? -335 : 335, 1273, 2725);
        }

        private static NavigationTarget PresentedRoyalChamberGuard(NavigationContext context, CatalogResult catalog,
            EventEngine engine, Actor player, FieldGeometrySnapshot geometry, int uid, string script, out NavigationPoint approach)
        {
            approach = default(NavigationPoint);
            var identity = new TargetIdentity(TargetKind.FieldActor, LindblumCastleHall, uid);
            var guard = catalog.Find(identity);
            if (guard == null || !guard.PhysicalIdentity.Equals(identity) || guard.Generation != context.Generation ||
                guard.Category != NavigationCategory.People || !guard.IsInteractive || guard.UseViewingPoint || guard.InteractionUid >= 0 ||
                guard.ApproachCandidates == null || guard.ApproachCandidates.Length == 0 ||
                (guard.Evidence != VisibilityEvidence.RenderedActor && guard.Evidence != VisibilityEvidence.NativeInteractionIcon))
                return null;

            var actor = engine.GetObjUID(uid) as Actor;
            if (actor?.model != 218 || !ReviewedStockEntry(actor, uid, script) || !NativeFieldTalkability.IsTalkable(actor) ||
                geometry == null || geometry.Generation != context.Generation || geometry.Radius != 80 || geometry.AttributeMask != 255 ||
                Math.Max(geometry.Radius, 4 * player.collRad) + 4 * actor.collRad != 224 ||
                4 * (player.talkRad + actor.talkRad) + actor.speed + 60 != 430)
                return null;

            // Talk from the stair-facing side. The standard nearest guard
            // approach can end behind the guard relative to the opened door.
            int side = uid == 4 ? -1 : 1;
            if (Math.Abs(guard.Position.X - side * 470) >= 1 ||
                Math.Abs(guard.Position.Y - 1273) >= 1 || Math.Abs(guard.Position.Z - 3000) >= 1)
                return null;
            approach = RoyalChamberGuardApproach(uid);
            return geometry.At(approach)?.Id == (uid == 4 ? 76 : 121) &&
                geometry.IsSegmentClear(approach, approach) ? guard : null;
        }
    }
}
