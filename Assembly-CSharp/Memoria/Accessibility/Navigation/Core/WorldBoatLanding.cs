using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class WorldBoatLanding
    {
        internal const int VillageShore = 68;
        internal const int PalaceShore = 69;
        internal const int PalaceSearchArea = 70;
        internal const int BoatTerrain = 53;
        private const float ArrivalArea = 2f;
        private const int BeachIdStart = 128;
        private const int FirstVoyage = 9400;
        private const int PalaceBriefing = 9450;
        // Open ground east of the two native sand pit trigger cells.
        internal static readonly NavigationPoint PalaceSearchPoint = new NavigationPoint(1256f, 2.734375f, -270f);

        internal sealed class Site
        {
            internal readonly int Id, Region, FirstProgress;
            internal readonly NavigationPoint Point;
            internal readonly string Label;

            internal Site(int id, int region, int firstProgress, NavigationPoint point, string label)
            {
                Id = id;
                Region = region;
                FirstProgress = firstProgress;
                Point = point;
                Label = label;
            }

            internal Site(int region, int x, int z)
                : this(BeachIdStart + region, region, FirstVoyage, new NavigationPoint(x / 256f, 0, z / 256f), null)
            {
            }
        }

        // The stock world mesh supplies a sailing approach to each beach region.
        // These are native fixed-point water coordinates with a verified foot landing.
        // The Black Mage Village landing is the named approach to beach region 29.
        internal static readonly Site[] Sites =
        {
            new Site(VillageShore, 29, FirstVoyage, new NavigationPoint(955.054932f, 0, -307.120911f), "Black Mage Village Shore"),
            new Site(PalaceShore, 37, PalaceBriefing, new NavigationPoint(1288.304810f, 0, -309.229248f), "Desert Palace Shore"),
            new Site(4, 228379, -252314),
            new Site(5, 262246, -262451),
            new Site(13, 213811, -181393),
            new Site(16, 278938, -255273),
            new Site(17, 325822, -267009),
            new Site(18, 303646, -258270),
            new Site(19, 281617, -270000),
            new Site(25, 291463, -166390),
            new Site(30, 272400, -91658),
            new Site(31, 260919, -118644),
            new Site(33, 222014, -51713),
            new Site(37, 333791, -102604),
            new Site(38, 285447, -57577),
            new Site(46, 55603, -205210),
            new Site(47, 82022, -227696),
            new Site(49, 158766, -292858),
            new Site(50, 125747, -288699),
            new Site(51, 131045, -51920),
            new Site(52, 116326, -61703),
            new Site(58, 253637, -22789)
        };

        internal static int Destination(int progress)
        {
            if (progress >= FirstVoyage && progress < PalaceBriefing)
                return VillageShore;
            if (progress >= PalaceBriefing && progress < 9510)
                return PalaceShore;
            return -1;
        }

        internal static Site Find(int id)
        {
            foreach (var site in Sites)
                if (site.Id == id)
                    return site;
            return null;
        }

        internal static bool IsLanding(int id) => Find(id) != null;

        internal static NavigationPoint LandingPoint(int id) => Find(id)?.Point ?? default;

        internal static bool IsNearBeach(NavigationPoint current, int id)
        {
            var site = Find(id);
            return site != null && WorldCoordinates.Distance(current, site.Point) <= ArrivalArea;
        }

        internal static bool IsNearPalaceShore(NavigationPoint position)
        {
            // Keep the embarked objective from sending a player back to the
            // ship immediately after landing, before the pits come into view.
            return WorldCoordinates.Distance(position, LandingPoint(PalaceShore)) <= 130f;
        }

        internal static bool TryGetOff(WorldGeometrySnapshot geometry, NavigationPoint position, int terrain,
            float heading, int boatRadius, uint walkingHigh, uint walkingLow, uint groundHigh, uint groundLow, out NavigationPoint ashore)
        {
            ashore = default;
            if (geometry == null || !geometry.Complete || geometry.Rules == null || WorldTerrainRules.Topography(terrain) != BoatTerrain)
                return false;

            // World03/09 Confirm reads WPRM 28. Its native search sweeps both
            // directions from starboard, checking eight foot positions per angle.
            var cache = new PrivateWorldCache(geometry.NativeCache);
            var belowBoat = geometry.Probe(position, terrain, cache);
            if (belowBoat == null || WorldTerrainRules.Topography(belowBoat.TerrainId) != BoatTerrain)
                return false;
            for (int sweep = 0; sweep < 8; sweep++)
            {
                int choices = sweep == 0 ? 1 : 2;
                for (int side = 0; side < choices; side++)
                {
                    double angle = (heading + 90 + sweep * (side == 0 ? 22.5 : -22.5)) * Math.PI / 180;
                    float directionX = (float)Math.Sin(angle), directionZ = (float)Math.Cos(angle);
                    WorldSurface hit = null;
                    NavigationPoint point = default;
                    for (int step = 1; step <= 8; step++)
                    {
                        float distance = (boatRadius * step / 4) / 256f;
                        point = WorldCoordinates.Canonical(new NavigationPoint(position.X + directionX * distance,
                            position.Y, position.Z + directionZ * distance));
                        hit = geometry.ProbeFromSky(point, terrain, cache);
                        if (hit == null || !WorldTerrainRules.InMask(walkingHigh, walkingLow, hit.TerrainId))
                        {
                            hit = null;
                            break;
                        }
                    }
                    if (hit != null && !WorldTerrainRules.InMask(groundHigh, groundLow, hit.TerrainId) && hit.TryHeight(point, out var height))
                    {
                        ashore = new NavigationPoint(point.X, height, point.Z);
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
