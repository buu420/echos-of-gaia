namespace Memoria.Accessibility.Navigation
{
    internal static class IifaTreeWalkways
    {
        private const string FirstRoots = "field:1751:FBG_N32_IFUG_MAP565_IU_EUG_0";
        private const string SecondRoots = "field:1752:FBG_N32_IFUG_MAP565A_IU_EUG_1";
        private const string FirstRootsGeometry = "4A273F3266F26852A8ECEBE99CAD311BFC39E5FBFF319D9572D7D18C5272685B";
        private const string SecondRootsGeometry = "7332A8B5F6D3C68F748179F2A08DD3ED3893B557517BAE79EFDD1FB01357A2A9";

        private static readonly NavigationPoint[] FirstExitRegion =
        {
            new NavigationPoint(-843, 0, -130), new NavigationPoint(-1027, 0, -24),
            new NavigationPoint(-752, 0, 288), new NavigationPoint(-537, 0, 207)
        };
        private static readonly NavigationPoint[] SecondExitRegion =
        {
            new NavigationPoint(1648, 0, 596), new NavigationPoint(1506, 0, 440),
            new NavigationPoint(1021, 0, 842), new NavigationPoint(1145, 0, 959)
        };
        private static readonly int[,] FirstWalls = { {58, 1, 64}, {59, 0, 71}, {60, 2, 64}, {62, 1, 64} };
        private static readonly int[,] SecondWalls =
        {
            {49, 1, 75}, {50, 0, 75}, {51, 1, 75},
            {86, 2, 73}, {100, 0, 75}, {101, 1, 75}, {102, 0, 75}
        };

        internal static bool TryReview(NavigationContext context, NavigationTarget target, FieldGeometrySnapshot geometry,
            out FieldGeometrySnapshot reviewed, out float intermediateArrival)
        {
            reviewed = geometry;
            intermediateArrival = 0;
            if (context == null || target == null || geometry == null || geometry.Radius != 80 ||
                geometry.Generation != context.Generation || target.Generation != context.Generation ||
                !target.IsInteractive || target.InteractionUid >= 0 || target.RequireInwardApproach || target.SelectDestinationInMenu ||
                target.NextFields == null || target.NextFields.Length != 1 || target.ApproachCandidates == null ||
                target.ApproachCandidates.Length == 0)
                return false;

            var exit = target.PhysicalIdentity;
            if (exit.Kind != TargetKind.FieldExit || exit.MapKey != context.LogicalMapKey ||
                (target.Id.Kind != TargetKind.FieldExit && target.Id.Kind != TargetKind.Story))
                return false;

            bool first = exit.MapKey == FirstRoots && exit.NativeId == 4 && target.NextFields[0] == 1752 &&
                geometry.Fingerprint == FirstRootsGeometry && MatchesRegion(target.InteractionRegion, FirstExitRegion);
            bool second = exit.MapKey == SecondRoots && exit.NativeId == 5 && target.NextFields[0] == 1753 &&
                geometry.Fingerprint == SecondRootsGeometry && MatchesRegion(target.InteractionRegion, SecondExitRegion);
            if (!first && !second) return false;

            // The native Push handlers require signed height greater than 500 or 900.
            // Match their lower-floor supports before applying any planning clearance.
            foreach (var point in target.ApproachCandidates)
            {
                var floor = geometry.At(point);
                if (floor == null || floor.Floor != 0 || point.Y >= (first ? -500.5f : -900.5f) ||
                    floor.Id < (first ? 76 : 20) || floor.Id > (first ? 79 : 26))
                    return false;
            }

            // The original controller uses wall forces through these bends at radius 80.
            // Only this exit plan gets the measured allowance on the listed boundaries.
            var triangles = (FieldTriangle[])geometry.Triangles.Clone();
            var walls = first ? FirstWalls : SecondWalls;
            for (int i = 0; i < walls.GetLength(0); i++)
            {
                int id = walls[i, 0];
                var wall = triangles[id];
                triangles[id] = new FieldTriangle
                {
                    Id = wall.Id, Floor = wall.Floor, Vertices = wall.Vertices, RadiusVertices = wall.RadiusVertices,
                    Neighbors = wall.Neighbors, Enabled = wall.Enabled, RuntimeEnabled = wall.RuntimeEnabled,
                    Attributes = wall.Attributes, TraversalCost = wall.TraversalCost, Native = wall.Native,
                    ReviewedBoundaryEdges = 1 << walls[i, 1], ReviewedBoundaryClearance = walls[i, 2],
                    ReviewedBoundaryMaximumRadius = 80
                };
            }
            reviewed = new FieldGeometrySnapshot
            {
                Generation = geometry.Generation, Triangles = triangles, Radius = geometry.Radius,
                ActiveTriangle = geometry.ActiveTriangle, AttributeMask = geometry.AttributeMask,
                BlockedAttributes = geometry.BlockedAttributes, Fingerprint = geometry.Fingerprint
            };
            intermediateArrival = 20;
            return true;
        }

        private static bool MatchesRegion(NavigationPoint[] actual, NavigationPoint[] expected)
        {
            if (actual == null || actual.Length != expected.Length) return false;
            for (int i = 0; i < expected.Length; i++)
                if (!actual[i].Equals(expected[i])) return false;
            return true;
        }
    }
}
