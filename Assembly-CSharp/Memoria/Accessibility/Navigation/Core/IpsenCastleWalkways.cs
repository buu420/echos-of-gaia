namespace Memoria.Accessibility.Navigation
{
    internal static class IpsenCastleWalkways
    {
        private const string LiftMap = "field:2508:FBG_N43_IPSN_MAP746_IP_ST1_0";
        private const string LiftMesh = "0a4264fdb94a8719ff7b56fefbb4d7658db2c080727734ae3c94089332c6420c";
        private const string EntranceMap = "field:2500:FBG_N43_IPSN_MAP740_IP_EXT_0";
        private const string EntranceMesh = "b7c22d3b733657e6a71a3da8c71d783a919d311508f7963b4841bb950237a74a";
        private const int PlayerRadius = 80;

        private static readonly int[,] StairWalls = { {34, 1}, {54, 1}, {57, 1} };
        private static readonly int[,] RampWalls = { {9, 2}, {10, 0}, {11, 2}, {12, 0}, {13, 2}, {14, 0}, {15, 2} };

        internal static bool HasReviewedWalkway(string map) => map == LiftMap || map == EntranceMap;

        internal static void ReviewGeometry(string map, string walkmesh, FieldGeometrySnapshot geometry)
        {
            if (geometry.Radius != PlayerRadius)
                return;

            // The three walls at the lift meet at the bend onto the stairs. The
            // castle entrance ramp has a narrow middle span. The native controller
            // still handles collision along both paths.
            if (map == LiftMap && walkmesh == LiftMesh)
                ReviewWalls(geometry, StairWalls, 75);
            if (map == EntranceMap && walkmesh == EntranceMesh)
                ReviewWalls(geometry, RampWalls, 70);
        }

        private static void ReviewWalls(FieldGeometrySnapshot geometry, int[,] walls, int clearance)
        {
            for (int i = 0; i < walls.GetLength(0); i++)
            {
                var wall = geometry.Find(walls[i, 0]);
                int edge = walls[i, 1];
                if (!geometry.Permitted(wall) || !geometry.IsNativeOuterBoundary(wall, edge))
                    continue;
                wall.ReviewedBoundaryEdges |= 1 << edge;
                wall.ReviewedBoundaryClearance = clearance;
                wall.ReviewedBoundaryMaximumRadius = PlayerRadius;
            }
        }

        internal static float IntermediateRadius(string map, FieldGeometrySnapshot geometry, RoutePlan route)
        {
            if (!HasReviewedWalkway(map) || route.FieldSteeringWaypoints == null || route.Corridor == null)
                return 0;
            foreach (int id in route.Corridor)
            {
                var wall = geometry.Find(id);
                if (wall != null && geometry.UsesReviewedBoundaryClearance(wall))
                    return 20;
            }
            return 0;
        }
    }
}
