using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class PalaceDoorways
    {
        // These stock regions share the same projected X/Z with other landings.
        // Only their physical floor can present the doorway or fire its touch script.
        public static Func<NavigationPoint, bool> Floor(int field, int sid, int uid, string script)
        {
            if (uid != sid || (field != 2217 && field != 2220) ||
                FieldExitFunctions.Possible(field, sid, script).Length != 1)
                return null;

            if (field == 2217)
            {
                switch (uid)
                {
                    case 2: return point => At(point, 2621);
                    case 3: return point => At(point, 2625);
                    case 4: return point => At(point, 3246);
                    case 5: return point => At(point, 4306);
                    case 6:
                    case 7: return point => Math.Round(point.Y) < 1300;
                    case 8:
                    case 9: return point => Math.Round(point.Y) < 3400;
                    case 10: return point => Math.Round(point.Y) > 4800;
                }
            }
            else
            {
                switch (uid)
                {
                    case 9:
                    case 10:
                    case 13: return point => At(point, 0);
                    case 11: return point => At(point, 757);
                    case 12: return point => At(point, 1537);
                }
            }
            return null;
        }

        internal const string StairwellMesh = "b2633f1f96037a918b0d901e41e3f5162cc3f1094aea1e362a811a3b43e97e8d";
        internal const string LibraryMesh = "fd033a4a1041934dedcbd717850ce2d2510d4b2f792027f7a77092f42b732d89";
        internal const string ShadowChamberMesh = "be8e79099954eec5659f4577745665e2da8d15661647dd0fd261746b412a76af";
        internal const string TopLevelMesh = "32b9c9a38e3ce97aa627724813fec1aa1b3a1b0bfd125eaee6ba8e33dc0efa6d";

        internal static void ReviewGeometry(int field, string walkmesh, FieldGeometrySnapshot geometry)
        {
            if (geometry.Radius <= 80 || geometry.Radius > 120)
                return;
            // The native controller's wall forces center a wide character in
            // these stock passages. Only the reviewed wall edges receive the
            // corresponding planner clearance. Live movement uses the native radius.
            if (field == 2217 && walkmesh == StairwellMesh)
            {
                // The lower balcony runs around the room to its Library doorway.
                // Keep the clearance change on that balcony's native outer walls.
                foreach (var triangle in geometry.Triangles)
                {
                    int id = triangle.Id;
                    if ((id < 192 || id > 198) && (id < 258 || id > 296) ||
                        triangle.Floor != 5 || Array.Exists(triangle.Vertices, vertex => vertex.Y != 2621))
                        continue;
                    for (int edge = 0; edge < 3; edge++)
                        if (geometry.IsNativeOuterBoundary(triangle, edge))
                            ReviewWall(geometry, id, edge, 94);
                }
                ReviewWall(geometry, 192, 1, 108);
                ReviewWall(geometry, 194, 0, 108);
                // The separate Fire Chamber landing has two narrow walk-outs.
                // These walls belong to the native approaches to those doors.
                ReviewWall(geometry, 70, 1, 110);
                ReviewWall(geometry, 74, 2, 110);
                ReviewWall(geometry, 75, 1, 110);
                ReviewWall(geometry, 76, 2, 110);
                ReviewWall(geometry, 77, 1, 110);
                ReviewWall(geometry, 78, 1, 110);
                ReviewWall(geometry, 78, 2, 110);
                ReviewWall(geometry, 79, 1, 100);
                ReviewWall(geometry, 80, 0, 100);
                ReviewWall(geometry, 81, 1, 100);
                ReviewWall(geometry, 82, 0, 100);
                ReviewWall(geometry, 82, 2, 100);
            }
            else if (field == 2220 && walkmesh == LibraryMesh)
            {
                ReviewWall(geometry, 32, 1, 104);
                ReviewWall(geometry, 33, 1, 104);
                ReviewWall(geometry, 36, 1, 96);
                ReviewWall(geometry, 62, 1, 96);
                ReviewWall(geometry, 79, 2, 96);
                ReviewWall(geometry, 83, 0, 96);
                ReviewWall(geometry, 159, 1, 104);
                for (int id = 133; id <= 138; id++)
                {
                    var ramp = geometry.Find(id);
                    if (ramp == null || ramp.Floor != 4)
                        continue;
                    for (int edge = 0; edge < 3; edge++)
                        if (!geometry.Permitted(geometry.Find(ramp.Neighbors[edge])))
                            ReviewWall(geometry, id, edge, 96);
                }
            }
            else if (field == 2221 && walkmesh == ShadowChamberMesh)
            {
                // Far-side ramp to the Stairwell doorway.
                ReviewWall(geometry, 0, 2, 110);
                ReviewWall(geometry, 41, 1, 110);
                ReviewWall(geometry, 83, 1, 110);
                // Library-side ramp to the other Stairwell doorway.
                ReviewWall(geometry, 91, 0, 110);
                ReviewWall(geometry, 107, 2, 110);
                // Both directions on the staircase revealed by the shadows.
                ReviewWall(geometry, 99, 0, 110);
                ReviewWall(geometry, 147, 1, 110);
                ReviewWall(geometry, 148, 2, 110);
                ReviewWall(geometry, 150, 0, 110);
                ReviewWall(geometry, 152, 2, 110);
                ReviewWall(geometry, 154, 0, 110);
                ReviewWall(geometry, 156, 0, 110);
                ReviewWall(geometry, 158, 2, 110);
                ReviewWall(geometry, 160, 0, 110);
                ReviewWall(geometry, 161, 1, 110);
                ReviewWall(geometry, 163, 1, 110);
            }
            else if (field == 2222 && walkmesh == TopLevelMesh)
            {
                // The alcove at the far end of the altar platform is a
                // walkable dead end. Its two outer walls pinch the only portal.
                ReviewWall(geometry, 39, 1, 110);
                ReviewWall(geometry, 39, 2, 110);
            }
        }

        internal static float IntermediateRadius(string map, FieldGeometrySnapshot geometry, RoutePlan route)
        {
            if (map != "field:2217:FBG_N38_SDPL_MAP654_SP_MHL_0" &&
                map != "field:2220:FBG_N38_SDPL_MAP655_SP_MT2_0" &&
                map != "field:2221:FBG_N38_SDPL_MAP656_SP_MT3_0" &&
                map != "field:2222:FBG_N38_SDPL_MAP657_SP_MBS_0" ||
                route.FieldSteeringWaypoints == null || route.Corridor == null)
                return 0;
            foreach (int id in route.Corridor)
            {
                var triangle = geometry.Find(id);
                if (triangle != null && geometry.UsesReviewedBoundaryClearance(triangle))
                    return 22;
            }
            return 0;
        }

        private static void ReviewWall(FieldGeometrySnapshot geometry, int id, int edge, float clearance)
        {
            var triangle = geometry.Find(id);
            if (!geometry.Permitted(triangle) || geometry.Permitted(geometry.Find(triangle.Neighbors[edge])) ||
                triangle.Native == null || !triangle.Native.FloorDelta.Equals(default(NavigationPoint)))
                return;
            triangle.ReviewedBoundaryEdges |= 1 << edge;
            triangle.ReviewedBoundaryClearance = clearance;
            triangle.ReviewedBoundaryMaximumRadius = 120;
        }

        private static bool At(NavigationPoint point, int height) => Math.Round(point.Y) == height;
    }
}
