namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        internal static bool ReviewBlackMageVillage(NavigationContext context, CatalogResult catalog)
        {
            if (context == null || !context.CanControl || catalog == null)
                return false;
            LabelVillageRest(context, catalog);
            if (!BlackMageVillageRoutes.FirstVisit(context))
                return false;
            var engine = NativeSceneReferences.Read<EventEngine>();
            var player = engine?.GetControlChar() as Actor;
            var field = player?.fieldMapActorController?.fieldMap;
            if (!ReviewedPromptScene(context, engine, field, player, 14, BlackMageVillageRoutes.Player,
                    BlackMageVillageRoutes.Walkmesh, BlackMageVillageRoutes.Background, playerModel: 98) ||
                !ReviewedStockEntry(engine.GetObjUID(0), 0, BlackMageVillageRoutes.Director))
                return false;

            var mesh = ReadGeometryForStory(context);
            int uid = BlackMageVillageRoutes.PassageTrigger(context, mesh);
            if (uid < 0) return false;
            bool fromAlley = uid == BlackMageVillageRoutes.AlleyPassage;
            var quad = engine.GetObjUID(uid) as Quad;
            string script = fromAlley ? BlackMageVillageRoutes.AlleyPassageScript : BlackMageVillageRoutes.EntrancePassageScript;
            if (!ReviewedStockEntry(quad, uid, script) || quad.q == null || quad.n < 3 || quad.n > quad.q.Length ||
                !EventCollision.NavigationCanTriggerQuad(player, quad))
                return false;

            var surface = Surface(mesh, quad);
            var points = BlackMageVillageRoutes.PassageApproaches(mesh, uid, surface.Region, surface.Approaches,
                point => engine.NavigationTouchQuadAt(point.X, point.Z) == quad,
                point => StorySurfacePresented(field, point));
            if (points.Length == 0) return false;

            var passage = new NavigationTarget
            {
                Id = new TargetIdentity(TargetKind.FieldActor, context.LogicalMapKey, uid),
                Category = NavigationCategory.Objects,
                Label = "Item shop passage",
                Position = points[0], Generation = context.Generation, Evidence = VisibilityEvidence.ReviewedBackground,
                InteractionRegion = surface.Region, ApproachCandidates = points, UseApprovedApproaches = true,
                RequireInwardApproach = fromAlley
            };
            bool innPresent = fromAlley && ReviewedStockEntry(engine.GetObjUID(7), 7, BlackMageVillageRoutes.InnExit);
            var keeper = engine.GetObjUID(4) as Actor;
            bool keeperPresent = !fromAlley && keeper?.model == 53 && keeper.talkRad >= 95 && player.talkRad >= 40 &&
                ReviewedStockEntry(keeper, 4, "9ac1201d54ce06cb795450fb665e17e96a269289a16cd596476a8b5c0fc25a27");
            bool innListed = false;
            for (int i = 0; i < catalog.Targets.Count; i++)
            {
                var destination = catalog.Targets[i];
                var id = destination.PhysicalIdentity;
                bool inn = innPresent && id.Kind == TargetKind.FieldExit && id.NativeId == 7;
                bool shopkeeper = keeperPresent && id.Kind == TargetKind.FieldActor && id.NativeId == 4;
                if ((!inn && !shopkeeper) || !destination.IsInteractive || destination.Evidence == VisibilityEvidence.None)
                    continue;
                catalog.Targets[i] = BlackMageVillageRoutes.ViaPassage(destination, passage);
                innListed |= inn;
            }
            catalog.Targets.Add(passage);
            if (!innListed || context.StoryProgress < 6208 || context.StoryProgress >= 6210)
                return false;
            catalog.Targets.Add(StoryTargetCatalog.Wrap(context, 6210, passage, "Walk through the item shop toward the inn"));
            return true;
        }

        private static void LabelVillageRest(NavigationContext context, CatalogResult catalog)
        {
            if (context.LogicalMapKey != "field:1454:FBG_N30_BMVL_MAP539_BV_INN_0" ||
                context.StoryProgress < 6210 || context.StoryProgress >= 6212)
                return;
            var speaker = NativeSceneReferences.Read<EventEngine>()?.GetObjUID(12) as Actor;
            if (speaker?.model != 185 || !ReviewedStockEntry(speaker, 12,
                    "fa695e243d5d1721dd53e959606097ad79b75d31ffbd01a83cd9c5990f9699e7"))
                return;

            // Dagger's displayed name can be customized. Use this session's
            // observed speaker label and the original Rest choice.
            var speakerId = new TargetIdentity(TargetKind.FieldActor, context.LogicalMapKey, 12);
            foreach (var target in catalog.Targets)
                if (target.PhysicalIdentity.Equals(speakerId) && target.IsInteractive && target.StoryStepMilestone == 6212)
                    target.StoryAction = "Talk to " + target.Label + " and choose Rest";
        }
    }
}
