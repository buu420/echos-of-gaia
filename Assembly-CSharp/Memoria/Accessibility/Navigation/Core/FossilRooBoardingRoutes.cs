using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class FossilRooBoardingRoutes
    {
        private const string FourthPlatform = "field:1408:FBG_N27_FSLR_MAP468C_FR_SL4_0";
        private const string FifthPlatform = "field:1409:FBG_N27_FSLR_MAP468D_FR_SL5_0";
        private const string LowerPlatform = "field:1410:FBG_N27_FSLR_MAP468E_FR_SM1_0";
        private const string FourthWalkmesh = "cb866ba3b9f150eb22a1ca7b9ae4a68cc44698669e203f1c01d2089479589f3b";
        private const string FifthWalkmesh = "efe3b9882ad4b08c2b7ed2dca49717caa75fcd9e8464b998244e39ca4f617ced";
        private const string LowerWalkmesh = "6b8a97b2ad3017603f329b6c92f28158879c40c4e10b6a48e0727f5f91c4397c";
        private const float FlowerRadius = 160;
        private const float LowerTrailRadius = 104;
        private const int FeedRegion = 7;

        private static readonly int[,] FourthWalls = { { 47, 0 }, { 52, 0 } };
        private static readonly int[,] FifthWalls =
        {
            { 4, 1 }, { 6, 2 }, { 9, 2 }, { 14, 2 }, { 15, 1 }, { 16, 1 },
            { 29, 2 }, { 40, 0 }, { 84, 0 }, { 87, 0 }, { 88, 0 }, { 89, 0 },
            { 91, 0 }, { 92, 1 }, { 95, 1 }, { 99, 0 }, { 101, 1 }, { 102, 0 }
        };
        private static readonly int[,] LowerWalls =
        {
            { 1, 1 }, { 2, 1 }, { 3, 1 }, { 5, 1 }, { 7, 0 }, { 11, 1 }
        };

        internal static bool IsInScope(NavigationContext context, float radius)
        {
            if (context.StoryProgress < 5900 || context.StoryProgress >= 5990)
                return false;
            if (context.LogicalMapKey == LowerPlatform)
                return context.PlayerIdentity == 16 && (radius == LowerTrailRadius || radius == FlowerRadius);
            return context.PlayerIdentity == 13 && radius == FlowerRadius &&
                (context.LogicalMapKey == FourthPlatform || context.LogicalMapKey == FifthPlatform);
        }

        internal static void ReviewGeometry(NavigationContext context, string walkmesh, FieldGeometrySnapshot geometry)
        {
            int[,] walls;
            switch (context.LogicalMapKey)
            {
                case FourthPlatform when walkmesh == FourthWalkmesh: walls = FourthWalls; break;
                case FifthPlatform when walkmesh == FifthWalkmesh: walls = FifthWalls; break;
                case LowerPlatform when walkmesh == LowerWalkmesh: walls = LowerWalls; break;
                default: return;
            }
            for (int i = 0; i < walls.GetLength(0); i++)
                if (!geometry.IsNativeOuterBoundary(geometry.Find(walls[i, 0]), walls[i, 1]))
                    return;

            // Picking up the flower enlarges Zidane's native collision radius.
            // Let the search use these original walls with the measured planning clearance.
            for (int i = 0; i < walls.GetLength(0); i++)
            {
                var triangle = geometry.Find(walls[i, 0]);
                triangle.ReviewedBoundaryEdges |= 1 << walls[i, 1];
                triangle.ReviewedBoundaryClearance = 80;
                triangle.ReviewedBoundaryMaximumRadius = FlowerRadius;
            }
        }

        internal static float IntermediateRadius(NavigationContext context, NavigationTarget target,
            FieldGeometrySnapshot geometry, RoutePlan route)
        {
            if (!IsInScope(context, geometry.Radius) || !FeedsGargant(target) || route.FieldSteeringWaypoints == null)
                return 0;
            foreach (int id in route.Corridor)
            {
                var triangle = geometry.Find(id);
                if (triangle != null && geometry.UsesReviewedBoundaryClearance(triangle))
                    return context.LogicalMapKey == FifthPlatform ? 64 : 24;
            }
            return 0;
        }

        internal static bool RadiusChanged(NavigationContext context, NavigationTarget target,
            FieldGeometrySnapshot geometry, float plannedRadius, string plannedFingerprint)
        {
            var reviewedWall = geometry.Find(1);
            if (context.LogicalMapKey != LowerPlatform || !IsInScope(context, geometry.Radius) ||
                !FeedsGargant(target) || geometry.Radius == plannedRadius ||
                plannedRadius != LowerTrailRadius && plannedRadius != FlowerRadius ||
                reviewedWall == null || !geometry.UsesReviewedBoundaryClearance(reviewedWall))
                return false;

            // The stock lower trail changes radius at two touch regions. Replan under
            // the new radius only if the entire remaining geometry is still current.
            var prior = new FieldGeometrySnapshot
            {
                Radius = plannedRadius, Triangles = geometry.Triangles,
                AttributeMask = geometry.AttributeMask, BlockedAttributes = geometry.BlockedAttributes
            };
            return String.Equals(FieldNativeGeometryContract.Fingerprint(context.LogicalMapKey, prior),
                plannedFingerprint, StringComparison.Ordinal);
        }

        internal static bool SameBoardingInteraction(NavigationContext context, NavigationTarget planned, NavigationTarget current)
        {
            return context.StoryProgress >= 5900 && context.StoryProgress < 5990 &&
                (context.LogicalMapKey == FourthPlatform || context.LogicalMapKey == FifthPlatform || context.LogicalMapKey == LowerPlatform) &&
                planned.PhysicalIdentity.Equals(current.PhysicalIdentity) && current.PhysicalIdentity.Kind == TargetKind.FieldActor &&
                planned.InteractionUid == current.InteractionUid && current.InteractionUid == current.PhysicalIdentity.NativeId &&
                (current.InteractionUid == FeedRegion || current.InteractionUid == 8);
        }

        private static bool FeedsGargant(NavigationTarget target)
        {
            return target?.InteractionUid == FeedRegion && target.PhysicalIdentity.Kind == TargetKind.FieldActor &&
                target.PhysicalIdentity.NativeId == FeedRegion;
        }
    }
}
