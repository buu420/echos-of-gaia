using Memoria.Accessibility.Navigation;

namespace FF9Access.Tests
{
    internal static class ChestContactRouteTests
    {
        private const string Room = "field:558:FBG_N11_LDBM_MAP163_LB_HUS_0";
        private static readonly NavigationPoint TargetChest = new(619, 21, 232);
        private static readonly NavigationPoint OtherChest = new(316, 21, 238);
        private static readonly NavigationPoint Origin = new(-651, 21, 612);

        public static void RouteStopsWhereTheRequestedChestWinsPushSelection()
        {
            var geometry = Floor();
            var target = Chest();
            var context = new NavigationContext { Generation = 1, LogicalMapKey = Room, Position = Origin };
            var contacts = new FieldChestContact(6, new[]
            {
                new FieldPushCollider(6, TargetChest, 346), new FieldPushCollider(7, OtherChest, 346)
            });
            var route = new FieldRoutePlanner().Plan(context, target, geometry, null, contacts);
            TestAssert.True(route.Success);
            float requested = FieldGeometrySnapshot.Horizontal(route.ApproachPoint, TargetChest);
            float other = FieldGeometrySnapshot.Horizontal(route.ApproachPoint, OtherChest);
            // Both installed Lindblum chests have the same native contact range.
            // The four-unit arrival circle must favor the target even if the player
            // stops closer to the other chest.
            TestAssert.True(requested + 4 < other - 4);
        }

        public static void NativeRosterOrderKeepsAnExactTieAcrossTheArrivalCircle()
        {
            var geometry = Floor();
            var point = new NavigationPoint(619, 21, -34);
            var first = new FieldPushCollider(6, TargetChest, 346);
            var second = new FieldPushCollider(7, TargetChest, 346);
            TestAssert.True(new FieldChestContact(6, new[] { first, second }).Accepts(point, geometry));
            TestAssert.False(new FieldChestContact(6, new[] { second, first }).Accepts(point, geometry));
        }

        public static void InRangeCenterCanStillLoseAtTheArrivalBoundary()
        {
            var geometry = Floor();
            var center = new NavigationPoint(619, 21, -111);
            var contacts = new FieldChestContact(6, new[] { new FieldPushCollider(6, TargetChest, 346) });
            TestAssert.False(contacts.Accepts(center, geometry));
            TestAssert.True(contacts.Accepts(new NavigationPoint(619, 21, -108), geometry));
        }

        private static NavigationTarget Chest() => new()
        {
            Id = new TargetIdentity(TargetKind.FieldActor, Room, 6), Generation = 1, IsInteractive = true,
            Position = TargetChest, ApproachCandidates = FieldActorApproaches.Create(Origin, TargetChest, 256, 346),
            ActorInteractionRange = new FieldActorInteractionRange(256, 346)
        };

        private static FieldGeometrySnapshot Floor()
        {
            var a = new NavigationPoint(-1200, 21, -1000);
            var b = new NavigationPoint(1800, 21, -1000);
            var c = new NavigationPoint(1800, 21, 1400);
            var d = new NavigationPoint(-1200, 21, 1400);
            return new FieldGeometrySnapshot
            {
                Generation = 1, Radius = 80, ActiveTriangle = 1,
                Triangles = new[]
                {
                    new FieldTriangle { Id = 0, Vertices = new[] { a, b, c }, Neighbors = new[] { -1, -1, 1 } },
                    new FieldTriangle { Id = 1, Vertices = new[] { a, c, d }, Neighbors = new[] { 0, -1, -1 } }
                }
            };
        }
    }
}
