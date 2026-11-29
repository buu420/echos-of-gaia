using Memoria.Accessibility.Navigation;

namespace FF9Access.Tests
{
    internal static class CondePetiePassagesTests
    {
        public static void ShrineReturnPlansEachLegBeforeJoiningTheOriginalExit()
        {
            var context = ShopArrival();
            var geometry = ShrineGeometry();
            var target = Exit();
            var end = new NavigationPoint(-2598, -2, 3100);
            int calls = 0;
            var expectedOrigin = new[] { context.Position, new NavigationPoint(2460, -2, -850), new NavigationPoint(2460, -2, 1200) };
            var expectedEnd = new[] { expectedOrigin[1], expectedOrigin[2], end };

            var route = CondePetiePassages.ReviewRoute(context, target, geometry, new[] { end }, (origin, candidates) =>
            {
                int leg = calls++;
                TestAssert.Equal(expectedOrigin[leg], origin);
                TestAssert.Equal(expectedEnd[leg], candidates[0]);
                return new RoutePlan
                {
                    Success = true, Length = 1, Origin = origin, ApproachPoint = candidates[0],
                    Waypoints = candidates, Corridor = new[] { leg, leg + 1 }, PhysicalId = target.PhysicalIdentity
                };
            });

            TestAssert.Equal(3, calls);
            TestAssert.Equal(3f, route.Length);
            TestAssert.Equal(context.Position, route.Origin);
            TestAssert.Equal(end, route.ApproachPoint);
            TestAssert.Equal(4, route.Corridor.Length);
            TestAssert.Equal(target.PhysicalIdentity, route.PhysicalId.Value);
        }

        public static void AFailedDetourLeavesTheOriginalRoutePlannerInControl()
        {
            var context = ShopArrival();
            var target = Exit();
            var geometry = ShrineGeometry();
            int calls = 0;
            var end = new[] { new NavigationPoint(-2598, -2, 3100) };

            TestAssert.Equal<RoutePlan>(null, CondePetiePassages.ReviewRoute(context, target, geometry, end,
                (origin, candidates) => { calls++; return new RoutePlan { Failure = RouteFailure.UnsafeSegment }; }));
            TestAssert.Equal(1, calls);

            geometry.Fingerprint = "different scene state";
            TestAssert.Equal<RoutePlan>(null, CondePetiePassages.ReviewRoute(context, target, geometry, end,
                (origin, candidates) => { calls++; return new RoutePlan(); }));
            TestAssert.Equal(1, calls);
        }

        private static NavigationContext ShopArrival()
        {
            return new NavigationContext
            {
                LogicalMapKey = CondePetiePassages.Shrine, PlayerIdentity = 14, StoryProgress = 6130,
                Position = new NavigationPoint(2527, 0, -2753)
            };
        }

        private static NavigationTarget Exit()
        {
            return new NavigationTarget
            {
                Id = new TargetIdentity(TargetKind.FieldExit, CondePetiePassages.Shrine, 9), IsInteractive = true
            };
        }

        private static FieldGeometrySnapshot ShrineGeometry()
        {
            return new FieldGeometrySnapshot
            {
                Radius = 88, Fingerprint = "CC0CE64D8CED6484CDE69CAE129EFB42C3690177ED684EC97991FE5ECAC17D5D",
                Triangles = new[] { new FieldTriangle { Id = 0, Enabled = true, RuntimeEnabled = true,
                    Vertices = new[] { new NavigationPoint(1000, -2, -3000), new NavigationPoint(5000, -2, -3000), new NavigationPoint(1000, -2, 5000) } } }
            };
        }
    }
}
