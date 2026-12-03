using System;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const string SouthGateLadderMap = "field:801:FBG_N16_STGT_MAP331_SG_RND_1";
        private const int SouthGateChestUid = 19;
        private const int SouthGateChestCollected = 7431;
        private const int SouthGateLadderFoot = 157;
        private const int SouthGateTopRungHeight = 2657;
        private const string SouthGateChestScript = "7ae5c6b77904401176bf0532d37c364df092ad1ea23af825ecfac402afc6d592";

        // The early Steiner scene uses this same quad but its tag 33 speaks and
        // returns. Zidane's original tag 33 takes the ladder and reads Up.
        private static readonly ReviewedStoryPrompt SouthGateLadder = new ReviewedStoryPrompt
        {
            Map = SouthGateLadderMap, Uid = 16, PlayerUid = 21, PlayerModel = 98,
            FirstStory = 6790, LastStory = Int32.MaxValue,
            Mesh = "4b0e258dd1578ffac0d446f8b09756f7272d421bd16ca409ef9ad760a7d36bda",
            Background = "3a8649091d3bb2c25cf6b01f3e0cac77d5b68d74fe9a5cdd76de6f28fe4b47e3",
            Script = "6bc2eca44b20b6359a382e3bc36ab59c84265ce5fe1e4ff92627c89f3996ace8",
            PlayerScript = "1ce512cf42ad958e98b9a7e8776c8aea1c404122682098857c9a9e516f6a3d9c",
            Support = new[] { SouthGateLadderFoot }, WaitForTouch = true
        };

        internal static void ReviewSouthGateChest(NavigationContext context, CatalogResult catalog)
        {
            if (context?.LogicalMapKey != SouthGateLadderMap || context.StoryProgress < SouthGateLadder.FirstStory ||
                !context.CanControl || catalog == null) return;
            var target = catalog.Find(new TargetIdentity(TargetKind.FieldActor, SouthGateLadderMap, SouthGateChestUid));
            if (target == null || target.Evidence != VisibilityEvidence.RenderedActor) return;

            var engine = NativeSceneReferences.Read<EventEngine>();
            var player = engine?.GetControlChar() as Actor;
            var field = player?.fieldMapActorController?.fieldMap;
            var quad = engine?.GetObjUID(SouthGateLadder.Uid) as Quad;
            if (FindSouthGateLadderPrompt(context, engine, field, player, quad) == null ||
                !EventCollision.NavigationCanApproachTalkQuad(player, quad) && !IsQueuedStockQuadPush(engine, quad)) return;

            var geometry = ReadGeometryForStory(context);
            var start = geometry?.Find(player.fieldMapActorController.activeTri);
            if (start == null || geometry.Radius != 80 || geometry.AttributeMask != 255 ||
                geometry.ActiveTriangle != start.Id || !geometry.Permitted(start) || !start.Contains(context.Position) ||
                Math.Abs(start.Height(context.Position) - context.Position.Y) > 1 ||
                FieldActorApproaches.Connected(geometry)?.Contains(SouthGateLadderFoot) != true) return;

            var surface = Surface(geometry, quad);
            float margin = FieldAnalogMovement.ArrivalRadius(geometry.Radius, 1) + 0.5f;
            var approaches = FieldStoryRegionApproaches.Read(true, true, surface.Approaches,
                point => engine.NavigationTouchQuadAt(point.X, point.Z) == quad && engine.NavigationTalkQuadAt(point.X, point.Z) == quad,
                point => geometry.At(point)?.Id == SouthGateLadderFoot &&
                    FieldRegionApproaches.CanStopInside(surface.Region, point, margin) && StorySurfacePresented(field, point),
                context.Position);
            if (approaches.Length == 0) return;

            target.PhysicalId = new TargetIdentity(TargetKind.FieldActor, SouthGateLadderMap, quad.uid);
            target.Label = "Chest above the ladder. Press Confirm at the ladder, hold Up to climb, then Confirm at the chest prompt";
            target.Position = approaches[0];
            target.ApproachCandidates = approaches;
            target.InteractionUid = quad.uid;
            target.InteractionRegion = surface.Region;
            target.UseApprovedApproaches = true;
            target.UseViewingPoint = false;
            target.IsInteractive = true;
            target.Availability = null;
        }

        private static ReviewedStoryPrompt FindSouthGateLadderPrompt(NavigationContext context, EventEngine engine,
            FieldMap field, Actor player, Quad quad)
        {
            if (context?.LogicalMapKey != SouthGateLadderMap || context.StoryProgress < SouthGateLadder.FirstStory ||
                context.Position.Y >= SouthGateTopRungHeight || FF9StateSystem.Common.FF9.fldMapNo != 801 ||
                player == null || player.level <= 4 || !ReviewedPromptQuad(quad, SouthGateLadder.Uid, SouthGateLadder.Script) ||
                !ReviewedPromptScene(context, engine, field, player, SouthGateLadder.PlayerUid, SouthGateLadder.PlayerScript,
                    SouthGateLadder.Mesh, SouthGateLadder.Background, SouthGateLadder.PlayerModel)) return null;

            // The top-rung action belongs to thread 13. Its ordinary native
            // prompt owns Confirm while the player walks on no BGI support.
            var chest = engine.GetObjUID(SouthGateChestUid) as Actor;
            if (chest?.model != 75 || !ReviewedStockEntry(chest, SouthGateChestUid, SouthGateChestScript)) return null;
            var globals = FF9StateSystem.EventState.gEventGlobal;
            int bitByte = SouthGateChestCollected >> 3;
            if (globals == null || bitByte >= globals.Length || (globals[bitByte] & (1 << (SouthGateChestCollected & 7))) != 0)
                return null;
            int local = 4 * chest.vofs;
            return chest.buffer != null && local >= 0 && local < chest.buffer.Length && chest.buffer[local] == 1 ? SouthGateLadder : null;
        }
    }
}
