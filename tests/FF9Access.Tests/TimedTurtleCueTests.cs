using System.Collections.Generic;
using Memoria.Accessibility.AudioDescriptions;

namespace FF9Access.Tests
{
    internal static class TimedTurtleCueTests
    {
        public static void AFailedSubmissionNeverReplaysAStaleTurn()
        {
            var reader=new TimedTurtleCue();var spoken=new List<string>();
            reader.Observe(0,text=>false);
            reader.Observe(1,Accept);
            reader.Observe(1,Accept);
            TestAssert.Equal(1,spoken.Count);TestAssert.Equal("Stop",spoken[0]);
            reader.Observe(0,Accept);
            TestAssert.Equal("Go",spoken[1]);
            bool Accept(string text){spoken.Add(text);return true;}
        }

        public static void StopStartsAtVisibleTurnAndGoWaitsForTheWatchFlag()
        {
            TestAssert.Equal<int?>(TimedTurtleCue.Away, TimedTurtleCue.ReadDirection(0, 7470, 0, false));
            TestAssert.Equal<int?>(TimedTurtleCue.Stop, TimedTurtleCue.ReadDirection(0, 7470, 1, false));
            TestAssert.Equal<int?>(TimedTurtleCue.Stop, TimedTurtleCue.ReadDirection(1, 7478, 4, false));
            TestAssert.Equal<int?>(TimedTurtleCue.Away, TimedTurtleCue.ReadDirection(0, 7478, 5, false));
            TestAssert.Equal<int?>(null, TimedTurtleCue.ReadDirection(255, 7466, 0, false));
        }

        public static void BeingCaughtIsAnnouncedOnceBeforeTheNextAttempt()
        {
            var reader = new TimedTurtleCue();
            var spoken = new List<string>();
            reader.Observe(1, Accept);
            reader.Observe(2, Accept);
            reader.Observe(2, Accept);
            reader.Observe(0, Accept);
            TestAssert.Equal(3, spoken.Count);
            TestAssert.Equal("Caught. Back to the start.", spoken[1]);

            bool Accept(string text) { spoken.Add(text); return true; }
        }

        public static void NoCueWhileTheNativeGameIsHiddenAndTheNextAttemptReadsCurrentState()
        {
            var reader=new TimedTurtleCue();int announcements=0;
            reader.Observe(0,Accept);reader.Observe(null,Accept);reader.Observe(255,Accept);
            TestAssert.Equal(1,announcements);
            reader.Observe(0,Accept);TestAssert.Equal(2,announcements);
            bool Accept(string text){announcements++;return true;}
        }
    }
}
