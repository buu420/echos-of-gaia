using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class MountainPathStatues
    {
        internal sealed class Statue
        {
            internal readonly string Map, RegionScript, PlayerScript, Background, Walkmesh, Label;
            internal readonly int Field, Region, Player, CallbackTag, FinishedBit;
            internal readonly int[] Support;

            internal Statue(int field, string scene, int region, string regionScript, int player, string playerScript,
                int callbackTag, int finishedBit, string background, string walkmesh, int[] support, string label)
            {
                Field = field;
                Map = "field:" + field + ":" + scene;
                Region = region;
                RegionScript = regionScript;
                Player = player;
                PlayerScript = playerScript;
                CallbackTag = callbackTag;
                FinishedBit = finishedBit;
                Background = background;
                Walkmesh = walkmesh;
                Support = support;
                Label = label;
            }

            internal bool Offered(ScriptSnapshot state)
            {
                return state != null && state.Read(0, 1, FinishedBit) == 0;
            }

            internal bool Exclamation(ScriptSnapshot state)
            {
                return Field == 1554 && state?.Read(0, 5, 358) == 255;
            }

            internal bool AllowsApproach(NavigationPoint point, int triangle)
            {
                // The receiver's XZ region also overlaps the upper branch.
                // Its native Push and Confirm both require rounded PSX Y > -500.
                return point.IsFinite && Array.IndexOf(Support, triangle) >= 0 &&
                    (Field != 1554 || Math.Round(point.Y, MidpointRounding.ToEven) < 500);
            }
        }

        // The four stock pickup regions dispatch to the controlled Zidane. The
        // return statue at 1554 dispatches to the same actor by its explicit UID.
        // A stone's inventory name belongs to the game's own choice dialogue.
        private static readonly Statue[] Statues =
        {
            new Statue(1550, "FBG_N29_CPMP_MAP510_CM_MP0_0", 10,
                "d459fa659d607c04ef60918f6a5212dab7bfdeb4d8fc0eeff5bb7a2f41bd3099", 13,
                "f67cf7b9dad4b7f393020305c92c5b6ae681aee46b68d3e9c7bc587e091c422d", 48, 2864,
                "6cb10f9dd194506761c7ad238f0317ccd0a02ca1123b0ff6c19d93b360e2541a",
                "52595ed4a1af7b4d0d7ca056bb53241ce044ae518ca306ef5c4231cc3e653d0c",
                new[] { 39, 140, 141 }, "Carved statue"),
            new Statue(1551, "FBG_N29_CPMP_MAP511_CM_MP1_0", 9,
                "7a81ec629ed1f554b1fbcc102638b91085c7b95148a3dae790fac94948cd5f32", 10,
                "4baada2c3321d35f79d0dc38042ff81619292efbadcc5e22400a58ed0fc13574", 15, 2865,
                "61ddc6f28aacf2534a52a710284143ac94ccb5e16a08a33b53c803fbe9430701",
                "c337a7415630b990d3c89e81cec7c2451ead0fe918f8dbe653af3217869ad4bd",
                new[] { 113, 114, 117, 118 }, "Carved statue"),
            new Statue(1554, "FBG_N29_CPMP_MAP514_CM_MP4_0", 4,
                "edb16762f3e85ea8320ccdef4b103b615d2146a0b0b042f5090276d511cc1b60", 5,
                "d482c1d070335051e8da680b8b44610af188a762b1ae36b48547c5176a81f6ca", 16, 7381,
                "a7c556bcec13663644ddfb4a1bb17bfa7caba8b3e96ab6f61cb8e3435391090a",
                "49c4b3985ee5f1224b4cd0c87e01501b392e436c16bc5e0b53f2c273ee91a85d",
                new[] { 8, 11, 20, 21, 22, 23, 25, 26, 27 }, "Large stone statue"),
            new Statue(1555, "FBG_N29_CPMP_MAP515_CM_MP5_0", 6,
                "7cfc7b9ecdc6ffe520b46377d6756c2b5d5f32b048c4418b04463a7f95e1f87f", 7,
                "aa994bdc8d5fd8d614d78cc4d50a42fd81bed183ae8c6ec9cdd53ac7092f1db6", 22, 2866,
                "894e07fd72ec6794f6d42edf691a08f7594b0b7d1c1f91f010a2aceda19f8ea0",
                "93fdeddd74995ebea893178cb3f9deb2a047dd45bec7ee20fb16fca503ec2a3d",
                new[] { 3, 81, 82, 83 }, "Carved statue"),
            new Statue(1557, "FBG_N29_CPMP_MAP517_CM_MP7_0", 5,
                "f55cd12d77678934b7f4ed2e4972254c1876df47bc5b11c320a748ea84159fb8", 7,
                "5c7d0019f200fb58be9d5db045b52d27f5dfd60c0aa8059536eb2ae82a3789ab", 14, 2867,
                "dc56917e511728777b0ab2b89b221281ffafa88ff1c6739239eeb079b1c7aa5a",
                "8aac163273b1f668ecfad50855bbe7efa18393e35bb8eb357286e27511c0b3ac",
                new[] { 99, 100, 102, 105, 134, 135 }, "Carved statue")
        };

        internal static Statue Find(string map, int uid, int sid)
        {
            if (uid != sid) return null;
            foreach (var statue in Statues)
                if (statue.Map == map && statue.Region == sid)
                    return statue;
            return null;
        }
    }
}
