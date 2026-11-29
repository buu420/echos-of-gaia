using Memoria.Accessibility.Navigation;

namespace FF9Access.Tests
{
    internal static class MountainPathStatueTests
    {
        public static void EachPickupHonorsItsOwnNativeAcquisitionBit()
        {
            var firstTrail = MountainPathStatues.Find("field:1550:FBG_N29_CPMP_MAP510_CM_MP0_0", 10, 10);
            var upperTrail = MountainPathStatues.Find("field:1551:FBG_N29_CPMP_MAP511_CM_MP1_0", 9, 9);
            var yellow = MountainPathStatues.Find("field:1555:FBG_N29_CPMP_MAP515_CM_MP5_0", 6, 6);
            var green = MountainPathStatues.Find("field:1557:FBG_N29_CPMP_MAP517_CM_MP7_0", 5, 5);
            var rows = new[] { firstTrail, upperTrail, yellow, green };
            var globals = new byte[924];
            for (int i = 0; i < rows.Length; i++)
            {
                var statue = rows[i];
                TestAssert.True(statue != null);
                TestAssert.Equal(2864 + i, statue.FinishedBit);
                TestAssert.True(statue.Offered(State(globals)));
                globals[358] = (byte)(1 << i);
                TestAssert.False(statue.Offered(State(globals)));
                TestAssert.True(rows[(i + 1) % rows.Length].Offered(State(globals)));
                TestAssert.False(statue.Exclamation(State(globals)));
                globals[358] = 0;
            }
            TestAssert.True(MountainPathStatues.Find(firstTrail.Map, 9, 10) == null);
            TestAssert.True(MountainPathStatues.Find("field:1550:modified-scene", 10, 10) == null);
            TestAssert.False(firstTrail.Offered(State(new byte[358])));
        }

        public static void ReturnStatueUsesItsLowerSupportAndNativeCompletionFlag()
        {
            var receiver = MountainPathStatues.Find("field:1554:FBG_N29_CPMP_MAP514_CM_MP4_0", 4, 4);
            var globals = new byte[924];
            TestAssert.True(receiver.Offered(State(globals)));
            TestAssert.False(receiver.Exclamation(State(globals)));
            TestAssert.True(receiver.AllowsApproach(new NavigationPoint(1327, -170, 1228), 21));
            TestAssert.False(receiver.AllowsApproach(new NavigationPoint(1327, 2200, 1228), 78));
            TestAssert.False(receiver.AllowsApproach(new NavigationPoint(1327, 499.5f, 1228), 21));

            globals[358] = 255;
            TestAssert.True(receiver.Offered(State(globals)));
            TestAssert.True(receiver.Exclamation(State(globals)));
            globals[7381 / 8] |= (byte)(1 << (7381 % 8));
            TestAssert.False(receiver.Offered(State(globals)));
        }

        private static ScriptSnapshot State(byte[] globals)
        {
            return new ScriptSnapshot(globals, null, null);
        }
    }
}
