using System;

namespace Memoria.Accessibility.AudioDescriptions
{
    public sealed class TimedTurtleCue
    {
        internal const int Away = 0;
        internal const int Stop = 1;
        internal const int Caught = 2;
        private int _spoken = -1;

        internal static int? ReadDirection(int facing, int animation, int frame, bool caught)
        {
            if (caught)
                return Caught;
            if (facing != 0 && facing != 1)
                return null;

            // Clip 7470 starts visibly turning before the watch flag sets.
            // On the turn back, wait for the native watch flag to clear.
            return facing == 1 || (animation == 7470 && frame > 0) ? Stop : Away;
        }

        public void Observe(int? facing, Func<string, bool> speak)
        {
            if (!facing.HasValue || facing.Value < Away || facing.Value > Caught)
            {
                _spoken = -1;
                return;
            }
            if (_spoken == facing.Value || speak == null)
                return;
            string text = facing.Value == Away ? "Go" : facing.Value == Stop ? "Stop" : "Caught. Back to the start.";
            if (speak(text))
                _spoken = facing.Value;
        }
    }
}
