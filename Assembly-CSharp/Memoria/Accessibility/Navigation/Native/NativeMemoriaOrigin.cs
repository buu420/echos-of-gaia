namespace Memoria.Accessibility.Navigation
{
    internal static class NativeMemoriaOrigin
    {
        private const string Space = "field:2921:FBG_N45_CYSW_MAPX21_CW_SPC_1";
        private const string SpaceMesh = "19492db5349a19c453238875433239dc27ab7ef81b1d7ea24615333355cfb486";
        private const string PlayerScript = "6ed2a56cdccd143b6c5eec79d2259715a5e22f3aa19c179f691f7fd6957ee632";
        private const string DirectorScript = "428af335dbd2420719f8231515b2f33422e0815f78f92923d47076e5dff9a075";

        internal static bool TryAppend(NavigationContext context, CatalogResult catalog)
        {
            if (context == null || !context.CanInspect || context.LogicalMapKey != Space ||
                context.PlayerIdentity != 5 || context.StoryProgress < 11750 ||
                !EventInput.IsProcessingInput || !EventInput.IsMovementControl)
                return false;

            var engine = NativeSceneReferences.Read<EventEngine>();
            var player = engine?.GetControlChar() as Actor;
            var director = engine?.GetObjUID(0);
            if (player == null || player.sid != 5 || player.uid != 5 || player.model != 98 ||
                player.state != EventEngine.stateRunning ||
                player.ebData == null || NativeFieldTargets.Fingerprint(player.ebData) != PlayerScript ||
                director == null || director.sid != 0 || director.ebData == null ||
                NativeFieldTargets.Fingerprint(director.ebData) != DirectorScript ||
                engine.fieldmap == null || NativeFieldTargets.CurrentBgiHash(engine.fieldmap) != SpaceMesh)
                return false;

            // The stock scene reads directional input and moves Zidane with POS3.
            // It stops accepting movement when map byte 39 starts a scene change.
            var variables = engine.GetMapVar();
            if (variables == null || variables.Length <= 39 || variables[39] != 0)
                return false;

            const string forward = "Hold Up to move through the Origin toward the Crystal World.";
            string story = context.StoryProgress < 11760
                ? forward + " Advance the dialogue when it appears."
                : forward;
            catalog.Targets.Add(StoryTargetCatalog.Information(context, 11760, story, story));
            AddExit(catalog, context, 2922, forward);
            AddExit(catalog, context, 2919, "Hold Down to return to the Gate to Space.");
            return true;
        }

        private static void AddExit(CatalogResult catalog, NavigationContext context, int destination, string instruction)
        {
            catalog.Targets.Add(new NavigationTarget
            {
                Id = new TargetIdentity(TargetKind.FieldExit, context.LogicalMapKey, destination),
                Category = NavigationCategory.Exits,
                Label = instruction,
                Availability = instruction,
                Position = context.Position,
                Generation = context.Generation,
                ApproachCandidates = new NavigationPoint[0]
            });
        }
    }
}
