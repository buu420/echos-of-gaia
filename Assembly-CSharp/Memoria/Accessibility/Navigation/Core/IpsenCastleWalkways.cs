using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class IpsenCastleWalkways
    {
        private const string LiftMap = "field:2508:FBG_N43_IPSN_MAP746_IP_ST1_0";
        private const string LiftMesh = "0a4264fdb94a8719ff7b56fefbb4d7658db2c080727734ae3c94089332c6420c";
        private const int PlayerRadius = 80;
        private const int StairClearance = 75;
        private const int WallEdge = 1;
        private static readonly int[] StairWalls = { 34, 54, 57 };

        internal static bool HasReviewedWalkway(string map) => map == LiftMap;

        internal static void ReviewGeometry(string walkmesh, FieldGeometrySnapshot geometry)
        {
            if (walkmesh != LiftMesh || geometry.Radius != PlayerRadius)
                return;

            // These three native walls meet at the bend onto the return stairs.
            // The planner can use the measured clearance with native wall collision still active.
            foreach (int id in StairWalls)
            {
                var wall = geometry.Find(id);
                if (!geometry.Permitted(wall) || !geometry.IsNativeOuterBoundary(wall, WallEdge))
                    continue;
                wall.ReviewedBoundaryEdges |= 1 << WallEdge;
                wall.ReviewedBoundaryClearance = StairClearance;
                wall.ReviewedBoundaryMaximumRadius = PlayerRadius;
            }
        }

        internal static float IntermediateRadius(string map, FieldGeometrySnapshot geometry, RoutePlan route)
        {
            if (map != LiftMap || route.FieldSteeringWaypoints == null || route.Corridor == null)
                return 0;
            foreach (int id in StairWalls)
            {
                var wall = geometry.Find(id);
                if (wall != null && geometry.UsesReviewedBoundaryClearance(wall) && Array.IndexOf(route.Corridor, id) >= 0)
                    return 20;
            }
            return 0;
        }
    }
}
