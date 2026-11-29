using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private static MountainPathStatues.Statue FindMountainPathStatue(NavigationContext context, Quad quad)
        {
            int field = FF9StateSystem.Common.FF9.fldMapNo;
            if (context == null || quad == null || field < 1550 || field > 1557)
                return null;
            var statue = MountainPathStatues.Find(context.LogicalMapKey, quad.uid, quad.sid);
            return statue?.Field == field ? statue : null;
        }

        private static bool MountainStatueAvailable(MountainPathStatues.Statue statue, NavigationContext context,
            EventEngine engine, FieldMap field, Actor player, Quad quad, out BubbleUI.IconType icon)
        {
            icon = BubbleUI.IconType.Question;
            if (statue == null || !ReviewedPromptQuad(quad, statue.Region, statue.RegionScript) ||
                !ReviewedPromptScene(context, engine, field, player, statue.Player, statue.PlayerScript,
                    statue.Walkmesh, statue.Background, playerModel: 98) || player.level <= 2 ||
                engine.GetIP(player.sid, statue.CallbackTag, player.ebData) == engine.nil)
                return false;

            var state = new ScriptSnapshot(FF9StateSystem.EventState.gEventGlobal, null, null);
            if (!statue.Offered(state)) return false;
            if (statue.Exclamation(state)) icon = BubbleUI.IconType.Exclamation;
            return true;
        }

        internal static FieldTargetObservation ReadMountainPathStatue(NavigationContext context, EventEngine engine,
            FieldMap field, Actor player, Quad quad, ref FieldGeometrySnapshot geometry, ref bool geometryRead)
        {
            var statue = FindMountainPathStatue(context, quad);
            if (!MountainStatueAvailable(statue, context, engine, field, player, quad, out var icon) ||
                !EventCollision.NavigationCanApproachTalkQuad(player, quad) && !IsQueuedStockQuadPush(engine, quad))
                return null;

            if (!geometryRead)
            {
                geometry = NativeFieldGeometry.Read(context);
                geometryRead = true;
            }
            if (geometry == null) return null;
            var mesh = geometry;
            var surface = Surface(mesh, quad);
            float margin = FieldAnalogMovement.ArrivalRadius(mesh.Radius, 1) + 0.5f;
            var points = FieldStoryRegionApproaches.Read(true, true, surface.Approaches,
                point => engine.NavigationTouchQuadAt(point.X, point.Z) == quad &&
                    engine.NavigationTalkQuadAt(point.X, point.Z) == quad,
                point => statue.AllowsApproach(point, mesh.At(point)?.Id ?? -1) &&
                    FieldRegionApproaches.CanStopInside(surface.Region, point, margin) && StorySurfacePresented(field, point),
                surface.Region[0]);
            if (points.Length == 0) return null;

            return new FieldTargetObservation
            {
                Id = new TargetIdentity(TargetKind.FieldActor, context.LogicalMapKey, quad.uid),
                NativePresentationIdentity = RuntimeHelpers.GetHashCode(quad),
                LabelIdentity = statue.RegionScript, VisibleLabel = statue.Label,
                Visible = true, HasInteraction = true,
                ShowsIcon = PresentedStoryPrompt(quad, icon) && OnScreen(field, Vector(context.Position)),
                Position = points[0], InteractionUid = quad.uid, InteractionRegion = surface.Region,
                ApproachCandidates = points, UseApprovedApproaches = true
            };
        }

        internal static InteractionReadiness ReadMountainPathStatueReadiness(NavigationContext context,
            EventEngine engine, Actor player, Quad quad)
        {
            var statue = FindMountainPathStatue(context, quad);
            if (statue == null) return null;
            var controller = player?.fieldMapActorController;
            if (!MountainStatueAvailable(statue, context, engine, controller?.fieldMap, player, quad, out var icon) ||
                !statue.AllowsApproach(context.Position, controller.activeTri))
                return new InteractionReadiness();
            return ReadPresentedStoryPrompt(engine, player, quad, statue.Support, icon: icon, waitForTouch: true);
        }

        internal static void ReviewMountainPathStatues(NavigationContext context, CatalogResult catalog)
        {
            if (context == null || !context.CanControl || catalog == null) return;
            int field = FF9StateSystem.Common.FF9.fldMapNo;
            if (field != 1550 && field != 1551 && field != 1554 && field != 1557) return;

            foreach (var target in catalog.Targets)
            {
                var identity = target.PhysicalIdentity;
                if (identity.Kind != TargetKind.FieldActor || identity.MapKey != context.LogicalMapKey ||
                    target.Generation != context.Generation || !target.IsInteractive ||
                    !target.UseApprovedApproaches || target.ApproachCandidates == null || target.ApproachCandidates.Length == 0)
                    continue;

                var statue = MountainPathStatues.Find(context.LogicalMapKey, identity.NativeId, target.InteractionUid);
                if (statue?.Field != field || target.Label != statue.Label) continue;

                var geometry = ReadGeometryForStory(context);
                var connected = MountainPathConnected(geometry, context.Position);
                if (connected == null || target.ApproachCandidates.Any(p => connected.Contains(geometry.At(p)?.Id ?? -1)))
                    return;

                var engine = NativeSceneReferences.Read<EventEngine>();
                var quad = engine?.GetObjUID(statue.Region) as Quad;
                var player = engine?.GetControlChar() as Actor;
                if (!MountainStatueAvailable(statue, context, engine, player?.fieldMapActorController?.fieldMap,
                        player, quad, out _))
                    return;

                RouteMountainPathStatue(engine, catalog, geometry, connected, target, field);
                return;
            }
        }

        private static void RouteMountainPathStatue(EventEngine engine, CatalogResult catalog,
            FieldGeometrySnapshot geometry, HashSet<int> connected, NavigationTarget target, int field)
        {
            // Area 1's vines connect the lower and upper trails. Its isolated
            // middle trail is reached by climbing in Area 2 and coming back.
            if (field == 1550 && connected.Contains(0))
                RouteToMountainPathPrerequisite(engine, catalog, geometry, connected, target, TargetKind.FieldExit, 8,
                    "a8e206f43bc87936822f3c63720fad6812a738577f6ca6bb1534af01fba15684",
                    "Take the lower trail to Area 2. Confirm at its vines and hold Up, then return on the middle trail.");
            else if (field == 1550 && connected.Contains(105))
                RouteToMountainPathPrerequisite(engine, catalog, geometry, connected, target, TargetKind.FieldActor, 9,
                    "5110b471ead1956d96e31c8559b3fa2ac63e162ea407d9aa9c4076d7f926cdf1",
                    "Confirm at the vines and hold Down. Take the lower trail to Area 2, climb its vines, and return on the middle trail.");
            else if (field == 1551 && connected.Contains(0))
                RouteToMountainPathPrerequisite(engine, catalog, geometry, connected, target, TargetKind.FieldExit, 3,
                    "c8255d20e94adbd549866b775e2c6eea40e984a853c383be9df7d531ad38adca",
                    "Take the lower trail back to Area 1. Confirm at its vines and hold Up, then return on the upper trail.");
            else if (field == 1551 && connected.Contains(2))
                RouteToMountainPathPrerequisite(engine, catalog, geometry, connected, target, TargetKind.FieldActor, 8,
                    "7d01fd94cf59abf0af52fecc823db87dc167882a63a250d205878c58b1b2fb18",
                    "Confirm at the vines and hold Down. Take the lower trail back to Area 1, climb its vines, and return on the upper trail.");
            else if (field == 1554 && connected.Contains(46))
                RouteToMountainPathPrerequisite(engine, catalog, geometry, connected, target, TargetKind.FieldExit, 2,
                    "2effb9ca0c82aaf68ad2d80a144c110885e71bf155e73e327c96b5027cfc243d",
                    "Take the upper trail back to the moogle clearing. Confirm at the roots and hold Down, then take the lower trail to the statue.");
            else if (field == 1557 && connected.Contains(0))
                RouteToMountainPathPrerequisite(engine, catalog, geometry, connected, target, TargetKind.FieldExit, 3,
                    MountainForkLowerReturn, MountainForkUpperDetour);
        }
    }
}
