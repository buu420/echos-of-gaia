using System;
using System.Linq;

namespace Memoria.Accessibility.Navigation
{
    internal static class NativeRedRoseStory
    {
        private const string DeckMap = "field:1150:FBG_N48_RDRS_MAPV01_RR_DCK_0";
        private const string DeckWalkmesh = "5328626cab0ea0478c4f53d0497eaf5aff764418aeb8524f70032e7ca41f075e";
        private static readonly NavigationPoint ViviPosition = new NavigationPoint(3329, -1489, 3961);
        private static readonly NavigationPoint FreyaPosition = new NavigationPoint(3564, -1489, 4195);
        private static readonly NavigationPoint Approach = new NavigationPoint(3339, -1489, 4123);

        internal static void ReviewApproach(NavigationContext context, CatalogResult catalog)
        {
            if (context == null || catalog == null || !context.CanControl || context.LogicalMapKey != DeckMap ||
                context.PlayerIdentity != 7 || context.StoryProgress < 5020 || context.StoryProgress >= 5030)
                return;

            var viviId = new TargetIdentity(TargetKind.FieldActor, DeckMap, 8);
            if (!catalog.Targets.Any(target => target.Category == NavigationCategory.Story &&
                target.PhysicalIdentity.Equals(viviId) && target.StoryStepMilestone == 5030 && target.IsInteractive))
                return;

            var engine = NativeSceneReferences.Read<EventEngine>();
            var field = NativeSceneReferences.Read<FieldMap>();
            if (engine == null || engine.gMode != 1 || field == null || field.camIdx != 0 || field.curCamIdx != 0 ||
                NativeFieldTargets.CurrentBgiHash(field) != DeckWalkmesh)
                return;

            var map = engine.GetMapVar();
            if (map == null || map.Length <= 24 || map[24] != 10 ||
                !Matches(engine.GetObjUID(8) as Actor, 8, 8, ViviPosition) ||
                !Matches(engine.GetObjUID(11) as Actor, 11, 192, FreyaPosition))
                return;

            var geometry = NativeFieldTargets.ReadGeometryForStory(context);
            var support = geometry?.Find(38);
            if (geometry == null || geometry.Radius != 80 || !geometry.Permitted(support) || !support.Contains(Approach) ||
                Math.Abs(support.Height(Approach) - Approach.Y) > 1 || !geometry.IsSegmentClear(Approach, Approach))
                return;

            // Freya's larger talk radius wins native selection at the ordinary stop
            // between the two actors. This spot reaches Vivi using the native controller.
            foreach (var target in catalog.Targets)
            {
                if (!target.IsInteractive || !target.PhysicalIdentity.Equals(viviId) ||
                    (target.Category != NavigationCategory.Story && target.Category != NavigationCategory.People))
                    continue;
                target.ApproachCandidates = new[] { Approach };
                target.UseApprovedApproaches = true;
            }
        }

        private static bool Matches(Actor actor, int uid, int model, NavigationPoint position)
        {
            return actor != null && actor.uid == uid && actor.sid == uid && actor.model == model &&
                actor.level > 1 && (actor.flags & EventEngine.flagShow) != 0 &&
                (actor.flags & EventEngine.flagTalkInh) == 0 &&
                Math.Abs(actor.pos[0] - position.X) < 1 && Math.Abs(actor.pos[1] - position.Y) < 1 &&
                Math.Abs(actor.pos[2] - position.Z) < 1;
        }
    }
}
