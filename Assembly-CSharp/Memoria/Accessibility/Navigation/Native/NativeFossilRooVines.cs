using System;
using System.Collections.Generic;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const string FossilRooVineRoom = "field:1420:FBG_N27_FSLR_MAP473_FR_DN3_0";
        private const string FossilRooVineMesh = "327bb75f8e332044b4bca17229d043172a1775fc47c7d65bfa6c7c86f71ad745";
        private const string FossilRooVineBackground = "f8d267e76cd697cb1d601d024e40bc9db5cc44576d003e73dfd3ebe2a80317cc";
        private const string FossilRooVineDirector = "2868143d14adfc9fdbb9bc73eb19a029222247a010487721be75df0bc996a25a";
        private const string FossilRooVinePlayer = "b768bec85c517e356631ef0d688081ed137b6b6a355006faa5e0bd27d91b0394";

        private static readonly ReviewedStoryPrompt[] FossilRooVinePrompts =
        {
            FossilRooVinePrompt(14,"a85431e9d2b93295aa34467111f99c12224ae3331314f4eeae3ad8732740746f",0,1,33),
            FossilRooVinePrompt(15,"a4c62e26cecfe49088c3565d316a8f1900748fe21e9c7136aa3206bc1de51022",30,31,32),
            FossilRooVinePrompt(16,"9738b310694234509cda43d4fe420c106c02d1553b6f11718e662f7b1129fe7f",5,15,16,67),
            FossilRooVinePrompt(17,"6ee6343b058f1ffe5b1e0bb9e52f73f63c65c8f2d805ad84aa47cddf6abd6da0",15,16,67)
        };

        private static ReviewedStoryPrompt FossilRooVinePrompt(int uid, string script, params int[] support)
        {
            return new ReviewedStoryPrompt
            {
                Map = FossilRooVineRoom, Uid = uid, FirstStory = 5900, LastStory = 5990,
                Script = script, PlayerUid = 22, PlayerModel = 98, PlayerScript = FossilRooVinePlayer,
                Mesh = FossilRooVineMesh, Background = FossilRooVineBackground, Support = support, WaitForTouch = true
            };
        }

        private static ReviewedStoryPrompt FindFossilRooVinePrompt(NavigationContext context, EventEngine engine,
            FieldMap field, Actor player, Quad quad)
        {
            if (context.LogicalMapKey != FossilRooVineRoom || context.StoryProgress < 5900 || context.StoryProgress >= 5990 ||
                quad.uid < 14 || quad.uid > 17 || !ReviewedStockEntry(engine.GetObjUID(0), 0, FossilRooVineDirector))
                return null;

            var prompt = FossilRooVinePrompts[quad.uid - 14];
            return ReviewedPromptQuad(quad, prompt.Uid, prompt.Script) &&
                ReviewedPromptScene(context, engine, field, player, prompt.PlayerUid, prompt.PlayerScript, prompt.Mesh, prompt.Background, prompt.PlayerModel)
                ? prompt : null;
        }

        private static FieldTargetObservation ReadFossilRooVine(NavigationContext context, EventEngine engine, FieldMap field,
            Actor player, Quad quad, ref FieldGeometrySnapshot geometry, ref bool geometryRead)
        {
            var prompt = FindFossilRooVinePrompt(context, engine, field, player, quad);
            if (prompt == null || !EventCollision.NavigationCanApproachTalkQuad(player, quad) && !IsQueuedStockQuadPush(engine, quad))
                return null;

            int ledge = FossilRooStory.VineApproachLedge(player.fieldMapActorController.activeTri);
            if (ledge == 0) return null;
            if (!geometryRead)
            {
                geometry = NativeFieldGeometry.Read(context);
                geometryRead = true;
            }
            if (geometry == null) return null;

            var surface = Surface(geometry, quad);
            var approaches = new List<NavigationPoint>();
            float margin = FieldAnalogMovement.ArrivalRadius(geometry.Radius, 1) + 0.5f;
            foreach (var point in surface.Approaches)
            {
                int triangle = geometry.At(point)?.Id ?? -1;
                if (FossilRooStory.VineApproachLedge(triangle) != ledge || Array.IndexOf(prompt.Support, triangle) < 0 ||
                    engine.NavigationTouchQuadAt(point.X, point.Z) != quad || engine.NavigationTalkQuadAt(point.X, point.Z) != quad ||
                    !FieldRegionApproaches.CanStopInside(surface.Region, point, margin) || !StorySurfacePresented(field, point))
                    continue;
                approaches.Add(point);
            }
            if (approaches.Count == 0) return null;

            approaches.Sort((a, b) => NavigationPoint.Distance(context.Position, a).CompareTo(NavigationPoint.Distance(context.Position, b)));
            return new FieldTargetObservation
            {
                Id = new TargetIdentity(TargetKind.FieldActor, context.LogicalMapKey, quad.uid),
                NativePresentationIdentity = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(quad),
                Position = approaches[0], Visible = true, HasInteraction = true, ShowsIcon = PresentedStoryPrompt(quad),
                LabelIdentity = ExitLabelSignature(quad), VisibleLabel = "Climbing vines", InteractionUid = quad.uid,
                InteractionRegion = surface.Region, ApproachCandidates = approaches.ToArray(), UseApprovedApproaches = true
            };
        }

        internal static int? ReadFossilRooClimbing(NavigationContext context, EventEngine engine, Actor player)
        {
            if (!context.CanInspect || context.GateReason != GateReason.NoControl || context.LogicalMapKey != FossilRooVineRoom ||
                context.StoryProgress < 5900 || context.StoryProgress >= 5990)
                return null;

            int? dismount = ReadFossilRooDismount(engine, player);
            if (!dismount.HasValue) return null;
            return EIcon.NavigationPresentedUid == player.uid && EIcon.NavigationScriptIconUid == player.uid &&
                EIcon.SFIconType == BubbleUI.IconType.Exclamation ? dismount.Value : 0;
        }

        // BubbleUI calls this as it presents the native Exclamation icon.
        internal static string FossilRooDismountPrompt(int shownUid)
        {
            if (shownUid != 22 || FF9StateSystem.Common.FF9.fldMapNo != 1420) return null;
            var globals = FF9StateSystem.EventState.gEventGlobal;
            if (globals == null || globals.Length < 2) return null;
            int progress = globals[0] | (globals[1] << 8);
            if (progress < 5900 || progress >= 5990) return null;

            var engine = NativeSceneReferences.Read<EventEngine>();
            int? dismount = ReadFossilRooDismount(engine, engine?.GetControlChar() as Actor);
            return dismount.HasValue && engine.fieldmap != null && CurrentBgiHash(engine.fieldmap) == FossilRooVineMesh
                ? FossilRooStory.DismountPrompt(dismount.Value) : null;
        }

        private static int? ReadFossilRooDismount(EventEngine engine, Actor player)
        {
            if (engine == null || engine.gMode != 1 || engine.GetUserControl() ||
                !ReviewedStockEntry(player, 22, FossilRooVinePlayer) ||
                !ReviewedStockEntry(engine.GetObjUID(0), 0, FossilRooVineDirector) || player.ip < 877 || player.ip >= 15854)
                return null;
            var map = engine.GetMapVar();
            return map != null && map.Length > 66 && map[66] <= 5 ? (int?)map[66] : null;
        }
    }
}
