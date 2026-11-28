using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class AlexandriaRescueBridge
    {
        internal const int Entrance = 14, Stairs = 15, Middle = 16;
        private static readonly int[] EntranceTriangles = { 5, 8, 10, 11, 13, 16, 66, 75, 144, 147, 148, 149, 157, 159 };

        internal static int StoryLanding(int progress)
        {
            if (progress < 5075 || progress >= 5200) return 0;
            return progress >= 5100 && progress < 5120 ? Entrance : Stairs;
        }

        internal static int PlayerUid(int progress)
        {
            switch (StoryLanding(progress))
            {
                case Entrance: return 4;
                case Stairs: return 21;
                default: return -1;
            }
        }

        // The three dock components in the original BGI with floor 1 disabled.
        // The stairs side includes the long spiral and its lower exit.
        internal static int BoardingRegion(int triangle)
        {
            if (Array.BinarySearch(EntranceTriangles, triangle) >= 0) return Entrance;
            if (triangle >= 168 && triangle <= 174) return Middle;
            if ((triangle >= 0 && triangle <= 120) || (triangle >= 125 && triangle <= 129) ||
                (triangle >= 142 && triangle <= 167 && triangle != 150 && triangle != 153))
                return Stairs;
            return 0;
        }

        // The quads' push and Confirm handlers share the original docking test.
        internal static bool CanBoard(int uid, int motion, int phase, int angle)
        {
            if (motion != 0 || phase < 0 || phase > 3) return false;
            if (uid == Middle) return phase == 1 && angle == 8;
            return (uid == Entrance || uid == Stairs) && (phase % 2 == 0 ? angle == 16 : angle == 0);
        }

        // Native 1202, Zidane's tag 15. The rider may reach either outer landing.
        // The middle stop is reachable only when the rider is at the north end.
        internal static string DismountCue(int shownUid, int side, int boardAngle, int angle)
        {
            if ((shownUid != 4 && shownUid != 21) || (angle != 0 && angle != 8 && angle != 16)) return null;
            bool stairs;
            if (side == 2 && boardAngle == 8)
            {
                if (angle == 8) return shownUid == 21 ? "Middle. Confirm." : null;
                stairs = angle == 16;
            }
            else if ((side == 0 || side == 1) && (boardAngle == 0 || boardAngle == 16))
            {
                if (angle == 8) return (side == 0 ? boardAngle == 0 : boardAngle == 16) ? "Middle. Confirm." : null;
                stairs = (boardAngle == angle) == (side == 1);
            }
            else
                return null;

            return stairs ? "Stairs. Confirm." : "Entrance. Confirm.";
        }
    }
}
