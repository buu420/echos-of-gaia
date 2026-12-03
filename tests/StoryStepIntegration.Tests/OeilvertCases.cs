using System;
using System.Linq;
using Memoria.Accessibility.Navigation;

internal static partial class Program
{
    private static void OeilvertCases()
    {
        const string hallDirector = "43d3888a3fe128deb5cc613969900b7d1811bb23ac87dd6cc210e0c694615cfa";
        const string lightDirector = "4b5899848149ed91001b734b895ebf415a014987a5ac84edf5a6cfdcd16c8ad2";
        var story = new StoryTargetCatalog(Array.Empty<StoryStage>(), NativeStorySteps.Transit);
        story.SetPhaseSelector((counter, field, scripts) => NativeStorySteps.SelectPhase(counter, field, scripts));

        void CheckHallDoor(int counter, int nearest, int expected, string proof)
        {
            SetCounter(counter);
            var context = new NavigationContext { StoryProgress = counter, LogicalMapKey = "field:2252", Generation = 1, CanControl = true };
            var rows = new CatalogResult();
            foreach (int door in new[] { 3, 4 })
            {
                var position = new NavigationPoint(door == nearest ? 1 : 1000, 0, 0);
                rows.Targets.Add(new NavigationTarget
                {
                    Id = new TargetIdentity(TargetKind.FieldExit, context.LogicalMapKey, door),
                    Category = NavigationCategory.Exits, Label = "Door", Position = position, Generation = context.Generation,
                    ApproachCandidates = new[] { position }, NextFields = new[] { 2253 }
                });
            }
            story.Append(context, rows, 2252, scripts: sid => sid == 0 ? hallDirector : null);
            var next = rows.Targets.SingleOrDefault(row => row.Category == NavigationCategory.Story);
            Check(next != null && next.PhysicalIdentity.Kind == TargetKind.FieldExit && next.PhysicalIdentity.NativeId == expected, proof);
        }

        CheckHallDoor(9705, 3, 4, "Oeilvert Story takes the upper door even when the lower door is closer");
        CheckHallDoor(9710, 4, 3, "Oeilvert Story returns through the lower door after the orb turns red");
        CheckHallDoor(9740, 4, 3, "Oeilvert Story uses the lower entrance for the chamber of faces");

        int[] uids = { 6, 3, 9, 12 };
        string[] directions = { "upper-left", "upper-right", "lower-right", "lower-left" };
        for (int index = 0; index < uids.Length; index++)
        {
            int counter = 9715 + index * 5;
            SetCounter(counter);
            var phase = NativeStorySteps.SelectPhase(counter, 2254, sid => sid == 0 ? lightDirector : null);
            Check(phase != null && phase.ActionUids.SequenceEqual(new[] { uids[index] }) &&
                phase.Instruction == "Activate the " + directions[index] + " light", "Oeilvert offers the " + directions[index] + " light at the correct step");
        }
    }
}
