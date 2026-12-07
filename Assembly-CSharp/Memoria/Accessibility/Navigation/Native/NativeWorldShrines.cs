using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class NativeWorldShrines
    {
        internal const string EntryNotice = "Shrine entrance is ready. Press Cancel to enter.";
        private const int FirstDropOff = 10600;
        private const int PhaseLength = 20;
        // World 9007, director entry 0. These are event cells, including
        // the native event bits from the world walkmesh.
        private static readonly WorldPlace[] Places =
        {
            WorldPlace.WaterShrine, WorldPlace.FireShrine, WorldPlace.WindShrine, WorldPlace.EarthShrine
        };
        private static readonly int[][] EntranceTags =
        {
            new[] { 0x9219, 0x921d, 0x9319, 0x931d },
            new[] { 0x833d, 0x8341 },
            new[] { 0x9a3d, 0x9b3d, 0x9c3d, 0x9a41, 0x9b41, 0x9c41 },
            new[] { 0x8b91 }
        };

        internal static bool IsShrine(int location) => Array.IndexOf(Places, (WorldPlace)(location + 1)) >= 0;

        internal static bool IsApproach(NavigationTarget target) =>
            target != null && target.NativeLocationId < 0 && target.PhysicalIdentity.Kind == TargetKind.WorldLocation &&
            IsShrine(target.PhysicalIdentity.NativeId);

        private static int ActivePhase(NavigationContext context, EventEngine engine, int location)
        {
            int progress = context.StoryProgress - FirstDropOff;
            if (progress < 0 || progress >= Places.Length * PhaseLength || context.LogicalMapKey != "world:1" ||
                context.Transport.Kind != TransportKind.HildaGarde || FF9StateSystem.Common.FF9.wldMapNo != 9007)
                return -1;
            int phase = progress / PhaseLength;
            if ((int)Places[phase] != location + 1)
                return -1;
            // G5[190] is the world script's current transport. Entry 1
            // publishes the prompt and reads the airship's Cancel action.
            var globals = FF9StateSystem.EventState.gEventGlobal;
            if (globals == null || globals.Length <= 190 || globals[190] != 8 || !NativeWorldAirship.HasOriginalWorldDirector(engine))
                return -1;
            var prompt = engine.FindObjByUID(1);
            if (prompt?.ebData == null || prompt.sid != 1)
                return -1;
            // JP bytecode uses the other logical bit, which ETb swaps in Japanese.
            string hash = NativeFieldTargets.Fingerprint(prompt.ebData);
            bool originalPrompt = hash == "7eb8db7c567fc52530ae5cee107c735ed0b167b7f650a52789b5155a95ec5ca0" ||
                hash == "310838d065be4f938a34b03f70ac0d3804d017150d73ba310b5ffcf1552e8c2f";
            return originalPrompt ? phase : -1;
        }

        internal static WorldTargetObservation Approach(int location, bool marked, NavigationContext context, EventEngine engine,
            WorldGeometrySnapshot geometry, NavigationPoint chartPosition, string label)
        {
            if (geometry?.Complete != true || geometry.Rules?.Flying != true || String.IsNullOrEmpty(label))
                return null;
            int phase = ActivePhase(context, engine, location);
            if (phase < 0)
                return null;
            var surface = geometry.ProbeFromSky(chartPosition, geometry.Rules.CurrentTerrainId, null);
            if (surface == null || !IsEntrance(phase, chartPosition, surface.TerrainId))
                return null;
            return new WorldTargetObservation
            {
                Id = new TargetIdentity(TargetKind.WorldLocation, context.LogicalMapKey, location),
                Label = label,
                Position = chartPosition,
                Available = true,
                Marked = marked,
                Observed = true
            };
        }

        internal static bool ApproachIsActive(NavigationContext context, NavigationTarget target) =>
            ActivePhase(context, NativeSceneReferences.Read<EventEngine>(), target.PhysicalIdentity.NativeId) >= 0;

        internal static bool PromptReady(NavigationContext context, NavigationTarget target)
        {
            var engine = NativeSceneReferences.Read<EventEngine>();
            int location = target.PhysicalIdentity.NativeId;
            int phase = ActivePhase(context, engine, location);
            if (phase < 0 || !IsEntrance(phase, context.Position, ff9.m_moveActorID))
                return false;
            var map = engine.GetMapVar();
            return map != null && map.Length > 35 && map[35] == 0 && map[28] == location + 1;
        }

        private static bool IsEntrance(int phase, NavigationPoint point, int terrain) =>
            Array.IndexOf(EntranceTags[phase], WorldEntranceScripts.EventTag(WorldGeometrySnapshot.Cell(point), terrain)) >= 0;
    }
}
