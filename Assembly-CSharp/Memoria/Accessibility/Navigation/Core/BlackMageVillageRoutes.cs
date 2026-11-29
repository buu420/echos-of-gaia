using System;
using System.Linq;

namespace Memoria.Accessibility.Navigation
{
    internal static class BlackMageVillageRoutes
    {
        internal const int ItemShop = 1460;
        internal const string Map = "field:1460:FBG_N30_BMVL_MAP540_BV_ITM_0";
        internal const string Walkmesh = "55156b337c200efd621ec2b62545b3fcccab81e22f4d326aa27990da8bd8164d";
        internal const string Background = "ad0f0fa5fd5cf3d7d270a0ea628cc5c4504173108787ecdb94dda855d3d62479";
        internal const string Director = "745b052c9935e2f633ea810fb69e659bd31412d3d4bcf2ca929667f02f95ca50";
        internal const string Player = "94130da73d67d0de1d785c69f77709a8712e94ca885a1b764f01c56a2f45723f";
        internal const string InnExit = "070b4a89441e852b7b769bc1a3e6c4fffeb0acf6133776dccb1d580b5fe70115";
        internal const int AlleyPassage = 11;
        internal const int EntrancePassage = 12;
        internal const string AlleyPassageScript = "a52fb0d123ed49f60e66ec048ec088ecfb95522eaac99842d6537ace7e1e9687";
        internal const string EntrancePassageScript = "b26cafa0c86f1b77e3cab5220c77651a1a191878cb604ab8d095685f8fb2adb2";

        private static readonly int[] PassageFloor = { 96, 97, 98 };
        private static readonly int[] AlleySupports = { 38, 88, 89 };
        private static readonly int[] EntranceSupports = { 62, 63, 64, 69, 73 };

        internal static bool FirstVisit(NavigationContext context)
        {
            return context != null && context.CanControl && context.LogicalMapKey == Map &&
                context.StoryProgress >= 6170 && context.StoryProgress <= 6212;
        }

        internal static bool InnDoor(int field, int sid, int uid, string hash)
        {
            return field == ItemShop && sid == 7 && uid == 7 && hash == InnExit;
        }

        internal static int PassageTrigger(NavigationContext context, FieldGeometrySnapshot mesh)
        {
            if (!FirstVisit(context) || mesh == null || mesh.Generation != context.Generation ||
                mesh.AttributeMask != 255 || mesh.BlockedAttributes != 128 || mesh.Radius != 80)
                return -1;

            // SID0 disables floor 4 on entry. The two stock approach regions open
            // it and remove themselves. Floor 3 separately guards the ladder.
            foreach (int id in PassageFloor)
            {
                var triangle = mesh.Find(id);
                if (triangle == null || triangle.Floor != 4 || triangle.Enabled || triangle.RuntimeEnabled)
                    return -1;
            }
            var start = mesh.Find(mesh.ActiveTriangle);
            if (!mesh.Permitted(start) || !start.Contains(context.Position) ||
                Math.Abs(start.Height(context.Position) - context.Position.Y) > 2)
                return -1;

            var connected = FieldActorApproaches.Connected(mesh);
            bool fromAlley = AlleySupports.Any(connected.Contains);
            bool fromEntrance = EntranceSupports.Any(connected.Contains);
            if (fromAlley == fromEntrance) return -1;
            return fromAlley ? AlleyPassage : EntrancePassage;
        }

        internal static NavigationPoint[] PassageApproaches(FieldGeometrySnapshot mesh,
            int uid, NavigationPoint[] region, NavigationPoint[] candidates, Func<NavigationPoint, bool> nativeFirst,
            Func<NavigationPoint, bool> presented)
        {
            int[] supports = uid == AlleyPassage ? AlleySupports : EntranceSupports;
            float margin = FieldAnalogMovement.ArrivalRadius(mesh.Radius, 1) + 0.5f;
            return FieldStoryRegionApproaches.Read(true, true, candidates, nativeFirst,
                point => Array.IndexOf(supports, mesh.At(point)?.Id ?? -1) >= 0 &&
                    FieldRegionApproaches.CanStopInside(region, point, margin) && presented(point), region[0]);
        }

        internal static bool PassageHandoff(NavigationContext context, NavigationTarget planned, NavigationTarget current)
        {
            if (!FirstVisit(context) || planned == null || current == null ||
                !planned.PhysicalId.HasValue || planned.IsInteractive || !planned.Id.Equals(current.Id) ||
                planned.PhysicalIdentity.Equals(current.PhysicalIdentity))
                return false;

            var physical = planned.PhysicalIdentity;
            return physical.Kind == TargetKind.FieldActor &&
                (physical.NativeId == EntrancePassage || physical.NativeId == AlleyPassage);
        }

        internal static NavigationTarget ViaPassage(NavigationTarget destination, NavigationTarget passage)
        {
            var approach = FieldTargetCatalog.Copy(passage);
            approach.Id = destination.Id;
            approach.Category = destination.Category;
            approach.PhysicalId = passage.PhysicalIdentity;
            approach.Label = destination.Label + " via the item shop passage";
            approach.Availability = "Walk through the passage, then select the destination again.";
            return approach;
        }
    }
}
