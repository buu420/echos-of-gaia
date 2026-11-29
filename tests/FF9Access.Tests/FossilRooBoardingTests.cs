using Memoria.Accessibility.Navigation;

namespace FF9Access.Tests
{
    internal static class FossilRooBoardingTests
    {
        public static void ReplansOnlyWhenTheKnownFlowerRadiusChangesOnTheSameWalkmesh()
        {
            const string map = "field:1410:FBG_N27_FSLR_MAP468E_FR_SM1_0";
            var context = new NavigationContext
            {
                LogicalMapKey = map, StoryProgress = 5900, PlayerIdentity = 16, Generation = 1
            };
            var target = new NavigationTarget
            {
                Id = new TargetIdentity(TargetKind.FieldActor, map, 7), InteractionUid = 7, Generation = 1
            };
            var wall = new FieldTriangle
            {
                Id = 1, Enabled = true, RuntimeEnabled = true,
                ReviewedBoundaryEdges = 1 << 1, ReviewedBoundaryClearance = 80, ReviewedBoundaryMaximumRadius = 160
            };
            var geometry = new FieldGeometrySnapshot
            {
                AttributeMask = 255, Radius = 104, Triangles = new[] { wall }, Generation = 1
            };
            string planned = FieldNativeGeometryContract.Fingerprint(map, geometry);
            geometry.Radius = 160;
            TestAssert.True(FossilRooBoardingRoutes.RadiusChanged(context, target, geometry, 104, planned));
            TestAssert.False(FossilRooBoardingRoutes.RadiusChanged(context, target, geometry, 80, planned));
            target.InteractionUid = 8;
            TestAssert.False(FossilRooBoardingRoutes.RadiusChanged(context, target, geometry, 104, planned));
            target.InteractionUid = 7;
            wall.Enabled = false;
            TestAssert.False(FossilRooBoardingRoutes.RadiusChanged(context, target, geometry, 104, planned));
        }
    }
}
