using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class AlexandriaHallWalkways
    {
        private const string Hall = "field:1821:FBG_N02_ALXC_MAP860_AC_RYH_0";
        private const string HallBgi = "71c4638ad273ec7f7c4108d1f11a73ff863058e63b23eebe198b28237ca9f86a";
        private const string GarnetDoor = "e28203416693ded63a9a8d45c354366cfc91931b07907352d60b99f9fbf723a0";
        private const string ZidaneDoor = "a40d14326b0995cad940f9f41467349c638171d838866ce4a2a1864988133c8c";
        private static readonly NavigationPoint[] WestQuad =
        {
            new NavigationPoint(-3739, 0, 1836), new NavigationPoint(-3739, 0, 1476),
            new NavigationPoint(-2449, 0, 1476), new NavigationPoint(-2449, 0, 1866)
        };

        internal static bool TryWestDoor(NavigationContext context, FieldGeometrySnapshot geometry, string bgiHash,
            int uid, int sid, string scriptHash, out NavigationPoint stage, out NavigationPoint entry)
        {
            stage = entry = default(NavigationPoint);
            if (context == null || context.LogicalMapKey != Hall || !context.CanControl || uid != sid ||
                bgiHash != HallBgi || geometry == null || geometry.Generation != context.Generation)
                return false;
            int scenario = context.StoryProgress;
            if (uid == 9 && context.PlayerIdentity == 13 && scenario >= 8340 && scenario < 8400 && scriptHash == GarnetDoor ||
                uid == 10 && context.PlayerIdentity == 11 && scenario >= 8600 && scenario < 8800 && scriptHash == ZidaneDoor)
                return TryDoorLeg(geometry, out stage, out entry);
            return false;
        }

        internal static bool TryWestStage(NavigationTarget target, FieldGeometrySnapshot geometry, NavigationPoint[] candidates,
            out NavigationPoint stage, out NavigationPoint entry)
        {
            stage = entry = default(NavigationPoint);
            if (target == null || geometry == null || target.Generation != geometry.Generation || candidates == null ||
                !target.IsInteractive || !target.RequireInwardApproach || target.SelectDestinationInMenu ||
                target.NextFields == null || target.NextFields.Length != 1 || target.NextFields[0] != 2008 ||
                target.InteractionRegion == null || target.InteractionRegion.Length != WestQuad.Length)
                return false;

            var physical = target.PhysicalIdentity;
            if (physical.MapKey != Hall || physical.Kind != TargetKind.FieldExit ||
                (physical.NativeId != 9 && physical.NativeId != 10))
                return false;
            for (int i = 0; i < WestQuad.Length; i++)
                if (!target.InteractionRegion[i].Equals(WestQuad[i])) return false;

            return TryDoorLeg(geometry, out stage, out entry) && Array.IndexOf(candidates, entry) >= 0;
        }

        internal static bool IsWestGuidanceLeg(NavigationContext context, NavigationTarget target, FieldGeometrySnapshot geometry,
            NavigationPoint aim)
        {
            if (context == null || !context.CanControl || context.LogicalMapKey != Hall || !context.Position.IsFinite || !aim.IsFinite ||
                !TryWestStage(target, geometry, target?.ApproachCandidates, out var stage, out var entry) ||
                geometry.Generation != context.Generation)
                return false;

            var position = context.Position;
            var support = geometry.Find(geometry.ActiveTriangle);
            if (!geometry.Permitted(support) || (support.Id != 20 && support.Id != 40) ||
                !support.Contains(position) || Math.Abs(support.Height(position) - position.Y) >= 1 || Math.Abs(aim.Y - entry.Y) >= 0.01f)
                return false;

            float length = FieldGeometrySnapshot.Horizontal(stage, entry);
            float x = (entry.X - stage.X) / length;
            float z = (entry.Z - stage.Z) / length;
            float fromX = position.X - stage.X, fromZ = position.Z - stage.Z;
            float aimX = aim.X - entry.X, aimZ = aim.Z - entry.Z;
            float along = fromX * x + fromZ * z;

            // Keep guidance at the ordinary stage until this verified diagonal.
            // The native controller was replayed from both sides of its four-unit band.
            return along >= -4.01f && along <= 130.01f && Math.Abs(fromZ * x - fromX * z) <= 4.01f &&
                Math.Abs(aimX * x + aimZ * z) <= 0.01f && Math.Abs(aimZ * x - aimX * z) <= 4.01f;
        }

        private static bool TryDoorLeg(FieldGeometrySnapshot geometry, out NavigationPoint stage, out NavigationPoint entry)
        {
            stage = entry = default(NavigationPoint);
            if (geometry.Radius != 80 || geometry.AttributeMask != 255 || geometry.BlockedAttributes != 0x80 ||
                geometry.Triangles.Length != 142)
                return false;

            var stagingFloor = geometry.Find(40);
            var insideFloor = geometry.Find(20);
            var wall = geometry.Find(21);
            var beyond = geometry.Find(77);
            if (!geometry.Permitted(stagingFloor) || !geometry.Permitted(insideFloor) || !geometry.Permitted(wall) ||
                beyond?.Native == null || !beyond.Enabled || !beyond.RuntimeEnabled ||
                geometry.Permitted(beyond) || beyond.Attributes != 0xA0 ||
                stagingFloor.Floor != 0 || insideFloor.Floor != 0 || wall.Floor != 0 || beyond.Floor != 1 ||
                wall.Native == null || wall.Neighbors[0] != 77 || wall.Native.NativeNeighbors[0] != 77 ||
                insideFloor.Native == null || insideFloor.Neighbors[1] >= 0 || insideFloor.Native.NativeNeighbors[1] >= 0 ||
                insideFloor.Neighbors[2] != stagingFloor.Id || insideFloor.Native.NativeNeighbors[2] != stagingFloor.Id ||
                !wall.Vertices[0].Equals(new NavigationPoint(-2528, 498, 1838)) ||
                !wall.Vertices[1].Equals(new NavigationPoint(-2528, 498, 1500)) ||
                !insideFloor.Vertices[1].Equals(new NavigationPoint(-2528, 498, 1500)) ||
                !insideFloor.Vertices[2].Equals(new NavigationPoint(-2362, 498, 1499)))
                return false;

            var expectedStage = new NavigationPoint(-2340, 473.9498f, 1640);
            var expectedEntry = new NavigationPoint(-2470, 498, 1570);
            if (!stagingFloor.Contains(expectedStage) || !insideFloor.Contains(expectedEntry) ||
                Math.Abs(stagingFloor.Height(expectedStage) - expectedStage.Y) >= 0.01f ||
                Math.Abs(insideFloor.Height(expectedEntry) - expectedEntry.Y) >= 0.01f ||
                !geometry.IsSegmentClear(expectedStage, expectedStage) ||
                !FieldRegionApproaches.CanStopInside(WestQuad, expectedEntry, FieldAnalogMovement.ArrivalRadius(geometry.Radius, 1)))
                return false;

            // The west region begins 79 units before the blocked support. Native
            // wall forces carry this diagonal onto the trigger at body radius 80.
            stage = expectedStage;
            entry = expectedEntry;
            return true;
        }
    }
}
