using System;
using System.Collections.Generic;
using System.Linq;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private sealed class MountainPathScene
        {
            public readonly string Map, Director, Mesh, Background, Player;
            public readonly int PlayerUid;

            public MountainPathScene(int field, string director, string mesh, string background = null, int playerUid = -1, string player = null)
            {
                int area = field - 1550;
                Map = $"field:{field}:FBG_N29_CPMP_MAP{510 + area}_CM_MP{area}_0";
                Director = director;
                Mesh = mesh;
                Background = background;
                PlayerUid = playerUid;
                Player = player;
            }
        }

        private static readonly MountainPathScene[] MountainScenes =
        {
            new MountainPathScene(1550, "826353080c211a2870fdbb94614b48aefff7415537fca3b0ed9fd6325dd13a02",
                "52595ed4a1af7b4d0d7ca056bb53241ce044ae518ca306ef5c4231cc3e653d0c",
                "6cb10f9dd194506761c7ad238f0317ccd0a02ca1123b0ff6c19d93b360e2541a", 13,
                "f67cf7b9dad4b7f393020305c92c5b6ae681aee46b68d3e9c7bc587e091c422d"),
            new MountainPathScene(1551, "714575dea3c1e72e4d7fa067566a0f90ebe05ed27659bc56f604fa5a9804af28",
                "c337a7415630b990d3c89e81cec7c2451ead0fe918f8dbe653af3217869ad4bd",
                "61ddc6f28aacf2534a52a710284143ac94ccb5e16a08a33b53c803fbe9430701", 10,
                "4baada2c3321d35f79d0dc38042ff81619292efbadcc5e22400a58ed0fc13574"),
            new MountainPathScene(1552, "df7e7b278a3572602f04d3cfa0fe53e6fbec715bf33627059a9da3163b5a36ac",
                "acefb7066ad16f579d743861c9dd361992eea1ec3bbf368f2eafb1f023a1e1bd"),
            new MountainPathScene(1553, "a526d893def00c313721afa8ba6721e29a1b8dca5218370bfe7654d866494cd9",
                "c02d73456f5caf60b78be58b8f8c5e3f6cbe6b7a03f80705b3d00ddcafc352fb",
                "01cce61e2ee6ab0507c5d73e172d35b00f5cb13c036dc1bb0698bae172e78d0a", 13,
                "8b7bf43436644089bd2e1499cc5b4295498fb21c9d4056181dee33d0a4d5559f"),
            new MountainPathScene(1554, "e4c6a8e7fd4cc97edf21108597da6ab49916848e580dd29ae37782c6b70e7bc8",
                "49c4b3985ee5f1224b4cd0c87e01501b392e436c16bc5e0b53f2c273ee91a85d"),
            new MountainPathScene(1555, "450fb2ee40ae8e121567ac38f72404d59d0a5c1a1d898131d8a77b31b7f2310c",
                "93fdeddd74995ebea893178cb3f9deb2a047dd45bec7ee20fb16fca503ec2a3d"),
            new MountainPathScene(1556, "0bb6131e787b8daf206d7ee60e91d3d63fac6c3af0de38395bbc2b6b17575da6",
                "717844b052f7006244353ce1f6d787fe048b443d71988693dd2f5c234c27d220"),
            new MountainPathScene(1557, "831e8700ac0d6161e2e2c45c6d97603a979e6b4afbf9e15708a0743bc275b4be",
                "8aac163273b1f668ecfad50855bbe7efa18393e35bb8eb357286e27511c0b3ac",
                "dc56917e511728777b0ab2b89b221281ffafa88ff1c6739239eeb079b1c7aa5a", 7,
                "5c7d0019f200fb58be9d5db045b52d27f5dfd60c0aa8059536eb2ae82a3789ab")
        };

        private const string MountainForkLowerReturn = "32f77d6151e50ef5dbdd52bbda33beb2429aed63d7a820bec10d3cf6c0f9224d";
        private const string MountainForkUpperDetour = "Return to the fork, then take the upper trail back to this ledge.";

        private static readonly ReviewedStoryPrompt[] MountainClimbs =
        {
            MountainClimb(0, 9, "5110b471ead1956d96e31c8559b3fa2ac63e162ea407d9aa9c4076d7f926cdf1",
                58, 106, 107, 108, 109, 127, 128, 129, 130, 131),
            MountainClimb(1, 7, "b777971a454b01ca7e606039490e7b3b72c57942c688643ecaa597f959a00a2f",
                39, 40, 41, 43, 44, 45, 46, 47, 48, 49, 50, 51, 52, 53, 54, 58, 62, 81, 91, 93, 94, 96),
            MountainClimb(1, 8, "7d01fd94cf59abf0af52fecc823db87dc167882a63a250d205878c58b1b2fb18",
                97, 98, 99, 100),
            MountainClimb(3, 6, "75446b4e0d7126a0eee2397c519e708f6fcf26a7ca573a95c50c25f8ebc8dbde",
                65, 66, 67, 88, 89, 90, 91, 94, 95, 102, 104, 105, 106, 109)
        };

        private static ReviewedStoryPrompt MountainClimb(int area, int uid, string script, params int[] support)
        {
            var scene = MountainScenes[area];
            return new ReviewedStoryPrompt
            {
                Map = scene.Map, Uid = uid, Script = script, PlayerUid = scene.PlayerUid, PlayerModel = 98,
                PlayerScript = scene.Player, Mesh = scene.Mesh, Background = scene.Background,
                Support = support, WaitForTouch = true
            };
        }

        private static ReviewedStoryPrompt FindMountainPathClimb(NavigationContext context, EventEngine engine, FieldMap field, Actor player, Quad quad)
        {
            int area = FF9StateSystem.Common.FF9.fldMapNo - 1550;
            if (area != 0 && area != 1 && area != 3) return null;
            foreach (var climb in MountainClimbs)
            {
                if (climb.Map != context.LogicalMapKey || climb.Uid != quad.uid) continue;
                return ReviewedPromptQuad(quad, climb.Uid, climb.Script) &&
                    ReviewedStockEntry(engine.GetObjUID(0), 0, MountainScenes[area].Director) &&
                    ReviewedPromptScene(context, engine, field, player, climb.PlayerUid, climb.PlayerScript, climb.Mesh, climb.Background, climb.PlayerModel)
                    ? climb : null;
            }
            return null;
        }

        private static FieldTargetObservation ReadMountainPathClimb(NavigationContext context, EventEngine engine, FieldMap field,
            Actor player, Quad quad, ref FieldGeometrySnapshot geometry, ref bool geometryRead)
        {
            var climb = FindMountainPathClimb(context, engine, field, player, quad);
            if (climb == null || (!EventCollision.NavigationCanApproachTalkQuad(player, quad) && !IsQueuedStockQuadPush(engine, quad)))
                return null;
            if (!geometryRead)
            {
                geometry = NativeFieldGeometry.Read(context);
                geometryRead = true;
            }
            var mesh = geometry;
            var connected = MountainPathConnected(mesh, context.Position);
            if (connected == null) return null;

            var surface = Surface(mesh, quad);
            float margin = FieldAnalogMovement.ArrivalRadius(mesh.Radius, 1) + 0.5f;
            var approaches = FieldStoryRegionApproaches.Read(true, true, surface.Approaches,
                point => engine.NavigationTalkQuadAt(point.X, point.Z) == quad && engine.NavigationTouchQuadAt(point.X, point.Z) == quad,
                point =>
                {
                    int triangle = mesh.At(point)?.Id ?? -1;
                    return connected.Contains(triangle) && Array.IndexOf(climb.Support, triangle) >= 0 &&
                        FieldRegionApproaches.CanStopInside(surface.Region, point, margin) && StorySurfacePresented(field, point);
                }, surface.Region[0]);
            if (approaches.Length == 0) return null;

            return new FieldTargetObservation
            {
                Id = new TargetIdentity(TargetKind.FieldActor, context.LogicalMapKey, quad.uid),
                NativePresentationIdentity = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(quad),
                Position = approaches[0], Visible = true, HasInteraction = true, ShowsIcon = PresentedStoryPrompt(quad),
                LabelIdentity = ExitLabelSignature(quad), VisibleLabel = FF9StateSystem.Common.FF9.fldMapNo == 1553 ? "Climbing roots" : "Climbing vines",
                InteractionUid = quad.uid, InteractionRegion = surface.Region, ApproachCandidates = approaches, UseApprovedApproaches = true
            };
        }

        // The live triangle identifies the ledge even where two paths overlap in the camera's view.
        private static string _mountainGeometry;
        private static HashSet<int> _mountainComponent;
        private static HashSet<int> MountainPathConnected(FieldGeometrySnapshot geometry, NavigationPoint position)
        {
            var support = geometry?.Find(geometry.ActiveTriangle);
            if (support == null || !geometry.Permitted(support) || !support.Contains(position) || Math.Abs(support.Height(position) - position.Y) > 1f)
                return null;
            if (_mountainGeometry != geometry.Fingerprint || _mountainComponent == null || !_mountainComponent.Contains(support.Id))
            {
                _mountainGeometry = geometry.Fingerprint;
                _mountainComponent = FieldActorApproaches.Connected(geometry);
            }
            return _mountainComponent;
        }

        private static bool IsMountainPathUpperTrail(NavigationContext context, Quad quad)
        {
            return context.LogicalMapKey == MountainScenes[3].Map && quad.uid == 4 &&
                ReviewedStockEntry(quad, 4, "b24fed70437da106bb81f8647be9145f95edd3df86f59aaa5490b070a24f0dc8");
        }

        private static NavigationTarget MountainPathTarget(CatalogResult catalog, NavigationContext context, int uid, int destination = -1)
        {
            return catalog.Targets.FirstOrDefault(target =>
                target.Id.NativeId == uid && target.PhysicalIdentity.MapKey == context.LogicalMapKey && target.PhysicalIdentity.NativeId == uid &&
                target.Generation == context.Generation && target.IsInteractive && target.ApproachCandidates?.Length > 0 &&
                (destination < 0 ? target.InteractionUid == uid :
                    target.NextFields != null && (destination == 9000 ? target.NextFields.Any(field => field >= 9000) :
                        Array.IndexOf(target.NextFields, destination) >= 0)));
        }

        private static bool AppendMountainPathRoute(NavigationContext context, CatalogResult catalog, int uid, string action, int destination = -1)
        {
            int milestone = context.StoryProgress < 6305 ? 6305 : context.StoryProgress < 6310 ? 6310 : 6600;
            var physical = MountainPathTarget(catalog, context, uid, destination);
            if (physical != null)
                catalog.Targets.Add(StoryTargetCatalog.Wrap(context, milestone, physical, action));
            else
                catalog.Targets.Add(StoryTargetCatalog.Information(context, milestone, action, "Wait for the path or interaction prompt to become available."));
            return true;
        }

        // The native collision pass can queue Push one frame before the exit takes
        // control. Its live route must survive that frame, including Object detours.
        private static bool HasQueuedMountainPathExit(NavigationContext context, EventEngine engine, FieldMap field, Actor player, Quad quad)
        {
            if (!context.CanControl || player == null || quad.uid != quad.sid || quad.level != 1) return false;
            int map = FF9StateSystem.Common.FF9.fldMapNo;
            int area = map - 1550;
            if (area < 0 || area >= MountainScenes.Length || context.LogicalMapKey != MountainScenes[area].Map ||
                !ReviewedStockEntry(engine.GetObjUID(0), 0, MountainScenes[area].Director) || CurrentBgiHash(field) != MountainScenes[area].Mesh)
                return false;

            return FieldExitFunctions.Possible(map, quad.sid, Fingerprint(quad.ebData), false).Length != 0 &&
                engine.TreadQuad(player, 2) == quad && EventCollision.NavigationHasTouchFacing(player, quad) &&
                IsQueuedStockQuadPush(engine, quad);
        }

        internal static bool ReviewMountainPathStory(NavigationContext context, CatalogResult catalog)
        {
            int area = FF9StateSystem.Common.FF9.fldMapNo - 1550;
            if (area < 0 || area >= MountainScenes.Length || context.LogicalMapKey != MountainScenes[area].Map ||
                context.StoryProgress < 6300 || context.StoryProgress >= 6600 || !context.CanControl)
                return false;

            var engine = NativeSceneReferences.Read<EventEngine>();
            var field = (engine?.GetControlChar() as Actor)?.fieldMapActorController?.fieldMap;
            var scene = MountainScenes[area];
            if (field == null || !ReviewedStockEntry(engine.GetObjUID(0), 0, scene.Director) || CurrentBgiHash(field) != scene.Mesh)
                return false;

            var connected = MountainPathConnected(ReadGeometryForStory(context), context.Position);
            if (connected == null) return true;

            // Trail Area 2 preserves the entrance height. Its lower path is the one through the gully.
            switch (area)
            {
                case 0:
                    if (connected.Contains(0))
                        return AppendMountainPathRoute(context, catalog, 8, "Take the lower trail to Area 2", 1551);
                    if (connected.Contains(30))
                        return AppendMountainPathRoute(context, catalog, 7, "Take the middle trail to Area 2, then climb down to the lower trail", 1551);
                    return connected.Contains(105) &&
                        AppendMountainPathRoute(context, catalog, 9, "Climb down to the lower trail. Hold Down after grabbing on");
                case 1:
                    if (connected.Contains(0))
                        return AppendMountainPathRoute(context, catalog, 6, "Continue along the lower trail to Area 3", 1552);
                    if (connected.Contains(2))
                        return AppendMountainPathRoute(context, catalog, 8, "Climb down to the lower trail. Hold Down after grabbing on");
                    return connected.Contains(101) &&
                        AppendMountainPathRoute(context, catalog, 5, "Return to Trail Area 1 to climb down to the lower trail", 1550);
                case 2:
                    return AppendMountainPathRoute(context, catalog, 5, "Continue to the moogle clearing", 1553);
                case 3:
                    if (connected.Contains(0))
                        return AppendMountainPathRoute(context, catalog, 6, "Climb the roots to the upper trail. Hold Up after grabbing on");
                    return connected.Contains(92) &&
                        AppendMountainPathRoute(context, catalog, 4, "Follow the upper trail to the ridge", 1554);
                case 4:
                    if (connected.Contains(0))
                        return AppendMountainPathRoute(context, catalog, 1, "Return to the moogle clearing to reach the upper trail", 1553);
                    return connected.Contains(46) &&
                        AppendMountainPathRoute(context, catalog, 3, "Continue along the upper ridge", 1555);
                case 5:
                    return AppendMountainPathRoute(context, catalog, 4, "Take the fork toward Madain Sari", 1556);
                case 6:
                    return AppendMountainPathRoute(context, catalog, 2, "Take the lower trail toward Madain Sari", 1557);
                default:
                    if (connected.Contains(99))
                        return AppendMountainPathRoute(context, catalog, 4, "Return to the fork for the lower path toward Madain Sari", 1556);
                    int exit = MountainPathTarget(catalog, context, 1, 9000) == null ? 2 : 1;
                    return AppendMountainPathRoute(context, catalog, exit, "Leave Mountain Path toward Madain Sari", 9000);
            }
        }

        internal static void ReviewMountainPathExits(NavigationContext context, CatalogResult catalog)
        {
            int area = FF9StateSystem.Common.FF9.fldMapNo - 1550;
            if (area < 0 || area >= MountainScenes.Length || context.LogicalMapKey != MountainScenes[area].Map) return;
            var engine = NativeSceneReferences.Read<EventEngine>();
            if (engine == null || !ReviewedStockEntry(engine.GetObjUID(0), 0, MountainScenes[area].Director)) return;
            switch (area)
            {
                case 0:
                    NameMountainExit(context, catalog, 6, 1551, "Upper trail to Area 2");
                    NameMountainExit(context, catalog, 7, 1551, "Middle trail to Area 2");
                    NameMountainExit(context, catalog, 8, 1551, "Lower trail to Area 2");
                    break;
                case 1:
                    NameMountainExit(context, catalog, 3, 1550, "Lower trail back to Area 1");
                    NameMountainExit(context, catalog, 4, 1550, "Middle trail back to Area 1");
                    NameMountainExit(context, catalog, 5, 1550, "Upper trail back to Area 1");
                    break;
                case 3:
                    NameMountainExit(context, catalog, 4, 1554, "Upper trail to the ridge");
                    NameMountainExit(context, catalog, 5, 1554, "Lower trail from the moogle clearing");
                    break;
                case 4:
                    NameMountainExit(context, catalog, 1, 1553, "Lower trail to the moogle clearing");
                    NameMountainExit(context, catalog, 2, 1553, "Upper trail to the moogle clearing");
                    break;
                case 6:
                    NameMountainExit(context, catalog, 2, 1557, "Lower trail toward Madain Sari");
                    NameMountainExit(context, catalog, 3, 1557, "Upper trail to the ledge");
                    break;
                case 7:
                    NameMountainExit(context, catalog, 3, 1556, "Lower trail back to the fork");
                    NameMountainExit(context, catalog, 4, 1556, "Upper trail back to the fork");
                    break;
            }
        }

        private static void NameMountainExit(NavigationContext context, CatalogResult catalog, int uid, int destination, string name)
        {
            var target = MountainPathTarget(catalog, context, uid, destination);
            if (target != null) target.Label = name;
        }
    }
}
