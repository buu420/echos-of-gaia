using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class NativeWorldAirship
    {
        private const int Daguerreo = (int)WorldPlace.Daguerreo - 1;
        private const int Ipsen = (int)WorldPlace.IpsenCastle - 1;
        // The map pin sits on the cliff at the entrance. The adjoining grass
        // on the upper plateau has room for the native disembark sweep.
        private static readonly NavigationPoint DaguerreoPlateau = new NavigationPoint(395, 16.580f, -1032);
        // The native landing check rejects the area centered on Ipsen's map
        // pin. This grass is beside the approach used in the tester log.
        private static readonly NavigationPoint IpsenGrass = new NavigationPoint(212.775f, -3.966f, -461.3333f);
        internal const string LandingNotice = "Ready to land. Press Cancel to get off the airship.";

        internal static WorldTargetObservation LandingApproach(int location, bool marked, NavigationContext context,
            EventEngine engine, WorldGeometrySnapshot geometry, string name)
        {
            if (location != Daguerreo && (location != Ipsen || !marked))
                return null;
            if (!context.Transport.IsAirship || context.StoryProgress < 10400 || context.LogicalMapKey != "world:1" ||
                geometry?.Complete != true || geometry.Rules?.Flying != true || !HasOriginalWorldDirector(engine))
                return null;
            bool daguerreo = location == Daguerreo;
            var point = daguerreo ? DaguerreoPlateau : IpsenGrass;
            int expectedTerrain = daguerreo ? 0x3034 : 0x2c14;
            var surface = geometry.ProbeFromSky(point, 0, null);
            if (surface == null || surface.TerrainId != expectedTerrain || !surface.TryHeight(point, out var height) ||
                Math.Abs(height - point.Y) > 0.1f || String.IsNullOrEmpty(name))
                return null;
            return new WorldTargetObservation
            {
                Id = new TargetIdentity(TargetKind.WorldLocation, context.LogicalMapKey, location),
                Label = name + (daguerreo ? " landing, Sacrobless Island" : " landing"),
                Position = point,
                Available = true,
                Observed = true,
                Availability = (daguerreo ? "Land on the upper plateau" : "Land on the grass near the castle") +
                    ", then select " + name + " again on foot."
            };
        }

        private static bool IsLandingApproach(NavigationTarget target) =>
            target != null && target.NativeLocationId < 0 && target.PhysicalIdentity.Kind == TargetKind.WorldLocation &&
            (target.PhysicalIdentity.NativeId == Daguerreo || target.PhysicalIdentity.NativeId == Ipsen);

        internal static bool IsLandingDestination(NavigationTarget target) =>
            IsLandingApproach(target) || target != null && target.NativeLocationId >= 0 &&
            target.PhysicalIdentity.Kind == TargetKind.WorldLocation;

        internal static float ArrivalRadius(NavigationTarget target) =>
            IsLandingApproach(target) ? 2f : ff9.S(50) * 32;

        internal static void ReadParkedHull(NavigationContext context, NavigationTarget target, TransportRules rules)
        {
            if (context.Transport.Kind != TransportKind.Foot || target?.PhysicalIdentity.Kind != TargetKind.WorldLocation)
                return;
            var player = ff9.w_moveActorPtr?.originalActor;
            var engine = NativeSceneReferences.Read<EventEngine>();
            if (player == null || engine == null)
                return;
            float nearest = float.PositiveInfinity;
            for (var entry = engine.GetActiveObjList(); entry != null; entry = entry.next)
            {
                var actor = entry.obj as Actor;
                if (actor?.wmActor == null || (actor.index != 9 && actor.index != 10) ||
                    (player.flags & 4) != 0 && (actor.flags & 2) != 0 || !engine.objIsVisible(actor))
                    continue;
                // Mode-zero EventCollision uses the body radii and the
                // airship's oval ratio. Leave its widest part clear.
                float radius = (float)(actor.collRad * Math.Sqrt(1 + actor.ovalRatio / 16.0));
                float clearance = (player.collRad + radius) / 64 + OwnedWorldTravel.GroundArrivalRadius;
                var position = actor.wmActor.RealPosition;
                var point = new NavigationPoint(position.x, position.y, position.z);
                float distance = WorldCoordinates.Distance(context.Position, point);
                if (Math.Abs(position.y - context.Position.Y) > clearance || distance >= nearest)
                    continue;
                rules.ParkedAirship = point;
                rules.AirshipClearance = clearance;
                nearest = distance;
            }
        }

        internal static bool CanLand(NavigationContext context)
        {
            if (!context.CanControl || !context.Transport.IsAirship || !ff9.w_blockReady || !ff9.w_frameEventEnable ||
                ff9.w_naviMode == 2 || ff9.w_framePhase != 2)
                return false;
            var engine = NativeSceneReferences.Read<EventEngine>();
            if (engine == null || engine.gMode != 3 || !HasOriginalLandingInput(engine))
                return false;
            var global = FF9StateSystem.EventState.gEventGlobal;
            var map = engine.GetMapVar();
            return global != null && global.Length > 190 && global[190] == ff9.w_moveCHRControl_No &&
                map != null && map.Length > 37 && map[35] == 0 && map[37] == 0 &&
                ff9.w_movementCanLandAirship();
        }

        private static bool HasOriginalWorldDirector(EventEngine engine)
        {
            if (engine == null || engine.gMode != 3)
                return false;
            // Tag 0xa02d offers the waterfall entrance when a foot actor
            // reaches it. The chart's discovery flag is set separately.
            var director = engine.FindObjByUID(0);
            if (director?.ebData == null || director.sid != 0)
                return false;
            string hash = NativeFieldTargets.Fingerprint(director.ebData);
            switch (FF9StateSystem.Common.FF9.wldMapNo)
            {
                case 9007: return hash == "a7d53a94f33464e52ce694eb81ee761d841d35cd9445625ecd8c2002acc99756";
                case 9008: return hash == "e4070871731525c50bad4c47bfa383538e5cf96a2260e9fa1f3bf25b13323425";
                case 9009: return hash == "a98a4cfab5d909a9a048809d2d2a21de1d86de1eae6d36acbd4dfae946fcd747";
                default: return false;
            }
        }

        private static bool HasOriginalLandingInput(EventEngine engine)
        {
            var input = engine.FindObjByUID(3);
            if (input?.ebData == null || input.sid != 3)
                return false;
            string hash = NativeFieldTargets.Fingerprint(input.ebData);
            switch (FF9StateSystem.Common.FF9.wldMapNo)
            {
                case 9007:
                    return hash == "c6457735eb81eb87c5cc866f9d8b1f35561fcf8dee45f4f7d8fefda0b9c677fb" ||
                           hash == "b5265275fc2c53fd84cdc0de510665d71f659bfa83fc417fca6dbb4189c009a7";
                case 9008:
                    return hash == "e9b9bee3440f54dc44355f08c9bd827b786bcb36190e4d94c2ec1e9a8f61aeac" ||
                           hash == "486f0850cc4fe972ab9b992591f568230af45ee5b47d95ee00186cf7ef552d6f";
                case 9009:
                    return hash == "75178a6849056d0649124285a6df16758c10325e298959f66091c2a1bf54e530" ||
                           hash == "8fca81a9e6c518d74b7d31e9078f96ac37957dc584a77ff3e8aa878922ded843";
                default: return false;
            }
        }
    }
}
