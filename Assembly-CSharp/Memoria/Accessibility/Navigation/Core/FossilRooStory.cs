using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class FossilRooStory
    {
        private const int SwitchThree = 0x10;
        private const int SwitchOne = 0x40;
        private const int SwitchTwo = 0x80;

        // After the vine area's director disables triangles 62–64 and 91–94,
        // these are the native walking components for Switch 3 and its onward passage.
        private static readonly int[] SwitchThreeLedge = { 5, 34, 35, 38, 42, 43, 44, 45, 46, 51, 67 };
        private static readonly int[] VineEntrance = { 15, 16, 20, 21, 22, 25, 27, 173, 174, 175, 176, 177, 178, 179, 180 };
        private static readonly int[] ExitPassage =
        {
            17, 18, 19, 23, 24, 26, 28, 29, 30, 31, 32, 33, 37, 39, 40, 48, 52, 53, 54, 55, 56, 57, 58, 59,
            60, 61, 69, 70, 71, 72, 78, 79, 80, 81, 82, 83, 84, 85, 86, 87, 88, 89, 90,
            152, 153, 154, 155, 156, 157, 158, 159, 160, 161, 162, 163, 164, 165, 166, 167, 168, 169, 170, 171, 172
        };

        internal static bool TryVineTransit(int field, int activeTriangle, string action, out string label, out string instruction)
        {
            label = instruction = null;
            if (field != 1420) return false;
            if (action == "switch3" && Array.IndexOf(SwitchThreeLedge, activeTriangle) < 0)
            {
                label = "Climb the vines to Switch 3";
                instruction = "Press Confirm at the prompt beside the vines. Move left below the water jets, then climb to the upper-left ledge. Press Confirm at the ledge prompt.";
            }
            else if (action == "exit-gargant-route" && Array.IndexOf(ExitPassage, activeTriangle) < 0)
            {
                label = "Return to the pool for the exit gargant";
                instruction = "Switch 3 is set for the exit. Use the vines and the waterfall to get down to the pool, then Confirm at the prompt to climb out. Follow the lower-right path to the gargant.";
            }
            return label != null;
        }

        internal static int VineApproachLedge(int triangle)
        {
            if (Array.IndexOf(VineEntrance, triangle) >= 0) return 1;
            if (Array.IndexOf(SwitchThreeLedge, triangle) >= 0) return 2;
            if (Array.IndexOf(ExitPassage, triangle) >= 0) return 3;
            return 0;
        }

        // Player tag 26 supplies the dismount prompts. The side and height come
        // from the original branch value and the prompt that is displayed now.
        internal static string ClimbInstruction(int flags, int dismount)
        {
            bool exitRoute = (flags & SwitchThree) != 0;
            if (dismount == 5)
                return "Press Confirm to climb out of the pool. " + (exitRoute ? "Follow the lower-right path to the gargant." : "Return to the vines for Switch 3.");
            if (!exitRoute && dismount == 1)
                return "Press Confirm to step onto the upper-left ledge with Switch 3.";
            return exitRoute ? "Use the direction controls to climb down or let the waterfall carry you into the pool. Press Confirm at the pool prompt." :
                "Move left along the vines below the water jets, then climb to the upper-left ledge. Press Confirm at the ledge prompt.";
        }

        internal static string DismountPrompt(int dismount)
        {
            if (dismount == 1) return "Switch 3 ledge. Press Confirm to step off the vines.";
            if (dismount == 5) return "Pool. Press Confirm to climb out.";
            return null;
        }

        internal static string Label(int field, string action, int flags)
        {
            switch (action)
            {
                case "switch1":
                    return (flags & SwitchTwo) == 0 ? "Change Switch 1 for the ride toward Switch 2" : "Restore Switch 1 for the ride back to the moogles";
                case "switch2": return "Change Switch 2 to open the onward gargant route";
                case "switch3": return "Change Switch 3 for the gargant to the exit";
                case "switch4-return-course": return "Restore Switch 4 for the ride to the vine chamber";
                case "north-route": return "Take the upper passage to the Switch 1 gargant";
                case "south-route": return "Take the lower passage to the gargant toward Switch 4";
                case "enter-hub": return "Enter the moogle junction";
                case "enter-central-hub": return "Continue to Switch 4 and the next boarding room";
                case "enter-far-hub": return "Enter the vine chamber";
                case "return-hub":
                    return field == 1407 ? "Return to the moogles. Switch 2 must be changed for this gargant to go onward" :
                        "Return to the moogles for the gargant at the lower passage";
                case "return-switch4": return "Return to Switch 4 to restore the gargant route to the vines";
                case "return-switch3": return "Return to the vines. Switch 3 still needs to change for the gargant to reach the exit";
                case "toward-switch1": return "Take the passage to Switch 1";
                case "return-switch1": return "Head back to the return gargant for Switch 1";
                case "toward-switch2": return "Follow the passage to Switch 2";
                case "toward-switch3": return "Return to the vine chamber";
                case "leave-switch1":
                    return (flags & SwitchTwo) == 0 ? "Head to the gargant for the ride toward Switch 2" : "Head to the gargant for the ride back to the moogles";
                case "leave-switch2": return "Follow the passage back to the return gargant for Switch 1";
                case "leave-side-ledge": return "Leave the side ledge for the Switch 2 passage";
                case "return-from-side-ledge": return "Leave the side ledge for the return gargant";
                case "return-from-wrong-course": return "Take the passage to the gargant back to the moogles";
                case "continue-main-course": return "Take the passage to the gargant for the vine chamber";
                case "exit-gargant-route": return "Take the passage to the gargant for the Fossil Roo exit";
                case "pick-flower": return "Pick a flower for the gargant";
                case "feed-gargant":
                    string destination = RideDestination(field, flags);
                    return destination == null ? "Feed the flower to the gargant" : "Feed the flower to the gargant for " + destination;
                default: return "Return to the main route";
            }
        }

        private static string RideDestination(int field, int flags)
        {
            switch (field)
            {
                case 1405: return "the moogle junction";
                case 1406: return "the Switch 1 passage";
                case 1407: return "the passage toward Switch 4";
                case 1408: return "the vine chamber";
                case 1409: return (flags & SwitchThree) != 0 ? "the Fossil Roo exit" : null;
                case 1410: return "the Switch 1 passage";
                case 1412: return (flags & SwitchOne) != 0 ? "the passage toward Switch 2" : "the moogle junction";
                case 1413: return "the moogle junction";
                case 1415: return "the Switch 4 passage";
                default: return null;
            }
        }
    }
}
