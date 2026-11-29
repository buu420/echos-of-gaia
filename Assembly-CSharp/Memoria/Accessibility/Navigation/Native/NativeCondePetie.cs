using System;
using System.Collections.Generic;
using System.Linq;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const string CondeEntrance = "field:1500:FBG_N28_CDPT_MAP480_CP_ENT_0";
        private const string CondeFirstCorridor = "field:1501:FBG_N28_CDPT_MAP481_CP_GL1_0";
        private const string CondeSecondCorridor = "field:1502:FBG_N28_CDPT_MAP482_CP_GL2_0";
        private const string CondeWeaponShop = CondePetiePassages.WeaponShop;
        private const string CondeShrine = CondePetiePassages.Shrine;
        private const string CondeSteps = "field:1507:FBG_N28_CDPT_MAP487_CP_STP_0";
        private const string CondeInn = "field:1508:FBG_N28_CDPT_MAP488_CP_ROM_0";
        private const string CondeItemShop = "field:1509:FBG_N28_CDPT_MAP489_CP_TOL_0";
        private const int CondeGreeting = 6000;
        private const int CondeFindVivi = 6100;
        private const int CondeFollowVivi = 6110;
        private const int CondeForestClue = 6130;
        private const string CondeVivi = "79d3dca5d108183aaf84b8ebee22483b97a9ea0d2fb993663eba43597abe8f6a";
        private static readonly NavigationPoint[] CondeViviApproaches =
        {
            new NavigationPoint(33, 175, -1942.8f), new NavigationPoint(355.2f, 138.3f, -1942.8f)
        };
        private static readonly NavigationPoint[] CondeMatthewApproach = { new NavigationPoint(643, 0, -425) };

        // The same room name covers two distinct doors. Their native transitions
        // retain different arrivals in the neighbouring corridor.
        internal static string CondeCorridorPassage(NavigationContext context, Quad quad, string hash, int destination)
        {
            if (quad.uid != quad.sid) return null;
            if (context.LogicalMapKey == CondeFirstCorridor && destination == 1502)
            {
                if (quad.uid == 10 && hash == "70d8d50352beef26ce4039beedbeca65e9fc5ea036fc4dd61f680c135d1c7280")
                    return "Conde Petie, Corridor, Area 2 via the lower passage";
                if (quad.uid == 11 && hash == "14575310532d49aea533321c657e4b2fe3fad2607f4decfe95de197497955782")
                    return "Conde Petie, Corridor, Area 2 via the upper passage";
            }
            if (context.LogicalMapKey == CondeSecondCorridor && destination == 1501)
            {
                if (quad.uid == 11 && hash == "63565e69a107be38e84735d88863f3bdb2d5a1c3173ca07976793b01b55397df")
                    return "Conde Petie, Corridor, Area 1 via the lower passage";
                if (quad.uid == 12 && hash == "e00920139aa073ddc71de3966ea5bdc16e352dd4850256aa06865b135ee46f10")
                    return "Conde Petie, Corridor, Area 1 via the upper passage";
            }
            return null;
        }

        internal static bool ReviewCondePetieStory(NavigationContext context, CatalogResult catalog)
        {
            if (context == null || !context.CanControl || !context.Foreground)
                return false;
            int scenario = context.StoryProgress;
            if (scenario != CondeGreeting && scenario != CondeFindVivi && scenario != CondeFollowVivi && scenario != CondeForestClue)
                return false;

            var engine = NativeSceneReferences.Read<EventEngine>();
            if (engine == null || engine.gMode != 1 || !engine.GetUserControl()) return false;
            var player = engine.GetControlChar() as Actor;
            if (player == null || player.uid != context.PlayerIdentity || player.model != 98) return false;

            string map = context.LogicalMapKey;
            bool forest = scenario == CondeForestClue;
            switch (map)
            {
                case CondeEntrance:
                    return forest
                        ? AppendCondeExit(context, catalog, engine, 3, -1, "2d146d8db53cc855be81ba8484655fa234128e9d65af0545fcca7815e57f0a2d",
                            "Leave Conde Petie to look for the Black Mage Village")
                        : AppendCondeExit(context, catalog, engine, 4, 1501, "d5a188f8d128d898a8eac2f4c21bdbc55475bdf60ce0161596f323e8fbedac43",
                            "Enter Conde Petie");
                case CondeFirstCorridor:
                    return forest
                        ? AppendCondeExit(context, catalog, engine, 8, 1500, "10839892fdb465121a14daa199db5e45cc1e6cb288f4e99fa0db7eb1c43c96c9",
                            "Return to the town entrance")
                        : scenario == CondeFindVivi && AppendCondeExit(context, catalog, engine, 9, 1507, "f8bc49970663fe2fc70f7f1315ad7b3b3b0d83f99bf2840ab60937381cb1fe39",
                            "Take the passage to the stairs toward the shrine");
                case CondeSecondCorridor:
                    if (!forest)
                        return AppendCondeExit(context, catalog, engine, 13, 1509, "158fb3493adf30361ecaf76110fc335182d11719c6d7bb84f3188a5e8b1fdcce",
                            "Go to the item shop");
                    return AppendCondeExit(context, catalog, engine, 11, 1501, "63565e69a107be38e84735d88863f3bdb2d5a1c3173ca07976793b01b55397df",
                        "Take the lower passage toward the town entrance");
                case CondeWeaponShop:
                    bool blocked = CondeWatchmenBlockPassage(context, catalog, engine, player);
                    if (blocked && engine.GetObjUID(5) is Actor matthew)
                    {
                        var talk = CondeTalkTarget(catalog, 5);
                        var geometry = ReadGeometryForStory(context);
                        if (talk != null && Math.Abs(talk.Position.X - 850) <= 2 && Math.Abs(talk.Position.Z + 418) <= 2 &&
                            CondePetiePassages.IsStockWeaponShop(context, geometry))
                            ReviewCondeTalkApproaches(engine, player, matthew, talk, geometry, CondeMatthewApproach);
                    }
                    string shop = blocked ? "The watchmen are blocking the passage. Return to the item shop" : "Return to the item shop";
                    return AppendCondeExit(context, catalog, engine, 9, 1509, "a6b5da51c00dbaf609312e758b6fe2280922c5af336e19327fdd5261fefbd223", shop);
                case CondeShrine:
                    if (scenario == CondeFindVivi)
                    {
                        if (!ReviewedStockEntry(engine.GetObjUID(0), 0, CondeShrineDirector) ||
                            !(engine.GetObjUID(15) is Actor vivi) || vivi.model != 8 || !ReviewedStockEntry(vivi, 15, CondeVivi))
                            return false;
                        var talk = CondeTalkTarget(catalog, 15);
                        if (talk != null)
                        {
                            ReviewCondeViviApproaches(context, engine, player, vivi, talk);
                            catalog.Targets.Add(StoryTargetCatalog.Wrap(context, CondeFollowVivi, talk, "Talk to Vivi at the shrine"));
                        }
                        else
                            catalog.Targets.Add(StoryTargetCatalog.Information(context, CondeFollowVivi, "Explore the shrine walkway.",
                                "Follow the walkway around the shrine and use Story again as more of the area comes into view."));
                        return true;
                    }
                    if (scenario == CondeFollowVivi)
                        return AppendCondeExit(context, catalog, engine, 10, 1509, "61b5bd133ceaaa6c56c7d7fff24beb8eb8b87078b320fdbb977a91b7eb080462",
                            "Go downstairs to the item shop after Vivi");
                    return forest && AppendCondeExit(context, catalog, engine, 9, 1507, "9bc547afdee2c7876d0781a524e5491b51e3459c6f2f5650b6c6adbbe0281b91",
                        "Return to the stairs toward the town entrance");
                case CondeSteps:
                    return forest
                        ? AppendCondeExit(context, catalog, engine, 8, 1501, "bfbe2eaa7b66188107a54efda3f30f1116cb75649512ac76a6fa27d9863b925a",
                            "Return to the first corridor toward the town entrance")
                        : AppendCondeExit(context, catalog, engine, 9, 1505, "aa1e410ba33f5335637e48c219f34827b29db56ae1cb7bdec9344d67ccc92e34",
                            "Climb the stairs to the shrine");
                case CondeInn:
                    return AppendCondeStory(context, catalog, CondeInnExit(context, catalog, engine), "Leave the inn for the stairs");
                case CondeItemShop:
                    if (forest)
                        return AppendCondeExit(context, catalog, engine, 7, 1502, "d5f3d86aa8eee20fac3a3c98acec21907a9a11cad1fdad457d68c3fb5a518f68",
                            "Return through the corridor toward the town entrance");
                    return scenario == CondeFindVivi && AppendCondeExit(context, catalog, engine, 6, 1505,
                        "e5543bab01b7c3c1cd818b9bb80e3dd4cfb1a46602c19773a9b93b9a05a31a55", "Go upstairs to the shrine");
                default:
                    return false;
            }
        }

        private static NavigationTarget CondeInnExit(NavigationContext context, CatalogResult catalog, EventEngine engine)
        {
            var front = CondeExit(catalog, engine, 11, 1507, "e74b76220f7d77f4419a063aa3b1e9fd293caa5081042435248a614987b5fb51");
            var back = CondeExit(catalog, engine, 12, 1507, "25003df08b7764e9463b2b51242018c80a21ae07071bfbebf1693394b7d13765");
            if (back != null && (front == null || NavigationPoint.Distance(context.Position, back.Position) < NavigationPoint.Distance(context.Position, front.Position)))
                return back;
            return front;
        }

        private static NavigationTarget CondeExit(CatalogResult catalog, EventEngine engine, int uid, int destination, string hash)
        {
            if (!(engine.GetObjUID(uid) is Quad quad) || !ReviewedStockEntry(quad, uid, hash)) return null;
            return catalog.Targets.FirstOrDefault(target => target.PhysicalIdentity.Kind == TargetKind.FieldExit &&
                target.PhysicalIdentity.NativeId == uid && target.ApproachCandidates?.Length > 0 &&
                target.NextFields != null && Array.Exists(target.NextFields, field => destination >= 0 ? field == destination : field >= 9000));
        }

        private static bool AppendCondeExit(NavigationContext context, CatalogResult catalog, EventEngine engine,
            int uid, int destination, string hash, string instruction)
        {
            return AppendCondeStory(context, catalog, CondeExit(catalog, engine, uid, destination, hash), instruction);
        }

        private static bool AppendCondeStory(NavigationContext context, CatalogResult catalog, NavigationTarget target, string instruction)
        {
            if (target == null) return false;
            int milestone = context.StoryProgress == CondeForestClue ? 6212 : CondeForestClue;
            catalog.Targets.Add(StoryTargetCatalog.Wrap(context, milestone, target, instruction));
            return true;
        }

        private static NavigationTarget CondeTalkTarget(CatalogResult catalog, int uid)
        {
            return catalog.Targets.FirstOrDefault(target => target.PhysicalIdentity.Kind == TargetKind.FieldActor &&
                target.PhysicalIdentity.NativeId == uid && target.IsInteractive && target.InteractionUid < 0);
        }

        private static void ReviewCondeViviApproaches(NavigationContext context, EventEngine engine, Actor player, Actor vivi, NavigationTarget target)
        {
            // On either side of the shrine, the normally closest talk point
            // can land inside a villager's body. Both reviewed points face Vivi
            // from the open side of the native platform.
            if (Math.Abs(target.Position.X - 194) > 1 || Math.Abs(target.Position.Z + 2104) > 1 ||
                Math.Abs(target.Position.Y - 175) > 2 || target.InteractionUid >= 0)
                return;
            var geometry = ReadGeometryForStory(context);
            if (!CondePetiePassages.IsStockShrine(context, geometry)) return;

            ReviewCondeTalkApproaches(engine, player, vivi, target, geometry, CondeViviApproaches);
        }

        private static void ReviewCondeTalkApproaches(EventEngine engine, Actor player, Actor npc, NavigationTarget target,
            FieldGeometrySnapshot geometry, NavigationPoint[] probes)
        {
            var approaches = new List<NavigationPoint>(probes.Length);
            foreach (var probe in probes)
            {
                var support = geometry.At(probe);
                if (support == null) continue;
                var point = new NavigationPoint(probe.X, support.Height(probe), probe.Z);
                if (geometry.IsSegmentClear(point, point) && CondeTalkApproachClear(engine, player, npc, target.Position, point, geometry.Radius))
                    approaches.Add(point);
            }
            if (approaches.Count == 0) return;
            target.ApproachCandidates = approaches.ToArray();
            target.UseApprovedApproaches = true;
        }

        private static bool CondeTalkApproachClear(EventEngine engine, Actor player, Actor npc, NavigationPoint position,
            NavigationPoint approach, float radius)
        {
            float playerBody = Math.Max(radius, 4 * player.collRad);
            float targetBody = playerBody + 4 * npc.collRad;
            float targetTalk = 4 * (player.talkRad + npc.talkRad) + npc.speed + 60;
            float targetDistance = FieldGeometrySnapshot.Horizontal(approach, position);
            if (targetDistance <= targetBody || targetDistance + 4 >= targetTalk) return false;
            float targetScore = targetDistance * targetDistance - targetTalk * targetTalk;
            for (var entry = engine.GetActiveObjList(); entry != null; entry = entry.next)
            {
                var other = entry.obj as Actor;
                if (other == null || other == player || other == npc || other.ebData == null || other.model == UInt16.MaxValue ||
                    (other.flags & EventEngine.flagShow) == 0 || other.pos == null || other.pos.Length < 3 ||
                    Math.Abs(approach.Y - other.pos[1]) >= 400)
                    continue;
                float distance = FieldGeometrySnapshot.Horizontal(approach, new NavigationPoint(other.pos[0], other.pos[1], other.pos[2]));
                if (!((player.flags & 4) != 0 && (other.flags & 2) != 0) && distance < playerBody + 4 * other.collRad + 12)
                    return false;
                if ((other.flags & EventEngine.flagTalkInh) != 0 || engine.GetIP(other.sid, EventEngine.tagTalk, other.ebData) == engine.nil)
                    continue;
                float talk = 4 * (player.talkRad + other.talkRad) + other.speed + 60;
                // The native talk selector compares squared, radius-adjusted
                // distance plus a facing score spanning less than 180 degrees.
                if (distance * distance - talk * talk <= targetScore + 182) return false;
            }
            return true;
        }

        private static bool CondeWatchmenBlockPassage(NavigationContext context, CatalogResult catalog, EventEngine engine, Actor player)
        {
            const string director = "b981f3b734dd8e5c53dba9ee4e126c3281d0c47062a9fc31440150eba6b0409b";
            const string bgi = "2d8c41fec56e59e96c71bbf7652fb91dd7e0cd8fcbc2b66853f9834e4e2674e4";
            const string richard = "ba7d7aea0a58b6be4af33869871939bf35fa46857209e78f05fae439b8fc414e";
            const string matthew = "97e74e8792b377081742596e9f47da7fed062c0dbc879566d4359c75d39bc7ae";
            var field = player.fieldMapActorController?.fieldMap;
            if (field == null || CurrentBgiHash(field) != bgi || !ReviewedStockEntry(engine.GetObjUID(0), 0, director) ||
                !ReviewedStockEntry(engine.GetObjUID(4), 4, richard) || !ReviewedStockEntry(engine.GetObjUID(5), 5, matthew) ||
                engine.GetObjUID(8) != null || !catalog.Targets.Any(target => target.Id.Kind == TargetKind.FieldActor &&
                    (target.Id.NativeId == 4 || target.Id.NativeId == 5) && target.Evidence == VisibilityEvidence.RenderedActor))
                return false;
            // The director disables floor 1 during exploration. It enables it
            // temporarily for a scene while the player has no movement control.
            var geometry = ReadGeometryForStory(context);
            return geometry?.Find(111) is FieldTriangle gate && gate.Floor == 1 && !geometry.Permitted(gate);
        }
    }
}
