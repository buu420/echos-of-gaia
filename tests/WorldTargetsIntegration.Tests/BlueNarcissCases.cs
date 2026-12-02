using System;
using System.Linq;
using System.Text;
using Memoria.Accessibility.Navigation;

internal static partial class Program
{
    private static void CheckBlueNarcissTargets()
    {
        var engine = EventEngine.Instance;
        var helm = new Obj
        {
            sid = 3,
            ebData = Encoding.ASCII.GetBytes("e85c8f8310dc248763ab5c96163276c0a3c1a55537e39ee675b6191c8549162f")
        };
        engine.Scripts[3] = helm;
        engine.Scripts[0] = new Obj
        {
            sid = 0,
            ebData = Encoding.ASCII.GetBytes("91abd486d74b76ce2a5aac1a1651da85175c344a761a4ef08a70bbfef0d2f952")
        };
        FF9StateSystem.Common.FF9.wldMapNo = 9003;
        FF9StateSystem.EventState.gEventGlobal[190] = 7;
        ff9.w_moveCHRControl_No = 7;
        ff9.w_frameDisc = 1;
        ff9.w_framePhase = 2;
        ff9.w_frameEventEnable = ff9.w_blockReady = true;
        ff9.w_moveActorPtr = new WorldActor();
        ff9.w_moveCHRControl[0] = new ff9.Transport { limit = new uint[] { 0x0010667f, 0xd8ff3cff } };
        ff9.w_moveCHRControl[7] = new ff9.Transport { radius = 560 };
        ff9.world = new WMWorld();

        ff9.w_naviLocationPos[0, 25] = new ff9.navipos { vx = 1, vy = 1, tx = 220658, ty = -283260 };
        ff9.w_naviLocationPos[0, 33] = new ff9.navipos { vx = 1, vy = 1, tx = 244480, ty = -78080 };
        WMUIData.Marked = true;
        NativeWorldEntrances.Open = true;

        var context = new NavigationContext
        {
            LogicalMapKey = "world:1", Generation = 3, SaveIdentity = "first voyage", StoryProgress = 9400,
            PlayerIdentity = 6, Transport = new TransportIdentity(TransportKind.Boat, 6, 8),
            Position = new NavigationPoint(924.3607f, -0.703125f, -183.408f), Foreground = true, CanInspect = true
        };
        var berth = WorldBoatLanding.LandingPoint(WorldBoatLanding.VillageShore);
        var geometry = BoatBeach(context.Generation, berth, WorldBoatLanding.BoatTerrain);
        WorldTargetObservation Shore() => NativeWorldTargets.Read(context, geometry)
            .SingleOrDefault(target => target.Id.NativeId == WorldBoatLanding.VillageShore);

        NativeWorldLandmarks.InCamera = true;
        ff9.w_naviMode = 2;
        context.WorldMapOpen = true;
        Require(Shore()?.Observed == true, "The first story destination vanished on the full map.");
        var locations = NativeWorldTargets.Read(context, geometry);
        Require(locations.Single(item => item.NativeLocationId == 25).WorldEntranceTags.Length == 2 &&
            locations.Single(item => item.NativeLocationId == 33).WorldEntranceTags.Length == 0,
            "The chart lost an inland marker or treated it as a ship entrance.");
        WMUIData.Marked = false;
        var catalog = new WorldTargetCatalog().Build(context, NativeWorldTargets.Read(context, geometry), null);
        Require(catalog.Targets.Any(item => item.NativeLocationId == 25) &&
            catalog.Targets.All(item => item.NativeLocationId != 33), "An unmarked harbor disappeared or an unavailable pin leaked.");

        ff9.w_naviMode = 1;
        context.WorldMapOpen = false;
        NativeWorldLandmarks.InCamera = false;
        Require(Shore()?.Observed == true, "The learned destination still depended on the camera.");
        var villageProgress = context.StoryProgress;
        context.StoryProgress = 9399;
        Require(Shore() == null, "The shore appeared before the story briefing.");
        context.StoryProgress = villageProgress;
        ff9.w_naviMode = 2;
        Require(NativeWorldTargets.Read(context, BoatBeach(context.Generation, berth, 54))
            .All(target => target.Id.NativeId != WorldBoatLanding.VillageShore), "The story landing bypassed the active terrain proof.");

        context.Position = berth;
        var target = new NavigationTarget { Id = Shore().Id, Generation = context.Generation, Position = berth };
        Require(NativeWorldLandings.ArrivalReady(context, target, geometry) == false,
            "The full map treated the ship's ordinary disembark control as ready.");
        ff9.w_naviMode = 1;
        context.CanControl = true;
        Require(NativeWorldLandings.ArrivalReady(context, target, geometry) == true,
            "The ready shore did not pass the native disembark readback.");
        engine.Map[37] = 1;
        Require(NativeWorldLandings.ArrivalReady(context, target, geometry) == false,
            "A busy scene was announced as ready to disembark.");
        engine.Map[37] = 0;
        FF9StateSystem.EventState.gEventGlobal[190] = 0;
        Require(NativeWorldLandings.ArrivalReady(context, target, geometry) == false,
            "The resolved native foot state was announced as a ship disembark.");
        FF9StateSystem.EventState.gEventGlobal[190] = 7;

        context.Transport = new TransportIdentity(TransportKind.Foot, 12, 0);
        Require(Shore() == null, "The sailing target persisted after the native foot handoff.");
        context.Transport = new TransportIdentity(TransportKind.Boat, 6, 8);
        context.StoryProgress = 9450;
        context.Position = new NavigationPoint(950.1289f, -0.703125f, -305.0586f);
        var palaceBerth = WorldBoatLanding.LandingPoint(WorldBoatLanding.PalaceShore);
        var palaceGeometry = BoatBeach(context.Generation, palaceBerth, WorldBoatLanding.BoatTerrain);
        var secondVoyage = NativeWorldTargets.Read(context, palaceGeometry);
        Require(secondVoyage.Any(item => item.Id.NativeId == WorldBoatLanding.PalaceShore) && Shore() == null,
            "Story did not switch to the distant Desert Palace shore at the reported checkpoint.");
        context.StoryProgress = 9510;
        Require(NativeWorldTargets.Read(context, palaceGeometry).All(item => item.Id.NativeId != WorldBoatLanding.PalaceShore),
            "The Palace landing was still offered after the first entrance.");

        var actor = new Actor
        {
            index = 8, pos = new[] { 880.8503f * 256, -180f, -1139.455f * 256 },
            wmActor = new WorldActor { RealPosition = new UnityEngine.Vector3(880.7966f, -0.703125f, -1140.161f) }
        };
        Require(NativeWorldLandings.ReadNavigationPosition(engine, actor).X == 880.8503f,
            "The boat's route origin used the interpolated rendering on forbidden terrain.");
        Require(NativeWorldLandings.HasLinkedHarborCells(engine), "The stock pair of harbor entrance tags was not admitted.");
        engine.Scripts[0].ebData = new byte[] { 2 };
        Require(!NativeWorldLandings.HasLinkedHarborCells(engine), "A modified director inherited the stock harbor rule.");
        engine.Scripts[3] = new Obj { sid = 3, ebData = new byte[] { 1 } };
        Require(NativeWorldLandings.ReadNavigationPosition(engine, actor).X == actor.wmActor.RealPosition.x,
            "A changed world ship script inherited the stock actor pose override.");
        Console.WriteLine("PASS Blue Narciss native harbor targets, learned shore routes, committed pose and disembark gates");
    }

    private static WorldGeometrySnapshot BoatBeach(long generation, NavigationPoint berth, int terrain)
    {
        int block = (int)(berth.X / 64) + 24 * (int)(-berth.Z / 64);
        var a = new NavigationPoint(berth.X - 5, 0, berth.Z - 6);
        var b = new NavigationPoint(berth.X + .3f, 0, berth.Z - 6);
        var c = new NavigationPoint(berth.X - 5, 0, berth.Z + 6);
        var d = new NavigationPoint(berth.X + .3f, 0, berth.Z + 6);
        var e = new NavigationPoint(berth.X + 6, 0, berth.Z - 6);
        var f = new NavigationPoint(berth.X + 6, 0, berth.Z + 6);
        return new WorldGeometrySnapshot(generation, "shore", new[]
        {
            Face(0, terrain, a, b, c), Face(1, terrain, b, d, c),
            Face(2, 30, b, e, d), Face(3, 30, e, f, d)
        }, new TransportRules { ControlMode = 7, ControlType = 2, LimitHigh = 0x02600000, CurrentTerrainId = terrain << 2 }, true);

        WorldSurface Face(int id, int terrain, params NavigationPoint[] points) =>
            new WorldSurface { Id = id, BlockId = block, TerrainId = terrain << 2, NormalY = 1, Vertices = points };
    }
}
