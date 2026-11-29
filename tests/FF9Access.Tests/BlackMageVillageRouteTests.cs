using Memoria.Accessibility.Navigation;

namespace FF9Access.Tests
{
    internal static class BlackMageVillageRouteTests
    {
        public static void EachArrivalUsesTheWalkTriggerOnItsSideOfTheClosedPassage()
        {
            var context = Context();
            var mesh = ClosedMesh();
            TestAssert.Equal(BlackMageVillageRoutes.EntrancePassage, BlackMageVillageRoutes.PassageTrigger(context, mesh));
            mesh.ActiveTriangle = 34;
            context.Position = mesh.Find(34).Center;
            TestAssert.Equal(BlackMageVillageRoutes.AlleyPassage, BlackMageVillageRoutes.PassageTrigger(context, mesh));
            context.Position = mesh.Find(8).Center;
            TestAssert.Equal(-1, BlackMageVillageRoutes.PassageTrigger(context, mesh));
        }

        public static void OpeningThePassageRemovesThePrerequisiteAndKeepsTheLadderFloorSeparate()
        {
            var context = Context();
            var mesh = ClosedMesh();
            mesh.Find(94).Enabled = true;
            mesh.Find(94).RuntimeEnabled = true;
            TestAssert.Equal(BlackMageVillageRoutes.EntrancePassage, BlackMageVillageRoutes.PassageTrigger(context, mesh));
            foreach (int id in new[] { 96, 97, 98 })
            {
                mesh.Find(id).Enabled = true;
                mesh.Find(id).RuntimeEnabled = true;
            }
            TestAssert.Equal(-1, BlackMageVillageRoutes.PassageTrigger(context, mesh));
            context.LogicalMapKey = "field:1460:another-scene";
            TestAssert.False(BlackMageVillageRoutes.FirstVisit(context));
        }

        public static void InnDoorFacingRequiresTheStockRegionAndDestinationAliasKeepsItsSelection()
        {
            TestAssert.True(BlackMageVillageRoutes.InnDoor(1460, 7, 7, BlackMageVillageRoutes.InnExit));
            TestAssert.False(BlackMageVillageRoutes.InnDoor(1460, 7, 5, BlackMageVillageRoutes.InnExit));
            TestAssert.False(BlackMageVillageRoutes.InnDoor(1460, 7, 7, "changed"));
            var context = Context();
            var exit = new NavigationTarget
            {
                Id = new TargetIdentity(TargetKind.FieldExit, context.LogicalMapKey, 7),
                Label = "Exit to Mage Village, Inn", Category = NavigationCategory.Exits,
                Generation = context.Generation, IsInteractive = true, NextFields = new[] { 1454 }
            };
            var gate = new NavigationTarget
            {
                Id = new TargetIdentity(TargetKind.FieldActor, context.LogicalMapKey, 11),
                ApproachCandidates = new[] { context.Position }, RequireInwardApproach = true,
                UseApprovedApproaches = true, Generation = context.Generation
            };
            var via = BlackMageVillageRoutes.ViaPassage(exit, gate);
            TestAssert.Equal(exit.Id, via.Id);
            TestAssert.Equal(gate.Id, via.PhysicalIdentity);
            TestAssert.Equal(NavigationCategory.Exits, via.Category);
            TestAssert.True(via.RequireInwardApproach);
            TestAssert.False(via.IsInteractive);
            TestAssert.True(via.NextFields == null);
            TestAssert.Equal(1454, exit.NextFields[0]);
            TestAssert.True(BlackMageVillageRoutes.PassageHandoff(context, via, exit));
            TestAssert.False(BlackMageVillageRoutes.PassageHandoff(context, via, via));
            TestAssert.False(BlackMageVillageRoutes.PassageHandoff(context, exit, exit));
        }

        private static NavigationContext Context()
        {
            return new NavigationContext
            {
                Generation = 1, LogicalMapKey = BlackMageVillageRoutes.Map, CanControl = true, StoryProgress = 6208,
                Position = new NavigationPoint(10, 0, 10)
            };
        }

        private static FieldGeometrySnapshot ClosedMesh()
        {
            return new FieldGeometrySnapshot
            {
                ActiveTriangle = 8, Generation = 1, Radius = 80, AttributeMask = 255,
                Triangles = new[]
                {
                    Triangle(8, 0, 0, true, 62), Triangle(62, 0, 90, true, 8),
                    Triangle(34, 0, 350, true, 88), Triangle(88, 2, 450, true, 34),
                    Triangle(94, 3, 540, false), Triangle(96, 4, 660, false), Triangle(97, 4, 800, false),
                    Triangle(98, 4, 940, false)
                }
            };
        }

        private static FieldTriangle Triangle(int id, int floor, int x, bool enabled, int neighbor = -1)
        {
            return new FieldTriangle
            {
                Id = id, Floor = floor, Enabled = enabled, RuntimeEnabled = enabled,
                Neighbors = new[] { neighbor, -1, -1 },
                Vertices = new[] { new NavigationPoint(x, 0, 0), new NavigationPoint(x + 70, 0, 0), new NavigationPoint(x, 0, 70) }
            };
        }
    }
}
