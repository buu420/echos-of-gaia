using System;
using System.Linq;
using System.Text;
using Memoria.Accessibility.Navigation;
using Memoria.Assets;

internal static partial class Program
{
    private static void CheckBlueNarcissTargets()
    {
        Require(NativeWorldLandings.DisembarkNotice == "Ready to disembark. Press Cancel.", "English landing used the wrong native action");
        Localization.CurrentSymbol = "JP";
        Require(NativeWorldLandings.DisembarkNotice == "Ready to disembark. Press Confirm.", "Japanese landing used the wrong native action");
        Localization.CurrentSymbol = "US";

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
        var beachBlock = new WMBlock();
        ff9.world.InitialBlocks[14, 4] = beachBlock;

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
        Require(Shore() == null, "A previously unseen shore appeared from the native full map.");
        var locations = NativeWorldTargets.Read(context, geometry);
        Require(locations.Count == 1 && locations[0].NativeLocationId == 25 && locations[0].WorldEntranceTags.Length == 2,
            "A sailing destination used a marked foot-only pin or lost the real harbor event.");
        WMUIData.Marked = false;
        var catalog = new WorldTargetCatalog().Build(context, NativeWorldTargets.Read(context, geometry), null);
        Require(catalog.Targets.Single().NativeLocationId == 25, "The real native harbor was hidden by its unmarked pin.");

        ff9.w_naviMode = 1;
        NativeWorldLandmarks.InCamera = false;
        Require(Shore() == null, "A previously unseen shore appeared outside the camera.");
        NativeWorldLandmarks.InCamera = true;
        Require(Shore()?.Observed == true, "The visible stock shore was not recorded.");
        ff9.w_naviMode = 2;
        NativeWorldLandmarks.InCamera = false;
        beachBlock.IsReady = false;
        Require(Shore()?.Observed == true, "The logged same-pose shore disappeared after it had been seen.");
        Require(NativeWorldTargets.Read(context, BoatBeach(context.Generation, berth, 54))
            .All(target => target.Id.NativeId != WorldBoatLanding.VillageShore), "An observed shore bypassed the active terrain proof.");

        context.Position = berth;
        var target = new NavigationTarget { Id = Shore().Id, Generation = context.Generation, Position = berth };
        Require(NativeWorldLandings.ArrivalReady(context, target, geometry) == false,
            "The full map treated the ship's ordinary disembark control as ready.");
        ff9.w_naviMode = 1;
        context.CanControl = true;
        beachBlock.IsReady = true;
        Require(NativeWorldLandings.ArrivalReady(context, target, geometry) == true,
            "The ready shore did not pass the native Confirm readback.");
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
        Require(Shore() == null, "The shore remained observed after changing transport.");
        NativeWorldLandmarks.InCamera = true;
        Require(Shore() != null, "Returning to the boat did not allow a new sighting.");
        NativeWorldLandmarks.InCamera = false;
        context.SaveIdentity = "different save";
        Require(Shore() == null, "A saved game's previous shore sighting leaked into this save.");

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
        Console.WriteLine("PASS Blue Narciss native harbor targets, stable shore observation, committed pose and disembark gates");
    }

    private static WorldGeometrySnapshot BoatBeach(long generation, NavigationPoint berth, int terrain)
    {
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

        static WorldSurface Face(int id, int terrain, params NavigationPoint[] points) =>
            new WorldSurface { Id = id, BlockId = 110, TerrainId = terrain << 2, NormalY = 1, Vertices = points };
    }
}
