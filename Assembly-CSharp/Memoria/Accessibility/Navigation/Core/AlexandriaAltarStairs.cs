using System;

namespace Memoria.Accessibility.Navigation
{
    internal static class AlexandriaAltarStairs
    {
        private const string Altar = "field:2008:FBG_N02_ALXC_MAP879_AC_STR_0";
        // Entry 4 closes one floor behind Garnet at each of these heights.
        // The fingerprints cover the original walkmesh and its active floors.
        private static readonly int[] FloorCloseHeights = { 750, 1497, 2247 };
        private static readonly string[] AscendingMeshes =
        {
            "EDD527373345CAE9FC6EF6B9C9ACD3E3A9236DAFE3D6B60D9AEF92BFD73ED25C",
            "70DEA9B3C02B021AEA0E53478FE7FA864F1C0FEA25EDBAE0FDE462E816BDBF5B",
            "D21576CF9C8B9C65AB720298C650C187CFB0E8120009868BB505C335AEE71AFD",
            "11CB8F80A6E93F590BDA8975DE76666CD80C717EE674C151798BB02A4F16186C"
        };

        internal static bool FloorClosedDuringAscent(NavigationContext context, NavigationTarget target,
            FieldGeometrySnapshot geometry, string priorFingerprint)
        {
            if (context.LogicalMapKey != Altar || context.StoryProgress != 8340 || context.PlayerIdentity != 9 ||
                geometry == null || geometry.Generation != context.Generation ||
                target?.NextFields == null || target.NextFields.Length != 1 || target.NextFields[0] != 2007 ||
                target.PhysicalIdentity.Kind != TargetKind.FieldExit || target.PhysicalIdentity.MapKey != Altar ||
                target.PhysicalIdentity.NativeId != 6)
                return false;

            int prior = Array.IndexOf(AscendingMeshes, priorFingerprint);
            return prior >= 0 && prior < FloorCloseHeights.Length &&
                geometry.Fingerprint == AscendingMeshes[prior + 1] && context.Position.Y > FloorCloseHeights[prior];
        }
    }
}
