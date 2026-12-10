using System;
using System.IO;
using System.Security.Cryptography;
namespace Memoria.Accessibility.Navigation
{
    // Detached native inputs. Adjacency arrays use geometry edge order [1,2,0];
    // clone VALUES retain native edge numbering, as BGI_traverseTriangles does.
    public sealed class FieldNativeTriangleData
    {
        public NavigationPoint[] OriginalVertices,CrossingVertices;
        public NavigationPoint FloorDelta,Normal;
        public int[] RuntimeNeighbors,NativeNeighbors,EdgeClones;
        public int RuntimeFlags,NativeFlags,NormalIndex=-1,NormalInverseY,Plane,ThetaX,ThetaZ;
        public int Projection; // 0 XZ, 1 YZ, 2 XY. Steep crossings remain unsupported.
    }
    public static class FieldNativeGeometryContract
    {
        public static FieldTriangle CreateTriangle(int id,int floor,int map,FieldNativeTriangleData native)
        {
            if(native==null || !Points(native.OriginalVertices) || !Points(native.CrossingVertices) ||
                !Three(native.RuntimeNeighbors) || !Three(native.NativeNeighbors) || !Three(native.EdgeClones) ||
                !native.FloorDelta.IsFinite || !native.Normal.IsFinite || native.Projection<0 || native.Projection>2)return null;
            var support=new NavigationPoint[3];var radius=new NavigationPoint[3];
            for(int i=0;i<3;i++) {
                var original=native.OriginalVertices[i];var delta=native.FloorDelta;
                support[i]=new NavigationPoint(original.X,original.Y+delta.Y,original.Z);
                radius[i]=map==2952?new NavigationPoint(original.X+delta.X,original.Y+delta.Y,original.Z+delta.Z):original;
            }
            bool treno = map == 903 || map == 906 || map == 908 || map == 915;
            return new FieldTriangle{Id=id,Floor=floor,Vertices=support,RadiusVertices=radius,Neighbors=native.RuntimeNeighbors,
                Enabled=(native.NativeFlags&1)!=0,RuntimeEnabled=(native.RuntimeFlags&1)!=0,Attributes=(byte)(native.NativeFlags>>8),Native=native,
                ReviewedBoundaryEdges=ReviewedBoundary(id,floor,map,native),
                ReviewedBoundaryClearance=map==906?97:treno?104:68,ReviewedBoundaryMaximumRadius=treno?120:80};
        }

        // On this original spiral, the native controller walks between opposing
        // walls by applying collision forces. A full static radius cannot fit.
        // Match the six original wall edges before allowing that narrow passage
        // in the planner. The native controller still uses its full body radius.
        private static int ReviewedBoundary(int id,int floor,int map,FieldNativeTriangleData native)
        {
            if(!native.FloorDelta.Equals(new NavigationPoint()))return 0;
            int edge;
            NavigationPoint a,b;
            // The narrow Treno paths use the native controller's wall forces.
            // These exact walls use reviewed planning clearance; movement still
            // uses Steiner's original 120-unit body and live floor collision.
            if (map == 903 && floor == 2 && id == 231) {
                edge = 0; a = new NavigationPoint(4238, 0, -2707); b = new NavigationPoint(4789, 508, -2396);
            } else if (map == 903 && floor == 2 && id == 232) {
                edge = 1; a = new NavigationPoint(4874, 508, -2575); b = new NavigationPoint(4342, 0, -2926);
            } else if (map == 906 && floor == 0) {
                switch (id) {
                case 21:
                    edge = 2; a = new NavigationPoint(1547, 2996, 11042); b = new NavigationPoint(2454, 2996, 11028); break;
                case 22:
                    edge = 0; a = new NavigationPoint(2444, 2996, 10827); b = new NavigationPoint(1504, 2996, 10848); break;
                case 64:
                    edge = 2; a = new NavigationPoint(1504, 2996, 10848); b = new NavigationPoint(1341, 2996, 10655); break;
                case 65:
                    edge = 1; a = new NavigationPoint(1372, 2996, 11064); b = new NavigationPoint(1547, 2996, 11042); break;
                default: return 0;
                }
            } else if (map == 908 && floor == 2) {
                switch (id) {
                case 99:
                    edge = 0; a = new NavigationPoint(1202, 7861, -21530); b = new NavigationPoint(1230, 7793, -21634); break;
                case 102:
                    edge = 2; a = new NavigationPoint(1186, 7925, -21406); b = new NavigationPoint(1202, 7861, -21530); break;
                case 112:
                    edge = 0; a = new NavigationPoint(1217, 7988, -21301); b = new NavigationPoint(1186, 7925, -21406); break;
                case 126:
                    edge = 1; a = new NavigationPoint(1015, 7988, -21146); b = new NavigationPoint(1149, 8054, -21005); break;
                case 129:
                    edge = 1; a = new NavigationPoint(1149, 8054, -21005); b = new NavigationPoint(1341, 8117, -20904); break;
                default: return 0;
                }
            } else if(map==915 && floor==2 && id==111) {
                edge=0;a=new NavigationPoint(-11583,0,-4822);b=new NavigationPoint(-11648,0,-4903);
            } else if(map==915 && floor==2 && id==142) {
                edge=2;a=new NavigationPoint(-11255,0,-4815);b=new NavigationPoint(-11583,0,-4822);
            } else {
                if(map!=164 || floor!=0)return 0;
                switch(id) {
                case 41:edge=1;a=new NavigationPoint(874,10901,4771);b=new NavigationPoint(992,10831,4655);break;
                case 42:edge=2;a=new NavigationPoint(966,10822,4508);b=new NavigationPoint(859,10891,4524);break;
                case 54:edge=1;a=new NavigationPoint(992,10831,4655);b=new NavigationPoint(1246,10695,4585);break;
                case 55:edge=2;a=new NavigationPoint(1178,10685,4460);b=new NavigationPoint(966,10822,4508);break;
                case 56:edge=2;a=new NavigationPoint(1270,10616,4417);b=new NavigationPoint(1178,10685,4460);break;
                case 57:edge=1;a=new NavigationPoint(1246,10695,4585);b=new NavigationPoint(1366,10627,4583);break;
                default:return 0;
                }
            }
            int next=(edge+1)%3;
            return native.NativeNeighbors[edge]==-1 && native.RuntimeNeighbors[edge]==-1 &&
                native.OriginalVertices[edge].Equals(a) && native.OriginalVertices[next].Equals(b) &&
                native.CrossingVertices[edge].Equals(new NavigationPoint(a.X,-a.Y,a.Z)) &&
                native.CrossingVertices[next].Equals(new NavigationPoint(b.X,-b.Y,b.Z)) ? 1<<edge : 0;
        }

        // The original Crystal World trail narrows below the static player
        // diameter. The field controller walks this section with wall forces.
        // Use a smaller planning margin on the stock trail's exterior only.
        internal static void ReviewCrystalWorldTrail(FieldTriangle triangle)
        {
            if (triangle.Floor != 0 || triangle.Id < 53 || triangle.Id > 75 ||
                !triangle.Native.FloorDelta.Equals(new NavigationPoint()))
                return;

            for (int edge = 0; edge < 3; edge++)
                if (triangle.Native.NativeNeighbors[edge] == -1 && triangle.Neighbors[edge] == -1)
                    triangle.ReviewedBoundaryEdges |= 1 << edge;
        }

        public static int Projection(int normalIndex,NavigationPoint normal)
        {
            if(normalIndex<0 || normal.Y>20724 || normal.Y< -20724)return 0;
            return Math.Abs(normal.X)>Math.Abs(normal.Z)?1:2;
        }
        public static string Fingerprint(string map,FieldGeometrySnapshot geometry)
        {
            // Typed binary encoding avoids reflection and large JSON allocations on
            // every owned frame. Player position/active triangle are not geometry.
            using(var stream=new MemoryStream(64+geometry.Triangles.Length*384))
            using(var writer=new BinaryWriter(stream)) {
                writer.Write(map??"");writer.Write(geometry.Radius);writer.Write(geometry.AttributeMask);writer.Write(geometry.BlockedAttributes);writer.Write(geometry.Triangles.Length);
                foreach(var tri in geometry.Triangles) {
                    writer.Write(tri.Id);writer.Write(tri.Floor);writer.Write(tri.Enabled);writer.Write(tri.RuntimeEnabled);writer.Write(tri.Attributes);writer.Write(tri.TraversalCost);writer.Write(tri.ReviewedBoundaryEdges);writer.Write(tri.ReviewedBoundaryClearance);writer.Write(tri.ReviewedBoundaryMaximumRadius);
                    Write(writer,tri.Vertices);Write(writer,tri.RadiusVertices);Write(writer,tri.Neighbors);
                    var native=tri.Native;writer.Write(native!=null);if(native==null)continue;
                    Write(writer,native.OriginalVertices);Write(writer,native.CrossingVertices);Write(writer,native.FloorDelta);Write(writer,native.Normal);
                    Write(writer,native.RuntimeNeighbors);Write(writer,native.NativeNeighbors);Write(writer,native.EdgeClones);
                    // Low bit 0x80 is native radius/traversal visitation scratch,
                    // not the high-byte 0x80 collision attribute. RadiusValid
                    // sets it while pushing away from a boundary.
                    writer.Write(native.RuntimeFlags&~0x80);writer.Write(native.NativeFlags&~0x80);writer.Write(native.NormalIndex);writer.Write(native.NormalInverseY);
                    writer.Write(native.Plane);writer.Write(native.ThetaX);writer.Write(native.ThetaZ);writer.Write(native.Projection);
                }
                writer.Flush();stream.Position=0;
                using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","");
            }
        }
        private static void Write(BinaryWriter writer,NavigationPoint point){writer.Write(point.X);writer.Write(point.Y);writer.Write(point.Z);}
        private static void Write(BinaryWriter writer,NavigationPoint[] points){writer.Write(points==null?-1:points.Length);if(points!=null)foreach(var point in points)Write(writer,point);}
        private static void Write(BinaryWriter writer,int[] values){writer.Write(values==null?-1:values.Length);if(values!=null)foreach(int value in values)writer.Write(value);}
        private static bool Three(int[] values){return values!=null&&values.Length==3;}
        private static bool Points(NavigationPoint[] values){return values!=null&&values.Length==3&&values[0].IsFinite&&values[1].IsFinite&&values[2].IsFinite;}
    }
}
