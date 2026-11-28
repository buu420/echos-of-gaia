using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class CleyraReturnRoutes
    {
        private const string EntranceMap = "field:1101:FBG_N19_CLIR_MAP381X_CY_TWN_3";
        private const string TownMap = "field:1105:FBG_N19_CLIR_MAP384X_CY_TWN_A";
        private const string EntranceBgi = "5867ba4fc85a0abc524d38fe96f9ccb2e5ddc757302cb478af2826a5093b28e5";
        private const string TownBgi = "48900a65f773e85bf9db2eb7edf7c2f131e56482a4eb69524e04fa7ee5260a78";
        private const string EntranceGeometry = "3C2366641EDEC5AB9A1A52BEE99E85360F14232AE90F7EC442542C5B2181A3C1";
        private const string TownGeometry = "E9B7731721B9E32CC025EDC3D656064E8BE935297EFF6B6AE41F0744262CD8E2";
        private const float FreyaRadius = 104;
        private static readonly int[,] EntranceWalls =
        {
            { 46, 1 }, { 61, 2 }, { 64, 2 }, { 76, 2 }, { 86, 1 }, { 118, 2 }, { 120, 2 }
        };
        private static readonly int[,] TownWalls =
        {
            { 12, 2 }, { 13, 1 }, { 21, 2 }, { 22, 2 }, { 32, 2 }, { 33, 0 }, { 35, 0 }, { 38, 1 }, { 40, 1 }, { 101, 2 }
        };

        internal static bool IsInScope(NavigationContext context) => Walls(context) != null;

        internal static void ReviewGeometry(NavigationContext context, string walkmesh, FieldGeometrySnapshot geometry)
        {
            var walls = Walls(context);
            if (walls == null || geometry.Radius != FreyaRadius)
                return;

            bool entrance = context.LogicalMapKey == EntranceMap;
            if (!String.Equals(walkmesh, entrance ? EntranceBgi : TownBgi, StringComparison.OrdinalIgnoreCase) ||
                FieldNativeGeometryContract.Fingerprint(context.LogicalMapKey, geometry) != (entrance ? EntranceGeometry : TownGeometry))
                return;

            // These original walls push Freya back onto the path. The route can plan
            // through that clearance while the controller still uses her 104-unit body.
            for (int i = 0; i < walls.GetLength(0); i++)
            {
                var triangle = geometry.Find(walls[i, 0]);
                triangle.ReviewedBoundaryEdges |= 1 << walls[i, 1];
                triangle.ReviewedBoundaryClearance = 68;
                triangle.ReviewedBoundaryMaximumRadius = FreyaRadius;
            }
        }

        internal static float IntermediateRadius(NavigationContext context, FieldGeometrySnapshot geometry, RoutePlan route)
        {
            var walls = Walls(context);
            if (walls == null || geometry.Radius != FreyaRadius || route.FieldSteeringWaypoints == null)
                return 0;

            for (int i = 0; i < walls.GetLength(0); i++)
            {
                int triangle = walls[i, 0];
                var support = geometry.Find(triangle);
                if (support != null && (support.ReviewedBoundaryEdges & (1 << walls[i, 1])) != 0 &&
                    Array.IndexOf(route.Corridor, triangle) >= 0)
                    return 24;
            }
            return 0;
        }

        private static int[,] Walls(NavigationContext context)
        {
            if (context.StoryProgress < 4860 || context.StoryProgress >= 4888)
                return null;
            if (context.LogicalMapKey == EntranceMap && context.PlayerIdentity == 29)
                return EntranceWalls;
            if (context.LogicalMapKey == TownMap && context.PlayerIdentity == 39)
                return TownWalls;
            return null;
        }
    }
}
