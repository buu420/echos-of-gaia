namespace Memoria.Accessibility.Navigation
{
    internal static class FossilRooWalkways
    {
        private const int PlayerRadius = 80;
        private const string MoogleJunction = "c9c1c55250da0ed675fc13b3153d677f74f376d5de5342b275780d42262d2ade";
        private const string SwitchJunction = "4f1ff7416eea4af00338086aa87cad3f9175cf923969b4623aa017dc28512ea3";

        private static readonly Wall[] MoogleJunctionWalls =
        {
            new Wall(3, 1, 0, new NavigationPoint(2566, 1179, -2216), new NavigationPoint(2347, 1188, -2078)),
            new Wall(5, 1, 0, new NavigationPoint(2347, 1188, -2078), new NavigationPoint(2223, 1204, -2018)),
            new Wall(70, 1, 1, new NavigationPoint(573, -312, -2145), new NavigationPoint(825, -321, -2198), 74),
            new Wall(71, 0, 1, new NavigationPoint(927, -321, -2364), new NavigationPoint(770, -321, -2346), 74),
            new Wall(94, 2, 2, new NavigationPoint(825, -321, -2198), new NavigationPoint(996, -321, -2205), 74)
        };

        private static readonly Wall[] SwitchJunctionWalls =
        {
            new Wall(68, 0, 2, new NavigationPoint(-1595, -2015, -90), new NavigationPoint(-1426, -2023, 432), 48)
        };

        // On these continuous stock walkways the native controller can use
        // wall forces through bends where a static radius-80 sweep is blocked.
        // Only the listed planning edges use the measured allowance.
        internal static void ReviewGeometry(int map, string bgiHash, FieldGeometrySnapshot geometry)
        {
            if (geometry == null || geometry.Radius != PlayerRadius || geometry.AttributeMask != 255 || geometry.BlockedAttributes != 0x80)
                return;

            Wall[] walls = map == 1418 && bgiHash == MoogleJunction ? MoogleJunctionWalls :
                map == 1419 && bgiHash == SwitchJunction ? SwitchJunctionWalls : null;
            if (walls == null) return;
            foreach (var wall in walls)
                if (!wall.Matches(geometry.Find(wall.Triangle))) return;

            foreach (var wall in walls)
            {
                var triangle = geometry.Find(wall.Triangle);
                triangle.ReviewedBoundaryEdges |= 1 << wall.Edge;
                triangle.ReviewedBoundaryClearance = wall.Clearance;
                triangle.ReviewedBoundaryMaximumRadius = PlayerRadius;
            }
        }

        internal static float IntermediateRadius(NavigationContext context, NavigationTarget target, FieldGeometrySnapshot geometry, RoutePlan route)
        {
            if (context.LogicalMapKey != "field:1419:FBG_N27_FSLR_MAP472_FR_DN2_0") return 0;
            var exit = target.PhysicalIdentity;
            var corridor = route.Corridor;
            var wall = geometry.Find(68);
            if (exit.Kind != TargetKind.FieldExit || (exit.NativeId != 9 && exit.NativeId != 10) ||
                route.FieldSteeringWaypoints == null || corridor == null ||
                wall == null || !geometry.UsesReviewedBoundaryClearance(wall)) return 0;

            // ServiceChar pushes about thirty units away from the tight turn.
            // Accept those intermediate waypoint positions at the original
            // body radius. The final doorway still uses normal arrival bounds.
            for (int i = 1; i < corridor.Length; i++)
                if ((corridor[i - 1] == 67 && corridor[i] == 68) || (corridor[i - 1] == 68 && corridor[i] == 67))
                    return 40;
            return 0;
        }

        private readonly struct Wall
        {
            internal readonly int Triangle, Edge, Clearance;
            private readonly int _floor;
            private readonly NavigationPoint _from, _to;

            internal Wall(int triangle, int edge, int floor, NavigationPoint from, NavigationPoint to, int clearance = 77)
            {
                Triangle = triangle;
                Edge = edge;
                Clearance = clearance;
                _floor = floor;
                _from = from;
                _to = to;
            }

            internal bool Matches(FieldTriangle triangle)
            {
                var native = triangle?.Native;
                int next = (Edge + 1) % 3;
                return native != null && triangle.Floor == _floor && native.FloorDelta.Equals(default(NavigationPoint)) &&
                    native.RuntimeNeighbors[Edge] < 0 && native.NativeNeighbors[Edge] < 0 &&
                    native.OriginalVertices[Edge].Equals(_from) && native.OriginalVertices[next].Equals(_to) &&
                    native.CrossingVertices[Edge].Equals(new NavigationPoint(_from.X, -_from.Y, _from.Z)) &&
                    native.CrossingVertices[next].Equals(new NavigationPoint(_to.X, -_to.Y, _to.Z));
            }
        }
    }
}
