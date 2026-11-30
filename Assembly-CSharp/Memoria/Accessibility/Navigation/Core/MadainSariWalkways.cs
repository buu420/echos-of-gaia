using System.Linq;

namespace Memoria.Accessibility.Navigation
{
    internal static class MadainSariWalkways
    {
        internal const string DiningRoom = "field:1606:FBG_N34_MDSR_MAP578_MS_EKI_0";
        internal const string Kitchen = "field:1607:FBG_N34_MDSR_MAP579_MS_KTN_0";
        private const string DiningMesh = "fbb43f74ad048540a99a4ef3af341183876c4bdd108d228ea74753762ea5dea5";
        private const string KitchenMesh = "e5821358b6fd39079c4e26348bfbc35c31f3651d819f477dc55fb4a6f8a7d805";
        private const string DiningGeometry = "FC540BC3474FEF4C7D3FBE3BAB792C7B273EA4B7D33832980224D84C8916F2DD";
        private const string DiningCarryGeometry = "0D1578254112B98E96A4D4B442766A291FB42C836ED0C5B6E93D0FDC22EDAAC4";
        private const string DiningCarryTablesideGeometry = "F2FD99C192B2F241ED0014DEB23D1D200711A517BCA598904EEAF301660F8547";
        private const string KitchenGeometry = "DB1A01558BFFD6101F47D0037A5560CFF9DA5D79F7BC6DE6A1C4CF3F61FA55CC";

        private static readonly int[,] DiningRoomWalls =
        {
            { 0, 0 }, { 1, 0 }, { 6, 0 }, { 7, 1 }, { 62, 0 }, { 77, 1 }
        };

        private static readonly int[,] FishingStairWalls =
        {
            { 106, 0 }, { 112, 2 }, { 117, 1 }, { 128, 0 }, { 131, 1 }, { 132, 1 },
            { 133, 1 }, { 134, 1 }, { 135, 1 }, { 208, 1 }, { 210, 1 }, { 212, 1 }
        };

        private static readonly int[,] KitchenWalkwayWalls = { { 54, 2 }, { 72, 1 }, { 88, 1 } };

        internal static bool HasReviewedWalkway(string map)
        {
            return map == DiningRoom || map == Kitchen;
        }

        internal static void ReviewGeometry(string map, string walkmesh, FieldGeometrySnapshot geometry)
        {
            if (map == DiningRoom && walkmesh == DiningMesh && (geometry.Radius == 80 || geometry.Radius == 88))
            {
                // Picking up the pot increases Zidane's pathing radius and temporarily closes the tableside floor.
                string fingerprint = FieldNativeGeometryContract.Fingerprint(map, geometry);
                bool matches = geometry.Radius == 88
                    ? fingerprint == DiningCarryGeometry || fingerprint == DiningCarryTablesideGeometry
                    : fingerprint == DiningGeometry;
                if (matches)
                    ReviewWalls(geometry, DiningRoomWalls, 25);
            }
            if (map == Kitchen && walkmesh == KitchenMesh && geometry.Radius == 80 &&
                FieldNativeGeometryContract.Fingerprint(map, geometry) == KitchenGeometry)
            {
                ReviewWalls(geometry, FishingStairWalls, 50);
                ReviewWalls(geometry, KitchenWalkwayWalls, 77);
            }
        }

        private static void ReviewWalls(FieldGeometrySnapshot geometry, int[,] walls, float clearance)
        {
            // The stock controller crosses these narrow turns by applying wall forces.
            // Only planning clearance changes here. Live triangle gates and collision still apply.
            for (int row = 0; row < walls.GetLength(0); row++)
            {
                var triangle = geometry.Find(walls[row, 0]);
                triangle.ReviewedBoundaryEdges |= 1 << walls[row, 1];
                triangle.ReviewedBoundaryClearance = clearance;
                triangle.ReviewedBoundaryMaximumRadius = geometry.Radius;
            }
        }

        internal static bool TryDiningChestApproach(NavigationContext context, NavigationTarget target,
            FieldGeometrySnapshot geometry, out NavigationPoint stage, out NavigationPoint chestApproach)
        {
            stage = new NavigationPoint(-485, 0, 460);
            chestApproach = new NavigationPoint(-430, 0, 485);
            var chest = target.PhysicalIdentity;
            if (context.LogicalMapKey != DiningRoom || context.StoryProgress != 6645 ||
                chest.Kind != TargetKind.FieldActor || chest.NativeId != 27 || chest.MapKey != DiningRoom ||
                !target.IsInteractive || target.InteractionUid >= 0 || target.UseApprovedApproaches ||
                !target.Position.Equals(new NavigationPoint(-212, 0, 537)) ||
                target.ActorInteractionRange.BodyClearance != 216 || target.ActorInteractionRange.ContactLimit != 306 ||
                !geometry.UsesReviewedBoundaryClearance(geometry.Find(0)))
                return false;

            // Walk up to this chest facing away from Dagger, whose native talk
            // prompt takes priority when the player approaches from the side.
            return geometry.At(stage)?.Id == 83 && geometry.At(chestApproach)?.Id == 84 &&
                geometry.IsSegmentClear(stage, chestApproach);
        }

        internal static float IntermediateRadius(NavigationContext context, NavigationTarget target, FieldGeometrySnapshot geometry, RoutePlan route)
        {
            string map = context.LogicalMapKey;
            if (!HasReviewedWalkway(map) || route.Corridor == null ||
                !route.Corridor.Any(id => geometry.Find(id) is FieldTriangle triangle && geometry.UsesReviewedBoundaryClearance(triangle)))
                return 0;
            if (map == DiningRoom) return 16;
            var physical = target.PhysicalIdentity;
            if (physical.NativeId == 29 && (physical.Kind == TargetKind.FieldActor || physical.Kind == TargetKind.FieldExit)) return 32;
            return route.Corridor.Any(id => (id == 54 || id == 72 || id == 88) &&
                geometry.Find(id)?.ReviewedBoundaryClearance == 77) ? 12 : 0;
        }
    }
}
