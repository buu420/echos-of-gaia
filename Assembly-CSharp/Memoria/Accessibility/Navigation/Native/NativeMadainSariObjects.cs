namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const string MadainSariRestingRoom = "field:1606:FBG_N34_MDSR_MAP578_MS_EKI_0";
        private const string MadainSariDiningPot =
            "559abfde4931c3ab19aab9b23b664346f32f9c126d3a3df53d2f03e1e8f8d348";
        private const string MadainSariPotPrompt =
            "1bf7983765bdb4cd2f2aa2acc8b8f6d24311d0a72447a8d349c1c17829f35593";
        private const string MadainSariRestingZidane =
            "a4ad5212e4fb6fb18f1e10cfb40e8050d0c8bc64d7ad711985a6b5f6ae7cdfbb";
        private const string MadainSariRestingBgi =
            "fbb43f74ad048540a99a4ef3af341183876c4bdd108d228ea74753762ea5dea5";
        private const string MadainSariRestingBgs =
            "40c47cf6959492e088930030fbbef40ec835950d734aa2e4bd42b8f4f222363a";
        private const string KitchenEikoScript =
            "fb6106278f51f99a2ea3049b9dee257c28290ac01bb42f366b23037982b906ab";
        private const int DiningPotUid = 12;
        private const int PotPromptUid = 22;
        private const int KitchenEikoUid = 36;

        internal static bool ReviewMadainSariPotStory(NavigationContext context, CatalogResult catalog)
        {
            if (context?.LogicalMapKey == MadainSariWalkways.Kitchen && context.CanControl && context.StoryProgress == 6640)
                return ReviewMadainSariPotDelivery(context, catalog);
            if (!MadainSariPotVisit(context)) return false;
            var pot = catalog.Find(new TargetIdentity(TargetKind.FieldActor, MadainSariRestingRoom, DiningPotUid));
            if (pot == null || pot.InteractionUid != PotPromptUid || !(pot.ApproachCandidates?.Length > 0))
                return false;

            catalog.Targets.Add(StoryTargetCatalog.Wrap(context, 6645, pot, "Pick up the cooking pot"));
            return true;
        }

        private static bool ReviewMadainSariPotDelivery(NavigationContext context, CatalogResult catalog)
        {
            var eiko = catalog.Find(new TargetIdentity(TargetKind.FieldActor, context.LogicalMapKey, KitchenEikoUid));
            if (eiko == null || !eiko.IsInteractive ||
                (eiko.Evidence != VisibilityEvidence.RenderedActor && eiko.Evidence != VisibilityEvidence.NativeInteractionIcon))
                return false;

            var engine = NativeSceneReferences.Read<EventEngine>();
            var actor = engine?.GetObjUID(KitchenEikoUid) as Actor;
            var map = engine?.GetMapVar();
            if (actor?.model != 443 || !ReviewedStockEntry(actor, KitchenEikoUid, KitchenEikoScript) ||
                map == null || map.Length <= 35 || map[35] != 1)
                return false;

            catalog.Targets.Add(StoryTargetCatalog.Wrap(context, 6645, eiko, "Give Eiko the cooking pot"));
            return true;
        }

        internal static void ReviewMadainSariObjects(NavigationContext context, CatalogResult catalog)
        {
            if (!MadainSariPotVisit(context) || catalog == null) return;
            var pot = catalog.Find(new TargetIdentity(TargetKind.FieldActor, MadainSariRestingRoom, DiningPotUid));
            if (pot == null || pot.Generation != context.Generation || pot.Category != NavigationCategory.Objects ||
                pot.Evidence != VisibilityEvidence.RenderedActor)
                return;

            var engine = NativeSceneReferences.Read<EventEngine>();
            var player = engine?.GetControlChar() as Actor;
            var field = player?.fieldMapActorController?.fieldMap;
            var quad = engine?.GetObjUID(PotPromptUid) as Quad;
            if (!MadainSariPotAvailable(context, engine, field, player, quad) ||
                !EventCollision.NavigationCanApproachTalkQuad(player, quad) && !IsQueuedStockQuadPush(engine, quad))
                return;

            var mesh = ReadGeometryForStory(context);
            if (mesh == null) return;
            var surface = Surface(mesh, quad);
            float margin = FieldAnalogMovement.ArrivalRadius(mesh.Radius, 1) + 0.5f;
            var points = FieldStoryRegionApproaches.Read(true, true, surface.Approaches,
                point => engine.NavigationTouchQuadAt(point.X, point.Z) == quad &&
                    engine.NavigationTalkQuadAt(point.X, point.Z) == quad,
                point => FieldRegionApproaches.CanStopInside(surface.Region, point, margin) &&
                    StorySurfacePresented(field, point), context.Position);
            if (points.Length == 0) return;

            // The rendered pot is moved by the callback. Its model does not
            // handle input. Route the selected object to the native table prompt.
            var identity = new TargetIdentity(TargetKind.FieldActor, MadainSariRestingRoom, PotPromptUid);
            pot.PhysicalId = identity;
            pot.InteractionUid = quad.uid;
            pot.InteractionRegion = surface.Region;
            pot.ApproachCandidates = points;
            pot.UseApprovedApproaches = true;
            pot.UseViewingPoint = false;
            pot.IsInteractive = true;
            pot.Availability = null;
            if (PresentedStoryPrompt(quad) && OnScreen(field, Vector(context.Position)))
                pot.Evidence = VisibilityEvidence.NativeInteractionIcon;

            var prompt = catalog.Find(identity);
            if (prompt != null)
                catalog.Targets.Remove(prompt);
        }

        internal static InteractionReadiness ReadMadainSariPotReadiness(NavigationContext context,
            EventEngine engine, Actor player, Quad quad)
        {
            if (context?.LogicalMapKey != MadainSariRestingRoom || quad?.uid != PotPromptUid)
                return null;
            return MadainSariPotAvailable(context, engine, player?.fieldMapActorController?.fieldMap, player, quad)
                ? ReadPresentedStoryPrompt(engine, player, quad, null, waitForTouch: true)
                : new InteractionReadiness();
        }

        private static bool MadainSariPotVisit(NavigationContext context)
        {
            return context != null && context.CanControl && context.LogicalMapKey == MadainSariRestingRoom &&
                FF9StateSystem.Common.FF9.fldMapNo == 1606 &&
                (context.StoryProgress == 6630 || context.StoryProgress == 6640);
        }

        private static bool MadainSariPotAvailable(NavigationContext context, EventEngine engine, FieldMap field,
            Actor player, Quad quad)
        {
            if (!MadainSariPotVisit(context) ||
                !ReviewedPromptScene(context, engine, field, player, 28, MadainSariRestingZidane,
                    MadainSariRestingBgi, MadainSariRestingBgs, playerModel: 98) ||
                !ReviewedPromptQuad(quad, PotPromptUid, MadainSariPotPrompt) ||
                player.level <= 6 || engine.GetIP(player.sid, 16, player.ebData) == engine.nil)
                return false;

            var pot = engine.GetObjUID(DiningPotUid) as Actor;
            return pot != null && pot.model == 235 && (pot.flags & EventEngine.flagShow) != 0 &&
                pot.isEnableRenderer && pot.frontCamera && pot.go != null && pot.go.activeInHierarchy &&
                ReviewedStockEntry(pot, DiningPotUid, MadainSariDiningPot);
        }
    }
}
