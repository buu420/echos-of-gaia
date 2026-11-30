using System;
using System.Linq;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const string SariDiningPath = "field:1602:FBG_N34_MDSR_MAP572_MS_EKH_0";
        private const string SariEidolonWall = "field:1603:FBG_N34_MDSR_MAP573_MS_PMR_0";
        private const string SariDiningDoor = "9bc49bb2e295fe40be630abcb2c5d832d70cab2a7ae0a7b8b45876eadce2a203";
        private const string SariWallDoor = "9ba1eba0c53ca1a67dc0aa1a2728632921af35a3d2c631c0f5bc2a1b2c86e116";
        private const string SariWallDirector = "4183f689d9e1ebd0047662ded6f70390b2cf3b55f4a36f5da484dbf0e25cc93f";
        private const string SariWallMesh = "6ed5ae85e0bee0c38c65c5abf79d400e9a330e601a433e60f7e0e5fffc2a71f6";
        private const string SariWallMoogle = "c0f840eaa2995cf7cc875f0d917775e8685f430577a59bdb539ef65e09abf69c";
        private const string SariWallClosed = "The walkway to the Eidolon Wall is closed";

        private static bool HasMadainSariDoorStory(NavigationContext context, EventEngine engine, Quad quad)
        {
            // This doorway's current Push callback can begin a conversation before the later room transition.
            return context.LogicalMapKey == SariDiningPath && context.CanControl &&
                (context.StoryProgress < 6620 || context.StoryProgress == 6625) &&
                ReviewedStockEntry(quad, 7, SariDiningDoor) &&
                NativeStoryTargets.HasCurrentStep(context, engine, 7, SariDiningDoor, StoryStepKind.RegionWalk, quad.uid);
        }

        internal static bool ReviewMadainSariStory(NavigationContext context, CatalogResult catalog)
        {
            if (context == null || !context.CanControl || !context.Foreground) return false;
            if (context.LogicalMapKey == SariDiningPath && (context.StoryProgress < 6620 || context.StoryProgress == 6625))
            {
                int milestone = context.StoryProgress < 6620 ? 6620 : 6630;
                var door = catalog.Targets.FirstOrDefault(target => target.PhysicalIdentity.Kind == TargetKind.FieldActor &&
                    target.PhysicalIdentity.NativeId == 7 && target.StoryStepMilestone == milestone &&
                    target.IsInteractive && target.ApproachCandidates?.Length > 0);
                if (door == null) return false;
                catalog.Targets.Add(StoryTargetCatalog.Wrap(context, milestone, door, "Approach the dining-room doorway"));
                return true;
            }

            return ReviewMadainSariRescue(context, catalog);
        }

        private static bool ReviewMadainSariRescue(NavigationContext context, CatalogResult catalog)
        {
            if (context.LogicalMapKey != SariEidolonWall || context.StoryProgress != 6810) return false;
            var engine = NativeSceneReferences.Read<EventEngine>();
            if (engine == null || engine.gMode != 1 || !engine.GetUserControl() ||
                !(engine.GetControlChar() is Actor player) || player.uid != context.PlayerIdentity || player.model != 98 ||
                player.fieldMapActorController?.fieldMap == null || CurrentBgiHash(player.fieldMapActorController.fieldMap) != SariWallMesh ||
                !ReviewedStockEntry(engine.GetObjUID(0), 0, SariWallDirector) ||
                !(engine.GetObjUID(128) is Actor moogle) || moogle.uid != 128 || moogle.sid != 7 || moogle.model != 220 ||
                moogle.state != EventEngine.stateRunning || moogle.isAdditionCommand || moogle.ebData == null ||
                !ReferenceEquals(moogle.ebData, moogle.currentByte) || Fingerprint(moogle.ebData) != SariWallMoogle)
                return false;

            var map = engine.GetMapVar();
            var moogleState = ScriptSnapshot.InstanceBytes(moogle.buffer, moogle.vofs);
            if (map == null || map.Length <= 33 || map[33] != 0 || moogleState.Length == 0 || moogleState[0] != 3)
                return false;

            const string instruction = "Approach the moogle by the Eidolon Wall";
            var target = catalog.Targets.FirstOrDefault(candidate => candidate.PhysicalIdentity.Kind == TargetKind.FieldActor &&
                candidate.PhysicalIdentity.NativeId == moogle.uid &&
                (candidate.Evidence == VisibilityEvidence.RenderedActor || candidate.Evidence == VisibilityEvidence.NativeInteractionIcon));
            var point = target == null ? null : MadainSariRescueApproach(context, engine, player, moogle, target.Position);
            if (point.HasValue)
            {
                // The native Push starts the choice on contact. The following dialogue retains its normal controls.
                var step = StoryTargetCatalog.Wrap(context, 6820, target, instruction);
                step.ApproachCandidates = new[] { point.Value };
                step.UseApprovedApproaches = true;
                step.UseViewingPoint = false;
                step.IsInteractive = false;
                catalog.Targets.Add(step);
            }
            else
                catalog.Targets.Add(StoryTargetCatalog.Information(context, 6820, instruction,
                    "Follow the walkway to the gate. The rescue choice opens when you approach the moogle."));
            return true;
        }

        private static NavigationPoint? MadainSariRescueApproach(NavigationContext context, EventEngine engine, Actor player,
            Actor moogle, NavigationPoint position)
        {
            if (moogle.level <= 1 || !EventCollision.NavigationCanPushNpc(moogle) ||
                engine.GetIP(moogle.sid, EventEngine.tagPush, moogle.ebData) == engine.nil ||
                Math.Abs(position.X - 1137) > 2 || Math.Abs(position.Z + 2497) > 2)
                return null;
            var geometry = ReadGeometryForStory(context);
            var point = new NavigationPoint(1200, 9.5f, -2720);
            var support = geometry?.At(point);
            if (support == null || support.Id != 81 || geometry.Radius != 80) return null;
            point = new NavigationPoint(point.X, support.Height(point), point.Z);
            if (!geometry.IsSegmentClear(point, point) || Math.Abs(point.Y - position.Y) >= 400) return null;

            // Mode 2 uses the actor body radii, the moogle's current speed and the native contact allowance.
            float bodies = 4 * (player.collRad + moogle.collRad);
            float margin = FieldAnalogMovement.ArrivalRadius(geometry.Radius, 1) + 0.5f;
            float distance = FieldGeometrySnapshot.Horizontal(point, position);
            return distance > bodies + margin && distance + margin < bodies + moogle.speed + 60 ? point : (NavigationPoint?)null;
        }

        internal static void ReviewMadainSariExitLabels(NavigationContext context, CatalogResult catalog)
        {
            if (context == null || !context.CanControl || context.LogicalMapKey != SariEidolonWall ||
                context.StoryProgress >= 6625 && context.StoryProgress != 6810)
                return;
            var exit = catalog.Targets.FirstOrDefault(target => target.PhysicalIdentity.Kind == TargetKind.FieldExit &&
                target.PhysicalIdentity.NativeId == 10 && target.ApproachCandidates?.Length == 0);
            if (exit == null) return;

            var engine = NativeSceneReferences.Read<EventEngine>();
            var field = (engine?.GetControlChar() as Actor)?.fieldMapActorController?.fieldMap;
            if (field == null || CurrentBgiHash(field) != SariWallMesh ||
                !ReviewedStockEntry(engine.GetObjUID(0), 0, SariWallDirector) ||
                !ReviewedStockEntry(engine.GetObjUID(10), 10, SariWallDoor))
                return;

            var geometry = ReadGeometryForStory(context);
            if (geometry == null || !geometry.Triangles.Any(triangle => triangle.Floor == 3) ||
                geometry.Triangles.Any(triangle => triangle.Floor == 3 && geometry.Permitted(triangle)))
                return;
            exit.Label = "Passage to the Eidolon Wall, closed";
            exit.Availability = SariWallClosed;
        }

        internal static bool IsMadainSariClosedExit(NavigationTarget target)
        {
            return target != null && target.PhysicalIdentity.Kind == TargetKind.FieldExit && target.PhysicalIdentity.MapKey == SariEidolonWall &&
                target.PhysicalIdentity.NativeId == 10 && target.Availability == SariWallClosed;
        }
    }
}
