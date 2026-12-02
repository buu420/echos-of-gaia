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
        var geometry = BoatBeaches(context.Generation, (berth, WorldBoatLanding.BoatTerrain, 29));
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
        Require(NativeWorldTargets.Read(context, BoatBeaches(context.Generation, (berth, 54, 29)))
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
        var regional = WorldBoatLanding.Sites.Single(site => site.Region == 4);
        var wrongRegion = WorldBoatLanding.Sites.Single(site => site.Region == 5);
        var voyageGeometry = BoatBeaches(context.Generation, (berth, WorldBoatLanding.BoatTerrain, 29),
            (palaceBerth, WorldBoatLanding.BoatTerrain, 37), (regional.Point, WorldBoatLanding.BoatTerrain, 4),
            (wrongRegion.Point, WorldBoatLanding.BoatTerrain, 4));
        var secondVoyage = new WorldTargetCatalog().Build(context, NativeWorldTargets.Read(context, voyageGeometry), null);
        Require(secondVoyage.Targets.Any(item => item.Id.NativeId == WorldBoatLanding.PalaceShore && item.Category == NavigationCategory.Towns) &&
            secondVoyage.Targets.Any(item => item.Id.NativeId == WorldBoatLanding.VillageShore) &&
            secondVoyage.Targets.Any(item => item.Id.NativeId == regional.Id && item.Label == "Native region, beach landing") &&
            secondVoyage.Targets.All(item => item.Id.NativeId != wrongRegion.Id && item.NativeLocationId != 33),
            "The sailing list omitted a distant beach or included an inland or mismatched beach target.");
        context.StoryProgress = 9510;
        Require(NativeWorldTargets.Read(context, voyageGeometry).Any(item => item.Id.NativeId == WorldBoatLanding.PalaceShore),
            "The learned Palace shore disappeared after the first entrance.");
        context.Position = berth;
        Require(NativeWorldLandings.ArrivalReady(context, target, voyageGeometry) == true,
            "An earlier shore lost its ordinary disembark action after story progress.");
        context.Position = regional.Point;
        target.Id = new TargetIdentity(TargetKind.WorldLocation, context.LogicalMapKey, regional.Id);
        Require(NativeWorldLandings.ArrivalReady(context, target, voyageGeometry) == true,
            "The regional landing did not expose the native disembark action.");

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

    private static WorldGeometrySnapshot BoatBeaches(long generation, params (NavigationPoint Point, int Terrain, int Region)[] sites)
    {
        var faces = sites.SelectMany((site, index) =>
        {
            var berth = site.Point;
            int block = (int)(berth.X / 64) + 24 * (int)(-berth.Z / 64);
            int sea = site.Terrain << 2, land = 30 << 2 | site.Region << 8;
            var a = new NavigationPoint(berth.X - 5, 0, berth.Z - 6);
            var b = new NavigationPoint(berth.X + .3f, 0, berth.Z - 6);
            var c = new NavigationPoint(berth.X - 5, 0, berth.Z + 6);
            var d = new NavigationPoint(berth.X + .3f, 0, berth.Z + 6);
            var e = new NavigationPoint(berth.X + 6, 0, berth.Z - 6);
            var f = new NavigationPoint(berth.X + 6, 0, berth.Z + 6);
            return new[]
            {
                Face(0, sea, a, b, c), Face(1, sea, b, d, c),
                Face(2, land, b, e, d), Face(3, land, e, f, d)
            };

            WorldSurface Face(int id, int terrain, params NavigationPoint[] points) =>
                new WorldSurface { Id = 4 * index + id, BlockId = block, TerrainId = terrain, NormalY = 1, Vertices = points };
        }).ToArray();
        return new WorldGeometrySnapshot(generation, "shore", faces, new TransportRules
        {
            ControlMode = 7, ControlType = 2, LimitHigh = 0x02600000, CurrentTerrainId = sites[0].Terrain << 2
        }, true);
    }
}
