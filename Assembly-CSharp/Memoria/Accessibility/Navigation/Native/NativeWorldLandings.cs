using System;
using System.Collections.Generic;
using UnityEngine;

namespace Memoria.Accessibility.Navigation
{
    internal static class NativeWorldLandings
    {
        internal const string DisembarkNotice = "Ready to disembark. Press Cancel.";
        private const string World03BoatInput = "e85c8f8310dc248763ab5c96163276c0a3c1a55537e39ee675b6191c8549162f";
        private const string World09BoatInput = "75178a6849056d0649124285a6df16758c10325e298959f66091c2a1bf54e530";
        private const string World03Director = "91abd486d74b76ce2a5aac1a1651da85175c344a761a4ef08a70bbfef0d2f952";
        private const string World09Director = "a98a4cfab5d909a9a048809d2d2a21de1d86de1eae6d36acbd4dfae946fcd747";
        internal static void Append(List<WorldTargetObservation> result, NavigationContext context, EventEngine engine, WorldGeometrySnapshot geometry)
        {
            int id = WorldBoatLanding.Destination(context.StoryProgress);
            if (id < 0 || ff9.world == null || geometry?.Complete != true || geometry.Rules == null || !HasStockDirector(engine))
                return;

            if (id == WorldBoatLanding.PalaceShore && context.Transport.Kind == TransportKind.Foot)
            {
                AppendPalaceSearchArea(result, context, geometry);
                return;
            }
            if (!IsBlueNarciss(context, engine, geometry))
                return;

            // At these counters the story has named the next destination.
            // The route uses its coast, which is already visible on the full map.
            var point = WorldBoatLanding.LandingPoint(id);
            var shore = geometry.Probe(point, geometry.Rules.CurrentTerrainId, null);
            if (shore == null || WorldTerrainRules.Topography(shore.TerrainId) != WorldBoatLanding.BoatTerrain)
                return;

            result.Add(new WorldTargetObservation
            {
                Id = new TargetIdentity(TargetKind.WorldLocation, context.LogicalMapKey, id),
                Label = id == WorldBoatLanding.VillageShore ? "Black Mage Village Shore" : "Desert Palace Shore",
                Position = point, Available = true, Observed = true
            });
        }

        private static void AppendPalaceSearchArea(List<WorldTargetObservation> result, NavigationContext context, WorldGeometrySnapshot geometry)
        {
            if (geometry.Rules.ControlMode != 0 || !NativeWorldLandmarks.SandPitsEnabled())
                return;

            var point = WorldBoatLanding.PalaceSearchPoint;
            var floor = geometry.Probe(point, geometry.Rules.CurrentTerrainId, null);
            if (floor == null || floor.BlockId != 115 || floor.TerrainId != 0x2744 ||
                !WorldTerrainRules.CanTraverse(geometry.Rules, floor, floor))
                return;
            result.Add(new WorldTargetObservation
            {
                Id = new TargetIdentity(TargetKind.WorldLocation, context.LogicalMapKey, WorldBoatLanding.PalaceSearchArea),
                Label = "Desert Palace sand pit search area", Position = point, Available = true, Observed = true,
                Availability = "Approach the desert. Turn the world camera with the shoulder controls to bring the sand pits into view."
            });
        }

        internal static bool? ArrivalReady(NavigationContext context, NavigationTarget target, WorldGeometrySnapshot geometry)
        {
            var physical = target.PhysicalIdentity;
            int id = physical.NativeId;
            if (physical.Kind != TargetKind.WorldLocation || !WorldBoatLanding.IsLanding(id))
                return null;
            if (WorldBoatLanding.Destination(context.StoryProgress) != id || !WorldBoatLanding.IsNearBeach(context.Position, id) ||
                WorldTerrainRules.Topography(geometry?.Rules?.CurrentTerrainId ?? -1) != WorldBoatLanding.BoatTerrain)
                return false;

            var engine = UnityEngine.Object.FindObjectOfType<EventEngine>();
            if (!context.CanControl || !WorldViewActive || ff9.w_framePhase != 2 || !IsBlueNarciss(context, engine, geometry))
                return false;
            var global = FF9StateSystem.EventState.gEventGlobal;
            if (global == null || global.Length <= 190 || global[190] != 7)
                return false;
            var map = engine.GetMapVar();
            if (map == null || map.Length <= 37 || map[35] != 0 || map[37] != 0)
                return false;

            var controls = ff9.w_moveCHRControl;
            if (controls == null || controls.Length <= 7)
                return false;
            var foot = controls[0];
            var boat = controls[7];
            if (foot?.limit == null || foot.limit.Length != 2 || foot.flg_gake != 0 || boat == null || boat.radius <= 0)
                return false;
            return WorldBoatLanding.TryGetOff(geometry, context.Position, geometry.Rules.CurrentTerrainId, ff9.w_moveCHRControl_RotTrue,
                boat.radius, foot.limit[0], foot.limit[1], ff9.w_movementGroundStatus[0], ff9.w_movementGroundStatus[1]);
        }

        private static bool WorldViewActive => ff9.w_blockReady && ff9.w_frameEventEnable && ff9.w_naviMode != 2;

        internal static NavigationPoint ReadNavigationPosition(EventEngine engine, Actor actor)
        {
            // Render interpolation can cross narrow forbidden terrain between
            // native movement ticks. The event actor retains the committed pose.
            if (actor.index == 8 && actor.pos != null && actor.pos.Length >= 3 && HasStockBoatInput(engine))
                return new NavigationPoint(actor.pos[0] / 256f, actor.pos[1] / 256f, actor.pos[2] / 256f);

            var point = actor.wmActor.RealPosition;
            return new NavigationPoint(point.x, point.y, point.z);
        }

        internal static bool HasLinkedHarborCells(EventEngine engine)
        {
            return HasStockBoatInput(engine) && HasStockDirector(engine);
        }

        private static bool HasStockDirector(EventEngine engine)
        {
            if (engine == null || engine.gMode != 3 || ff9.w_frameDisc != 1)
                return false;
            int worldMap = FF9StateSystem.Common.FF9.wldMapNo;
            string expected = worldMap == 9003 ? World03Director : worldMap == 9009 ? World09Director : null;
            return expected != null && ScriptMatches(engine, 0, expected);
        }

        private static bool IsBlueNarciss(NavigationContext context, EventEngine engine, WorldGeometrySnapshot geometry)
        {
            return context.Transport.Kind == TransportKind.Boat && context.Transport.NativeStatus == 8 &&
                geometry != null && geometry.Complete && geometry.Rules != null && geometry.Rules.ControlMode == 7 &&
                geometry.Rules.ControlType == 2 && HasStockBoatInput(engine);
        }

        private static bool HasStockBoatInput(EventEngine engine)
        {
            if (ff9.w_moveCHRControl_No != 7 || ff9.w_frameDisc != 1 || ff9.w_moveActorPtr == null || engine == null || engine.gMode != 3)
                return false;
            int worldMap = FF9StateSystem.Common.FF9.wldMapNo;
            string expected = worldMap == 9003 ? World03BoatInput : worldMap == 9009 ? World09BoatInput : null;
            return expected != null && ScriptMatches(engine, 3, expected);
        }

        private static bool ScriptMatches(EventEngine engine, int uid, string hash)
        {
            var script = engine.FindObjByUID(uid);
            return script != null && script.sid == uid && script.ebData != null && NativeFieldTargets.Fingerprint(script.ebData) == hash;
        }
    }
}
