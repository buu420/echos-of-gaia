using System;
using System.Linq;
using Memoria.Accessibility.Navigation;

internal static partial class Program
{
    private static int Main()
    {
        try
        {
            // The two actual native map pins, with their discovery bits still unset.
            ff9.w_naviLocationPos[0, 3] = new ff9.navipos { vx = 1, vy = 1, tx = 306501, ty = -204700 };
            ff9.w_naviLocationPos[0, 11] = new ff9.navipos { vx = 1, vy = 1, tx = 297056, ty = -215824 };
            var context = new NavigationContext
            {
                LogicalMapKey = "world:0", Generation = 1, SaveIdentity = "unvisited-cavern",
                PlayerIdentity = 12, Transport = new TransportIdentity(TransportKind.Foot, 12, 0),
                Position = new NavigationPoint(311341f / 256, 3.377f, -191812f / 256)
            };
            NativeWorldEntrances.Open = true;
            WMUIData.Marked = false;
            NativeWorldLandmarks.InCamera = false;
            Require(NativeWorldTargets.Read(context, null).Count == 2,
                "An open Ice Cavern entrance was hidden until its mouth entered the camera.");
            var catalog = new WorldTargetCatalog().Build(context, NativeWorldTargets.Read(context, null), null);
            Require(catalog.Targets.Count == 2, "The entity catalog dropped the native entrances before reachability filtering.");
            Require(catalog.Targets.Select(target => target.Label).Distinct().Count() == 2,
                "The two Ice Cavern entrances lost their side labels.");
            Console.WriteLine("PASS unvisited Ice Cavern enters Towns before camera discovery");

            context.Generation++;
            Require(NativeWorldTargets.Read(context, null).Count == 2, "A battle return reset the unvisited entrance list.");
            Console.WriteLine("PASS open native entrances survive a world generation change");

            NativeWorldEntrances.Open = false;
            Require(NativeWorldTargets.Read(context, null).Count == 0, "A closed native branch offered an entrance.");
            Console.WriteLine("PASS closed native branches remain excluded");

            context.Transport = new TransportIdentity(TransportKind.HildaGarde, 12, 9);
            NativeWorldEntrances.Open = true;
            Require(NativeWorldTargets.Read(context, null).Count == 0, "Airship pins bypassed native map availability.");
            WMUIData.Marked = true;
            Require(NativeWorldTargets.Read(context, null).Count == 2, "Marked native airship pins disappeared.");
            Console.WriteLine("PASS airships continue to use native available map pins");

            CheckBlueNarcissTargets();
            CheckAirshipLandings();
            CheckShrineTarget();
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine("FAIL world target presentation: " + error.Message);
            return 1;
        }
    }
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void CheckAirshipLandings()
    {
        var engine = EventEngine.Instance;
        engine.Scripts[0] = new Obj { sid = 0, ebData = System.Text.Encoding.ASCII.GetBytes(
            "a7d53a94f33464e52ce694eb81ee761d841d35cd9445625ecd8c2002acc99756") };
        engine.Scripts[3] = new Obj { sid = 3, ebData = System.Text.Encoding.ASCII.GetBytes(
            "c6457735eb81eb87c5cc866f9d8b1f35561fcf8dee45f4f7d8fefda0b9c677fb") };
        FF9StateSystem.Common.FF9.wldMapNo = 9007;
        FF9StateSystem.EventState.gEventGlobal[190] = 8;
        ff9.w_moveCHRControl_No = 8;
        ff9.w_naviMode = 0;
        ff9.AirshipLanding = true;
        WMUIData.ActiveMapNo = 1;
        WMUIData.Marked = false;
        ff9.w_naviLocationPos[1, 39] = new ff9.navipos { vx = 59, vy = 161, tx = 97345, ty = -262526 };
        ff9.w_naviLocationPos[1, 44] = new ff9.navipos { vx = 2, vy = 2, tx = 49000, ty = -122000 };
        var context = new NavigationContext
        {
            LogicalMapKey = "world:1", Generation = 9, StoryProgress = 10400, CanControl = true, CanInspect = true,
            Transport = new TransportIdentity(TransportKind.HildaGarde, 9, 9)
        };
        var plateau = new WorldSurface { Id = 1, BlockId = 390, TerrainId = 0x3034, NormalY = 1,
            Vertices = new[] { new NavigationPoint(387, 16.580f, -1025), new NavigationPoint(405, 16.580f, -1025),
                new NavigationPoint(387, 16.580f, -1043) } };
        var grass = new WorldSurface { Id = 2, BlockId = 171, TerrainId = 0x2c14, NormalY = 1,
            Vertices = new[] { new NavigationPoint(209, -3.966f, -457), new NavigationPoint(224, -3.966f, -457),
                new NavigationPoint(209, -3.966f, -472) } };
        var geometry = new WorldGeometrySnapshot(9, "reviewed grass", new[] { plateau, grass },
            new TransportRules { Flying = true, ControlMode = 8, ControlType = 1 }, true);

        var unmarked = NativeWorldTargets.Read(context, geometry);
        Require(unmarked.Single().Id.NativeId == 39 && unmarked[0].NativeLocationId == -1 &&
            unmarked[0].Label.StartsWith("Daguerreo landing"), "Undiscovered Daguerreo must offer the physical approach.");
        WMUIData.Marked = true;
        var marked = NativeWorldTargets.Read(context, geometry);
        Require(marked.Count == 2 && marked.All(t => t.NativeLocationId == -1),
            "The two shelf approaches must replace their unsafe overhead pins without duplicates.");
        Require(NativeWorldAirship.CanLand(context), "A positive native landing check did not reach navigation.");
        engine.Map[37] = 13;
        Require(!NativeWorldAirship.CanLand(context), "Landing feedback leaked during a native disembark transition.");
        engine.Map[37] = 0;
        ff9.w_naviMode = 2;
        context.WorldMapOpen = true;
        Require(!NativeWorldAirship.CanLand(context) && NativeWorldTargets.Read(context, geometry).Count == 2,
            "The full map must list the approaches with landing feedback gated.");

        WMUIData.Marked = false;
        engine.Scripts[0].ebData = new byte[] { 0 };
        Require(NativeWorldTargets.Read(context, geometry).Count == 0,
            "An altered world director inherited the reviewed stock plateau.");
        Console.WriteLine("PASS Daguerreo and Ipsen airship landing approaches and native landing gates");
    }

    private static void CheckShrineTarget()
    {
        var engine = EventEngine.Instance;
        engine.Scripts[0] = new Obj { sid = 0, ebData = System.Text.Encoding.ASCII.GetBytes(
            "a7d53a94f33464e52ce694eb81ee761d841d35cd9445625ecd8c2002acc99756") };
        engine.Scripts[1] = new Obj { sid = 1, ebData = System.Text.Encoding.ASCII.GetBytes(
            "7eb8db7c567fc52530ae5cee107c735ed0b167b7f650a52789b5155a95ec5ca0") };
        FF9StateSystem.Common.FF9.wldMapNo = 9007;
        FF9StateSystem.EventState.gEventGlobal[190] = 8;
        WMUIData.ActiveMapNo = 1;
        WMUIData.Marked = false;
        ff9.w_naviLocationPos[1, 43] = new ff9.navipos { vx = 35, vy = 95, tx = 57147, ty = -155460 };
        var context = new NavigationContext
        {
            LogicalMapKey = "world:1", Generation = 10, StoryProgress = 10600, CanControl = true, CanInspect = true,
            Transport = new TransportIdentity(TransportKind.HildaGarde, 9, 9)
        };
        var water = new WorldSurface
        {
            Id = 1, BlockId = 219, TerrainId = 0x40ee, NormalY = 1,
            Vertices = new[] { new NavigationPoint(221, -2, -605), new NavigationPoint(229, -2, -605),
                new NavigationPoint(221, -2, -610) }
        };
        var geometry = new WorldGeometrySnapshot(context.Generation, "shrine trigger terrain", new[] { water },
            new TransportRules { Flying = true, ControlMode = 8, ControlType = 2 }, true);

        var observations = NativeWorldTargets.Read(context, geometry);
        var target = new WorldTargetCatalog().Build(context, observations, null).Targets.Single();
        Require(target.Label == "Water Shrine" && target.NativeLocationId == -1,
            "The active undiscovered shrine must be an airship interaction approach.");

        ff9.m_moveActorID = water.TerrainId;
        context.Position = target.Position;
        engine.Map[28] = 100;
        Require(!NativeWorldShrines.PromptReady(context, target), "Arrival was reported before the native prompt.");
        engine.Map[28] = 44;
        Require(NativeWorldShrines.PromptReady(context, target), "The native Water Shrine prompt was missed.");

        context.StoryProgress = 10620;
        WMUIData.Marked = true;
        Require(!NativeWorldShrines.PromptReady(context, target) &&
            !NativeWorldTargets.Read(context, geometry).Any(row => row.Id.NativeId == 43),
            "The completed shrine leaked into the current flight targets.");
        context.WorldMapOpen = true;
        Require(NativeWorldTargets.Read(context, geometry).Any(row => row.Id.NativeId == 43 && row.Marked),
            "The historical pin disappeared from the full chart.");
        Console.WriteLine("PASS unvisited shrine flight, native prompt, and completed shrine chart pin");
    }
}
