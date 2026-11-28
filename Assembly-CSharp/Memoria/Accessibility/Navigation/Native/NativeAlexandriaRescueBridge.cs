namespace Memoria.Accessibility.Navigation
{
    internal static class NativeAlexandriaRescueBridge
    {
        private const int Field = 1202;
        private const string Scene = "field:1202:FBG_N02_ALXC_MAP869_AC_STB_0";
        private const string DirectorHash = "fc461b5cda54b04fb5d93c00b0a9ce75b49eb3e9eef0a29d830406a2ebba6593";
        private const string PlatformHash = "16480ac315a8577b6ecad20d94a60b83905cd106287e8a106d0141dedfede4ae";
        private const string CarryingPlayerHash = "bf8357dad7e08edf96b01a6c3edd9418d7e2a5803b64fd1480e70eb0052b66f9";
        private const string ZidaneHash = "d67435646a8c040cbd1d64229f5b3c0b6bbd8551467963d3c0595438f8e6e960";
        private const string EntranceHash = "f6f332d08c5c4ea5a12684be73b7fab8224088f293e4ce972b89c658e11a43e3";
        private const string StairsHash = "89d1f4560f0e20a1d888b2cd2185d568fdc29e59f25930ce2cb841237663794d";
        private const string MiddleHash = "59a4409ee1f3de0adf8a2705656e12b1b7013f12a85cac42ef0f9c315395b6ec";
        private const string LowerExitHash = "dbfeb4938c574e091804a67e9556c7aae17490890029b4d638f85df5b88c4562";
        private const string WalkmeshHash = "25d23be99e7605e4279d7c380dffc6abf96e15f1246ca2cfd566ec96aae6b1a9";
        private const int Angle = 34, Motion = 38, DockingPhase = 39, Ride = 40, BoardAngle = 41, BoardSide = 42;
        private const string BoardingAdvice = "Press Confirm when you hear Board.";

        private static bool Matches(Obj obj, int uid, string hash)
        {
            return obj != null && obj.uid == uid && obj.sid == uid && obj.ebData != null &&
                NativeFieldTargets.Fingerprint(obj.ebData) == hash;
        }

        private static byte[] Read(EventEngine engine, out Actor player)
        {
            player = null;
            var globals = FF9StateSystem.EventState.gEventGlobal;
            if (globals == null || globals.Length < 2 || engine == null || engine.gMode != 1 ||
                !Matches(engine.GetObjUID(0), 0, DirectorHash) || !Matches(engine.GetObjUID(13), 13, PlatformHash))
                return null;
            int progress = globals[0] | (globals[1] << 8);
            int uid = AlexandriaRescueBridge.PlayerUid(progress);
            player = engine.GetControlChar() as Actor;
            if (uid < 0 || engine.GetControlUID() != uid || !Matches(player, uid, uid == 4 ? CarryingPlayerHash : ZidaneHash)) return null;
            var map = engine.GetMapVar();
            return map != null && map.Length > BoardSide ? map : null;
        }

        private static Quad Dock(EventEngine engine, int uid)
        {
            var quad = engine.GetObjUID(uid) as Quad;
            switch (uid)
            {
                case AlexandriaRescueBridge.Entrance: return Matches(quad, uid, EntranceHash) ? quad : null;
                case AlexandriaRescueBridge.Stairs: return Matches(quad, uid, StairsHash) ? quad : null;
                case AlexandriaRescueBridge.Middle: return Matches(quad, uid, MiddleHash) ? quad : null;
                default: return null;
            }
        }

        // The lower exit's quad also covers an upper turn. Its queued Push
        // returns without a jump there. Keep the proven lower destination while it runs.
        internal static bool HasQueuedUpperStairTouch(NavigationContext context, EventEngine engine, Actor player, Quad quad)
        {
            return context.CanControl && context.LogicalMapKey == Scene &&
                AlexandriaRescueBridge.StoryLanding(context.StoryProgress) == AlexandriaRescueBridge.Stairs &&
                player?.uid == AlexandriaRescueBridge.PlayerUid(context.StoryProgress) &&
                Matches(quad, 20, LowerExitHash) && -EventEngineUtils.CastFloatToIntWithChecking(player.pos[1]) <= 2500 &&
                NativeFieldTargets.CurrentBgiHash(player.fieldMapActorController?.fieldMap) == WalkmeshHash &&
                EventCollision.NavigationHasTouchFacing(player, quad) && NativeFieldTargets.IsQueuedStockQuadPush(engine, quad);
        }

        // The caller is presenting an ordinary exclamation bubble. The moving
        // platform accepts native Confirm even while walking is disabled.
        internal static string Prompt(int shownUid)
        {
            if (FF9StateSystem.Common.FF9.fldMapNo != Field || (shownUid != 4 && shownUid != 21 &&
                (shownUid < AlexandriaRescueBridge.Entrance || shownUid > AlexandriaRescueBridge.Middle)))
                return null;
            var engine = NativeSceneReferences.Read<EventEngine>();
            var map = Read(engine, out var player);
            if (map == null) return null;
            if (map[Ride] == 2 && map[Motion] == 0 && shownUid == player.uid)
                return AlexandriaRescueBridge.DismountCue(shownUid, map[BoardSide], map[BoardAngle], map[Angle]);
            if (map[Ride] == 0 && AlexandriaRescueBridge.CanBoard(shownUid, map[Motion], map[DockingPhase], map[Angle]) &&
                Dock(engine, shownUid) != null)
                return "Board. Confirm.";
            return null;
        }

        internal static bool TryAppend(NavigationContext context, CatalogResult catalog)
        {
            if (context == null || catalog == null || !context.Foreground || context.LogicalMapKey != Scene ||
                (!context.CanInspect && !context.CanControl))
                return false;
            int goal = AlexandriaRescueBridge.StoryLanding(context.StoryProgress);
            if (goal == 0) return false;
            var engine = NativeSceneReferences.Read<EventEngine>();
            var map = Read(engine, out var player);
            if (map == null || player.uid != context.PlayerIdentity) return false;
            if (map[Ride] == 2)
            {
                string landing = goal == AlexandriaRescueBridge.Entrance ? "Entrance" : "Stairs";
                AppendStory(catalog, context, player.uid, context.Position, "Ride the rotating bridge",
                    "Press Confirm when you hear " + landing + ".", null);
                return true;
            }
            if (!context.CanControl || map[Ride] != 0) return false;
            var controller = player.fieldMapActorController;
            var field = controller?.fieldMap;
            if (field == null || NativeFieldTargets.CurrentBgiHash(field) != WalkmeshHash) return false;
            int uid = AlexandriaRescueBridge.BoardingRegion(controller.activeTri);
            if (uid == 0) return false;

            var quad = Dock(engine, uid);
            // The push handler may already be queued when the player reaches the dock.
            if (quad == null || !NativeFieldTalkability.IsTalkable(quad) || !EventCollision.NavigationHasTouchFacing(player, quad)) return false;
            var geometry = NativeFieldTargets.ReadGeometryForStory(context);
            var anchor = Anchor(uid);
            var support = geometry?.At(anchor);
            if (support == null || AlexandriaRescueBridge.BoardingRegion(support.Id) != uid ||
                !geometry.Permitted(geometry.Find(controller.activeTri)) ||
                engine.NavigationTalkQuadAt(anchor.X, anchor.Z) != quad || engine.NavigationTouchQuadAt(anchor.X, anchor.Z) != quad)
                return false;
            var approach = new NavigationPoint(anchor.X, support.Height(anchor), anchor.Z);
            if (!geometry.IsSegmentClear(approach, approach) || !NativeFieldTargets.StorySurfacePresented(field, approach)) return false;

            var dock = new NavigationTarget {
                Id = new TargetIdentity(TargetKind.RegionPoint, context.LogicalMapKey, uid),
                Category = NavigationCategory.Objects, Generation = context.Generation, Position = approach,
                Label = "Rotating bridge boarding point", Availability = BoardingAdvice, ApproachCandidates = new[] { approach },
                UseApprovedApproaches = true, Evidence = VisibilityEvidence.ReviewedBackground
            };
            catalog.Targets.Add(dock);
            // On the destination landing, normal Story guidance can select its walk-out.
            if (uid == goal) return false;

            var position = context.Position;
            if (engine.NavigationTalkQuadAt(position.X, position.Z) == quad && engine.NavigationTouchQuadAt(position.X, position.Z) == quad)
                AppendStory(catalog, context, uid, position, "Wait for the rotating bridge", BoardingAdvice, null);
            else
                AppendStory(catalog, context, uid, approach, dock.Label, BoardingAdvice, dock);
            return true;
        }

        private static NavigationPoint Anchor(int uid)
        {
            switch (uid)
            {
                case AlexandriaRescueBridge.Entrance: return new NavigationPoint(-1460, -877, 30);
                case AlexandriaRescueBridge.Stairs: return new NavigationPoint(1567, -891, -15);
                default: return new NavigationPoint(0, -873, 1570);
            }
        }

        private static void AppendStory(CatalogResult catalog, NavigationContext context, int uid, NavigationPoint position,
            string label, string advice, NavigationTarget dock)
        {
            catalog.Targets.Add(new NavigationTarget {
                Id = new TargetIdentity(TargetKind.Story, context.LogicalMapKey, uid, 1),
                PhysicalId = dock?.Id,
                Category = NavigationCategory.Story, Generation = context.Generation,
                Position = position, Label = label, Availability = advice, ApproachCandidates = dock?.ApproachCandidates ?? new NavigationPoint[0],
                UseApprovedApproaches = true, Evidence = VisibilityEvidence.ReviewedBackground
            });
        }
    }
}
