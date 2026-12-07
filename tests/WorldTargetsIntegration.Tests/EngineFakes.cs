using System.Collections.Generic;
using Memoria.Accessibility.Navigation;

namespace UnityEngine
{
    public static class Object
    {
        public static T FindObjectOfType<T>() where T : class => EventEngine.Instance as T;
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    }
    public sealed class Transform
    {
        public Vector3 position;
        public Vector3 TransformPoint(Vector3 point) => new Vector3(position.x + point.x, position.y + point.y, position.z + point.z);
    }
    public sealed class GameObject { public bool activeInHierarchy = true; }
}

public sealed class WorldActor
{
    public UnityEngine.Vector3 RealPosition;
    public UnityEngine.Transform transform = new UnityEngine.Transform();
    public Actor originalActor;
}
public sealed class Actor
{
    public int index, uid, talkRad, speed, flags, collRad, ovalRatio;
    public float[] pos;
    public bool isEnableRenderer;
    public UnityEngine.GameObject go;
    public WorldActor wmActor;
}
public sealed class Obj { public int sid; public byte[] ebData; }
public sealed class ObjList { public Actor obj; public ObjList next; }
public sealed class EventEngine
{
    public static readonly EventEngine Instance = new EventEngine();
    public readonly Obj[] Scripts = new Obj[4];
    public readonly byte[] Map = new byte[80];
    public int gMode = 3;
    public Obj FindObjByUID(int uid) => Scripts[uid];
    public byte[] GetMapVar() => Map;
    public Actor GetControlChar() => null;
    public ObjList GetActiveObjList() => null;
    public bool objIsVisible(Actor actor) => true;
}
public static class ff9
{
    public struct navipos { public int vx, vy, tx, ty; }
    public sealed class Transport { public uint[] limit; public int flg_gake, radius; }
    public static navipos[,] w_naviLocationPos = new navipos[2, 64];
    public static WorldActor w_movePlanePtr, w_moveChocoboPtr, w_moveActorPtr;
    public static WMWorld world;
    public static int w_moveCHRControl_No, w_frameDisc, w_naviMode, w_framePhase;
    public static int m_moveActorID;
    public static bool w_blockReady, w_frameEventEnable;
    public static bool AirshipLanding;
    public static bool w_movementCanLandAirship() => AirshipLanding;
    public static float w_moveCHRControl_RotTrue;
    public static Transport[] w_moveCHRControl = new Transport[8];
    public static uint[] w_movementGroundStatus = { 0x5c126670, 0x18ff3cff };
    public static float S(int value) => value / 256f;
    public static int m_GetIDArea(int terrain) => (terrain & 0x3f00) >> 8;
}
public sealed class WMWorld { public WMBlock[,] InitialBlocks = new WMBlock[24, 20]; }
public sealed class WMBlock
{
    public bool IsReady = true;
    public int Form = 1;
    public UnityEngine.Transform Transform = new UnityEngine.Transform();
}
public static class FF9StateSystem
{
    public static class Common
    {
        public static class FF9 { public static int wldMapNo; }
    }
    public static class EventState { public static byte[] gEventGlobal = new byte[256]; }
}
public static class WMUIData
{
    public static int ActiveMapNo;
    public static bool PlaneIsAvailable => false;
    public static bool ChocoboIsAvailable => false;
    public static bool Marked;
    public static bool LocationAvailable(int id) => Marked;
}
public static class FF9TextTool
{
    public static string WorldLocationText(int region) => region == 4 ? "Native region" : "Other region";

    public static string[] GetTableText(uint table)
    {
        var text = new string[65];
        text[4] = text[12] = "Ice Cavern";
        text[26] = "Lindblum Harbor";
        text[34] = "Madain Sari";
        text[40] = "Daguerreo";
        text[45] = "Ipsen’s Castle";
        text[27] = "Earth Shrine";
        text[39] = "Wind Shrine";
        text[44] = "Water Shrine";
        text[49] = "Fire Shrine";
        return text;
    }
}
namespace Assets.Sources.Scripts.UI.Common { }
namespace Memoria.Accessibility.Navigation
{
    internal static class NativeSceneReferences
    {
        internal static T Read<T>() where T : class => EventEngine.Instance as T;
    }
    internal static class NativeWorldEntrances
    {
        internal static bool Open;
        private static TransportKind _transport;
        internal static void Read(EventEngine engine, NavigationContext context) { _transport = context.Transport.Kind; }
        internal static int[] OpenTags(int place)
        {
            if (_transport == TransportKind.Boat)
                return place == 26 && Open ? new[] { 0xa269, 0xa26d } : null;
            return place == 4 || place == 12 ? (Open ? new[] { place == 4 ? 0x9895 : 0x9a91 } : new int[0]) : null;
        }
    }
    internal static class NativeWorldLandmarks
    {
        internal static bool SandPitsEnabled() => true;
        internal static bool InCamera;
        internal static bool VisibleEntrance(int[] tags, NavigationPoint marker, NavigationContext context, WorldGeometrySnapshot geometry) => InCamera;
        internal static bool OnScreen(UnityEngine.Vector3 point) => InCamera;
        internal static void Append(List<WorldTargetObservation> result, NavigationContext context, EventEngine engine, string[] text) { }
    }
    internal static class NativeFieldTargets
    {
        internal static string Fingerprint(byte[] bytes) => System.Text.Encoding.ASCII.GetString(bytes);
    }
}
