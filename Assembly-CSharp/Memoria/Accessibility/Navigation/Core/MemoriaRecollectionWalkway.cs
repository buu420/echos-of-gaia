using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class MemoriaRecollectionWalkway
    {
        internal const string Map = "field:2903:FBG_N45_CYSW_MAPX03_CW_1LY_1";
        private const string Walkmesh = "464a5383362cc5f8dfe0c32b6cfaf0ce867722f7810b66b8c3cf33bd2d052c2e";
        private const int PlayerRadius = 64;
        private const int OutsideEdge = 2;

        internal static void ReviewGeometry(string walkmesh, FieldGeometrySnapshot geometry)
        {
            if (walkmesh != Walkmesh || geometry.Radius != PlayerRadius)
                return;

            var side = geometry.Find(43);
            var end = geometry.Find(49);
            var corner = new NavigationPoint(-1159, 2838, -117);
            if (!geometry.Permitted(side) || !geometry.Permitted(end) ||
                !geometry.IsNativeOuterBoundary(side, OutsideEdge) || !geometry.IsNativeOuterBoundary(end, OutsideEdge) ||
                !side.Vertices[0].Equals(corner) || !side.Vertices[2].Equals(new NavigationPoint(-1162, 2838, 246)) ||
                !end.Vertices[0].Equals(new NavigationPoint(-1402, 2838, -117)) || !end.Vertices[2].Equals(corner))
                return;

            // The original wall forces let the controller reach the search prompt
            // inside the static radius. Limit the planning clearance to these two edges.
            ReviewEdge(side);
            ReviewEdge(end);
        }

        private static void ReviewEdge(FieldTriangle triangle)
        {
            triangle.ReviewedBoundaryEdges |= 1 << OutsideEdge;
            triangle.ReviewedBoundaryClearance = 28;
            triangle.ReviewedBoundaryMaximumRadius = PlayerRadius;
        }

        internal static bool IsFinalSearchApproach(int triangle, NavigationPoint position, NavigationPoint destination)
        {
            return (triangle == 43 || triangle == 49) && Math.Abs(position.Y - 2838) <= 1 && position.Z <= 45 &&
                Math.Abs(destination.X + 1191) <= 1 && Math.Abs(destination.Y - 2838) <= 1 &&
                Math.Abs(destination.Z + 89) <= 1;
        }
    }
}
