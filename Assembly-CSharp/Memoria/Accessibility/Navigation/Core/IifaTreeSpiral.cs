namespace Memoria.Accessibility.Navigation
{
    internal static class IifaTreeSpiral
    {
        internal const string Map = "field:1651:FBG_N31_IFTR_MAP551A_IF_PUG_1";
        private const string StockMesh = "117e4ba514faebe4d84ce03ef1e703be7b284d9370504d150d772b4b16363d36";
        private const string StockGeometry = "6FF5AC4B05BD4FF6134B5EAD1EC578C0F642A4499F3957FA202AA7468948CBAA";
        private static readonly int[,] SecondSpiralWalls = { { 177, 0 }, { 203, 2 }, { 204, 0 }, { 234, 2 } };
        private static readonly int[,] ThirdSpiralWalls =
        {
            { 288, 1 }, { 290, 1 }, { 301, 1 }, { 323, 1 },
            { 324, 0 }, { 325, 1 }, { 370, 1 }, { 371, 1 }
        };

        internal static void ReviewGeometry(string bgiHash, FieldGeometrySnapshot geometry)
        {
            if (bgiHash != StockMesh || geometry.Radius != 80 ||
                FieldNativeGeometryContract.Fingerprint(Map, geometry) != StockGeometry)
                return;

            // The original controller applies wall forces at these two bends.
            // Preserve its radius and only adjust clearance for the listed planning edges.
            ReviewWalls(geometry, SecondSpiralWalls, 76);
            ReviewWalls(geometry, ThirdSpiralWalls, 68);
        }

        private static void ReviewWalls(FieldGeometrySnapshot geometry, int[,] walls, float clearance)
        {
            for (int row = 0; row < walls.GetLength(0); row++)
            {
                var triangle = geometry.Find(walls[row, 0]);
                triangle.ReviewedBoundaryEdges |= 1 << walls[row, 1];
                triangle.ReviewedBoundaryClearance = clearance;
                triangle.ReviewedBoundaryMaximumRadius = 80;
            }
        }

        internal static NavigationPoint StoryApproachOrigin(NavigationContext context, FieldGeometrySnapshot geometry, int uid)
        {
            if (context.LogicalMapKey != Map || !geometry.UsesReviewedBoundaryClearance(geometry.Find(203)))
                return context.Position;

            // Use the stock landing to keep the same short list of valid trigger
            // samples while the player winds around the spiral toward the doorway.
            switch (uid)
            {
                case 2:
                case 6: return new NavigationPoint(4229, -1585.143f, 531);
                case 4: return new NavigationPoint(2504, -2546.022f, 447);
                case 8: return new NavigationPoint(2807, -210, 1140);
                default: return context.Position;
            }
        }

        internal static float IntermediateRadius(NavigationContext context, FieldGeometrySnapshot geometry, RoutePlan route)
        {
            if (context.LogicalMapKey != Map || route.FieldSteeringWaypoints == null)
                return 0;

            foreach (int id in route.Corridor)
            {
                var triangle = geometry.Find(id);
                if (triangle != null && triangle.Floor == 2 && geometry.UsesReviewedBoundaryClearance(triangle))
                    return 16;
            }
            return 0;
        }
    }
}
