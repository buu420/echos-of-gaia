namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const string AlexandriaHallway = "field:1806:FBG_N02_ALXC_MAP041A_AC_H2F_1";
        private const string AlexandriaHallwayMesh = "11ae4a6bdf04d29d4dcce2c52e7d0e708f75b2d4f60424205a26495bdaef15f0";
        private const string AlexandriaHallwayBackground = "80d6adde26d911a418a1ad97a55c835457010e0a55acbe8ab24ddef015087e76";

        private static bool AlexandriaHallwayStairsPresented(NavigationContext context, FieldGeometrySnapshot geometry,
            FieldMap field, EventEngine engine, Actor player, Quad quad, string script)
        {
            if (context.LogicalMapKey != AlexandriaHallway ||
                FieldExitDestinations.UpperInwardDestination(1806, quad.sid, quad.uid, script) != 1821)
                return false;

            int story = context.StoryProgress;
            bool garnet = quad.uid == 9 && story >= 8340 && story < 8400 &&
                ReviewedPromptScene(context, engine, field, player, 16,
                    "a12bbf567e5dccd29cff0b0dc1b449f211af0ccbaa3d2ca4c3c33e3459b5aa18",
                    AlexandriaHallwayMesh, AlexandriaHallwayBackground);
            bool zidane = quad.uid == 6 && story >= 8600 && story < 8800 &&
                ReviewedPromptScene(context, engine, field, player, 14,
                    "2ac7fe494c19b88b799b59174bac6f4e5ba5bfc6365116ec69037d5004a6ea95",
                    AlexandriaHallwayMesh, AlexandriaHallwayBackground, playerModel: 98);
            if (!(garnet || zidane) || !ReviewedStockEntry(quad, quad.uid, script) ||
                !ReviewedStockEntry(engine.GetObjUID(0), 0,
                    "5fcc1e44463addd5f2a76338b593e8183384f44323dda3e5438a0420081c3f3c"))
                return false;

            // The lower camera shows the approach up this staircase. The actual door is on
            // the upper camera, and its approved points still have to prove the native jump.
            var step = geometry.Find(55);
            var stairs = new NavigationPoint(-930, 0, 836);
            return geometry.Permitted(step) && step.Contains(stairs) &&
                StorySurfacePresented(field, new NavigationPoint(stairs.X, step.Height(stairs), stairs.Z));
        }
    }
}
