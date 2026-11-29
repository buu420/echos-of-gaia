using System;
using System.Linq;

namespace Memoria.Accessibility.Navigation
{
    internal static class CondePetiePassages
    {
        private const string Corridor = "field:1501:FBG_N28_CDPT_MAP481_CP_GL1_0";
        private const string ItemShop = "field:1509:FBG_N28_CDPT_MAP489_CP_TOL_0";
        internal const string Shrine = "field:1505:FBG_N28_CDPT_MAP485_CP_SHN_0";
        internal const string WeaponShop = "field:1503:FBG_N28_CDPT_MAP483_CP_STR_0";
        private const string CorridorBgi = "6992399ff7853ac42e41ae9db7b658e4d1b585ce1bc183fc1d9526beba42f6ff";
        private const string ItemShopBgi = "649d8ddc7aff7d0c5ad1ce27bfab827a4584c3e55193157e05b37f935bff9a3c";
        private const string CorridorGeometry = "23DFF3AC6F337AA29C9898741938FDBBC1C2684C8B60D055C32AC7004C159827";
        private const string ItemShopGeometry = "73D17820BED65F8C5AC2A65905960EE1F8C105989488D9642C3DCF1F927ADE94";
        private const string ShrineGeometry = "CC0CE64D8CED6484CDE69CAE129EFB42C3690177ED684EC97991FE5ECAC17D5D";
        private const string WeaponShopGeometry = "2691F221BF093D87EBBF0A2759911C30B3B1C06B58DBAF6F59542D4DC2DA12F5";
        private const float ZidaneRadius = 80;

        private static readonly int[,] CorridorWalls =
        {
            { 11, 0 }, { 12, 1 }, { 28, 2 }, { 34, 2 }, { 48, 0 }, { 50, 1 }, { 131, 2 }, { 132, 0 }
        };

        private static readonly int[,] ItemShopWalls =
        {
            { 0, 0 }, { 1, 1 }, { 22, 1 }, { 51, 2 }, { 81, 1 }, { 92, 2 }
        };

        internal static void ReviewGeometry(string map, string walkmesh, FieldGeometrySnapshot geometry)
        {
            if (geometry.Radius != ZidaneRadius) return;

            if (map == Corridor && walkmesh == CorridorBgi &&
                FieldNativeGeometryContract.Fingerprint(map, geometry) == CorridorGeometry)
                ReviewWalls(geometry, CorridorWalls, 64);
            if (map == ItemShop && walkmesh == ItemShopBgi &&
                FieldNativeGeometryContract.Fingerprint(map, geometry) == ItemShopGeometry)
                ReviewWalls(geometry, ItemShopWalls, 78);
        }

        private static void ReviewWalls(FieldGeometrySnapshot geometry, int[,] walls, float clearance)
        {
            // These opposing walls apply native collision forces that center Zidane
            // in a passage narrower than his static diameter. Plan with the
            // reviewed clearance while keeping the native radius and collision.
            for (int row = 0; row < walls.GetLength(0); row++)
            {
                var triangle = geometry.Find(walls[row, 0]);
                int edge = walls[row, 1];
                triangle.ReviewedBoundaryEdges |= 1 << edge;
                triangle.ReviewedBoundaryClearance = clearance;
                triangle.ReviewedBoundaryMaximumRadius = ZidaneRadius;
            }
        }

        internal static float IntermediateRadius(string map, FieldGeometrySnapshot geometry, RoutePlan route)
        {
            if ((map != Corridor && map != ItemShop) || route.FieldSteeringWaypoints == null || route.Corridor == null)
                return 0;
            foreach (int id in route.Corridor)
            {
                var triangle = geometry.Find(id);
                if (triangle != null && geometry.UsesReviewedBoundaryClearance(triangle))
                    return 12;
            }
            return 0;
        }

        internal static bool IsStockShrine(NavigationContext context, FieldGeometrySnapshot geometry)
        {
            return context.LogicalMapKey == Shrine && context.PlayerIdentity == 14 &&
                geometry?.Fingerprint == ShrineGeometry && geometry.Radius == 88;
        }

        internal static bool IsStockWeaponShop(NavigationContext context, FieldGeometrySnapshot geometry)
        {
            return context.LogicalMapKey == WeaponShop && context.PlayerIdentity == 11 &&
                geometry?.Fingerprint == WeaponShopGeometry && geometry.Radius == ZidaneRadius;
        }

        internal static RoutePlan ReviewRoute(NavigationContext context, NavigationTarget target,
            FieldGeometrySnapshot geometry, NavigationPoint[] candidates, Func<NavigationPoint, NavigationPoint[], RoutePlan> planLeg)
        {
            if (target.RequireInwardApproach || candidates.Length == 0)
                return null;
            var via = PassagePoints(context, target, geometry);
            if (via == null) return null;

            var legs = new RoutePlan[via.Length + 1];
            var origin = context.Position;
            for (int i = 0; i < via.Length; i++)
            {
                var point = via[i];
                var support = geometry.At(point);
                if (support == null) return null;
                point = new NavigationPoint(point.X, support.Height(point), point.Z);
                legs[i] = planLeg(origin, new[] { point });
                if (!legs[i].Success) return null;
                origin = point;
            }
            var last = planLeg(origin, candidates);
            if (!last.Success) return null;
            legs[via.Length] = last;

            last.Origin = context.Position;
            last.Length = legs.Sum(leg => leg.Length);
            if (legs.Any(leg => leg.FieldSteeringWaypoints != null))
                last.FieldSteeringWaypoints = legs.SelectMany(leg => leg.FieldSteeringWaypoints ?? leg.Waypoints).ToArray();
            last.Waypoints = legs.SelectMany(leg => leg.Waypoints).ToArray();
            last.Corridor = legs.SelectMany((leg, index) => index == 0 ? leg.Corridor : leg.Corridor.Skip(1)).ToArray();
            return last;
        }

        private static NavigationPoint[] PassagePoints(NavigationContext context, NavigationTarget target, FieldGeometrySnapshot geometry)
        {
            var physical = target.PhysicalIdentity;
            var origin = context.Position;
            int scenario = context.StoryProgress;
            if (IsStockWeaponShop(context, geometry) && scenario >= 6100 && scenario <= 6130 && target.UseApprovedApproaches &&
                physical.Kind == TargetKind.FieldActor && physical.NativeId == 5 && origin.X < 540 && origin.Z < -500)
            {
                // Step away from Richard before crossing between the watchmen.
                return new[] { new NavigationPoint(500, 1, -500) };
            }
            if (!IsStockShrine(context, geometry)) return null;
            if (scenario == 6100 && target.UseApprovedApproaches && physical.Kind == TargetKind.FieldActor && physical.NativeId == 15 &&
                origin.X >= -420 && origin.X < -180 && origin.Z > -2250 && origin.Z < -2000)
            {
                // Move out of Kelley's collision before turning toward Vivi.
                return new[] { new NavigationPoint(-300, 160, -1940) };
            }
            if (scenario >= 6110 && scenario <= 6130 && physical.Kind == TargetKind.FieldExit && physical.NativeId == 9 &&
                origin.X >= 1700 && origin.Z >= -3150 && origin.Z < 1200 && Math.Abs(origin.Y + 2) <= 16)
            {
                // The right side of the lower walkway passes Derek. Prove
                // both sides of that stretch on the real walkmesh.
                return new[] { new NavigationPoint(2460, -2, -850), new NavigationPoint(2460, -2, 1200) };
            }
            return null;
        }
    }
}
