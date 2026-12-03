using System;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const string OeilvertHall = "field:2252:FBG_N39_UUVL_MAP665_UV_PST_0";
        private const string OeilvertDisplay = "field:2253:FBG_N39_UUVL_MAP666_UV_DP1_0";
        private const string OeilvertWalkway = "field:2256:FBG_N39_UUVL_MAP668_UV_VSL_0";
        private const string OeilvertOrbScript = "933dbd5b9e218f827ead126edd4778cc106dec5fd431016598b7e03572bd0c5b";
        private const int OrbBefore = 9705;
        private const int OrbAfter = 9710;

        internal static bool ReviewOeilvertPassages(NavigationContext context, CatalogResult catalog)
        {
            string map = context.LogicalMapKey;
            int story = context.StoryProgress;
            if ((map != OeilvertHall && map != OeilvertDisplay && map != OeilvertWalkway && map != OeilvertBridge) ||
                story < OrbBefore || story >= 9790)
                return false;

            var engine = NativeSceneReferences.Read<EventEngine>();
            var player = engine?.GetControlChar() as Actor;
            var field = player?.fieldMapActorController?.fieldMap;
            if (map == OeilvertWalkway) return ReviewOeilvertWalkway(context, catalog, engine, field, player);
            if (map == OeilvertBridge) return ReviewOeilvertBridge(context, catalog, engine, field, player);
            if (map == OeilvertHall)
            {
                if (!ReviewedPromptScene(context, engine, field, player, 8,
                    "947d93e5fc956e0f396f0f940e85c9ac39277819dddd937daa23be2f12a6c9f0",
                    "51d7f8cccfa4030051b2fff3fc10d9478c7b1f53249cb9d92711c2f46e93139e",
                    "3143d0e451861f7f188326016a41e06500931bd2dd8a2c5111c8d9fe8669c249", 98))
                    return false;
                OeilvertExit(catalog, engine, 3, 2253, "480fcdbf994499edd1d86a2c32a6b57ea9da1340bfbf19530ef521a7571d426", "Lower door to the display room");
                OeilvertExit(catalog, engine, 4, 2253, "286d1b743a352e154d3fc61cc432b0cafe0aa2eb6d0983d2dbbff4df00d3e19d", "Upper door to the orb balcony");
                OeilvertExit(catalog, engine, 5, 2259, "a14a8385aa630f03351fc6f725636defce26530827363f6a450dc19a6135a326", "Door to the star display and save moogle");
                return false;
            }

            if (!IsOeilvertDisplayScene(context, engine, field, player))
                return false;

            // The two hall doors enter different components of the same room.
            // T229 and T203 are the original upper and lower arrival supports.
            var mesh = ReadGeometryForStory(context);
            if (OeilvertStandingTriangle(context, mesh) < 0) return false;
            var connected = FieldActorApproaches.Connected(mesh);
            bool upper = connected.Contains(229), lower = connected.Contains(203);
            if (upper == lower) return false;

            var upperExit = OeilvertExit(catalog, engine, 1, 2252, "62984e46707eee023f0c2755db4e2bf82e2ac309b4b593c8722dbc9dc5021998", "Door to the upper main hall");
            var lowerExit = OeilvertExit(catalog, engine, 2, 2252, "bbb04dae0250afb9ea6be21895799700052a670010a31099648f4d4ea7b07af7", "Door to the lower main hall");
            OeilvertExit(catalog, engine, 3, 2254, "bbdfd2b662a3350403045016dad8deb7c47f3bc82aa1e530e79e3399c5408f00", "Door to the four-light room");
            OeilvertExit(catalog, engine, 4, 2258, "bc5cf3406e2e01c2ce90aad3ad4dcc7b73a5fa196fc53048fe333bbb06f95443", "Door to the chamber of faces");
            OeilvertExit(catalog, engine, 5, 2256, "56bbfd992ed297c47f89b181a291eb3397fdba97a2e6755f1d6331afeb7dbff4", "Door to the bridge walkway");
            if (lower)
            {
                RedirectOeilvertChest(context, catalog, engine, lowerExit, 9, 91, 7492,
                    "23c01c0bc9702abf21502117991e5641f57ee802560561aed74e7012f092ec77", " via the upper hall door");
                if (story >= OrbAfter || !ReviewedStockEntry(engine.GetObjUID(6) as Quad, 6, OeilvertOrbScript))
                    return false;
                RedirectOeilvertObject(context, catalog, lowerExit, 6, " via the upper hall door");
                return OeilvertHandoff(context, catalog, lowerExit, OrbAfter, "Return to the main hall for the upstairs orb");
            }

            RedirectOeilvertChest(context, catalog, engine, upperExit, 10, 702, 7491,
                "6d827c603289d8c4358c23e6a97fecb55a0e418dd03a99211d7b78e7311856b1", " via the lower hall door");
            RedirectOeilvertChest(context, catalog, engine, upperExit, 11, 91, 7490,
                "846716ebe59d11daba5c7306384700bd1f7d5ac06e1196db316d3f3252e62fd0", " via the lower hall door");
            return story >= OrbAfter && OeilvertHandoff(context, catalog, upperExit, 9715,
                story < 9715 ? "Return to the main hall to reach the lower projection" : "Return to the main hall from the orb balcony");
        }

        private static bool ReviewOeilvertWalkway(NavigationContext context, CatalogResult catalog, EventEngine engine, FieldMap field, Actor player)
        {
            if (!ReviewedPromptScene(context, engine, field, player, 9,
                "ff5177bed5be1aac8293f1ba16b6a7d2044fba7a6b00d6719e3331229f3d32d7",
                "4f53b0c076ab07220a7ed98fa9b9018eb3495395d167778be395e41cf8379a34",
                "a8151f1d15af149d7c477c392ee72256c4209b55d440e2a939135ae74cb06dc3", 98)) return false;

            var display = OeilvertExit(catalog, engine, 8, 2253, "c92b78d5e117670374f1660fc8499d0383c31600fd668dd03ff0b55386e46024", "Exit to the first display room");
            var lights = OeilvertExit(catalog, engine, 5, 2254, "70f5dc762eb2bd37b1c16081cf413e07597f283c874def56276c3331650e7287", "Exit to the four-light room");
            var west = OeilvertExit(catalog, engine, 7, 2257, "a0bd30c83d1f67d18a82d252f35fe5f984fa7a8a22588031397cbc874c6fe9ab", "Bridge entrance on the first display side");
            var east = OeilvertExit(catalog, engine, 6, 2257, "965e5e0e52255a4d97c57d016e594a3a0254d95c62d743cdc46fc0b9bf12333e", "Bridge entrance on the four-light side");

            int triangle = OeilvertStandingTriangle(context, ReadGeometryForStory(context));
            // A route across the walkway can cross a native bridge entrance
            // before its destination. These banks exclude their trigger strips.
            bool westBank = triangle == 11 || triangle == 12 || triangle == 14 || triangle >= 54 && triangle <= 78;
            bool eastBank = triangle >= 23 && triangle <= 47;
            if (!westBank && !eastBank)
            {
                catalog.Targets.Add(StoryTargetCatalog.Information(context, context.StoryProgress, "Bridge walkway",
                    "Use a nearby bridge entrance to reach the bridge."));
                return true;
            }

            if (context.StoryProgress >= 9735 && context.StoryProgress < 9740)
                return OeilvertHandoff(context, catalog, westBank ? west : east, 9740, "Enter the bridge to reach the projection orb");
            return OeilvertHandoff(context, catalog, westBank ? display : lights, context.StoryProgress,
                westBank ? "Continue through the first display room" : "Continue through the four-light room");
        }

        private static bool ReviewOeilvertBridge(NavigationContext context, CatalogResult catalog, EventEngine engine, FieldMap field, Actor player)
        {
            if (!IsOeilvertBridgeScene(context, engine, field, player)) return false;
            var display = OeilvertExit(catalog, engine, 4, 2256, "b13a240ad175a7d60d93c86b102859de51515fdd661a6ff284727b52475ccb9a", "Bridge exit toward the first display room");
            var lights = OeilvertExit(catalog, engine, 3, 2256, "710a8dfbffca2ab6f6a45c86f1d7268437a84a23afd40875db41895ad7739b9e", "Bridge exit toward the four-light room");
            int story = context.StoryProgress;
            if (story >= 9735 && story < 9740) return false;
            bool needsLights = story >= 9715 && story < 9735;
            return OeilvertHandoff(context, catalog, needsLights ? lights : display, story,
                needsLights ? "Cross the bridge toward the four-light room" : "Cross the bridge toward the first display room");
        }

        private static int OeilvertStandingTriangle(NavigationContext context, FieldGeometrySnapshot mesh)
        {
            var start = mesh?.Find(mesh.ActiveTriangle);
            return start != null && mesh.Radius == 80 && mesh.Permitted(start) && start.Contains(context.Position) &&
                Math.Abs(start.Height(context.Position) - context.Position.Y) <= 1 ? start.Id : -1;
        }

        private static bool IsOeilvertDisplayScene(NavigationContext context, EventEngine engine, FieldMap field, Actor player) =>
            ReviewedPromptScene(context, engine, field, player, 12,
                "276abba9956bdbe9020f8d9131fb56f69e4cacabea8f373f93d678901d64857a",
                "5fe67368b504fc04c476cd5d5f28db6e8b46c8e5b12274bdf6cf591d6fadd19a",
                "b08b6c62924df943636f3c2ea2c108859a9eddf681d63a692c7e89fa6a299edf", 98);

        private static NavigationTarget OeilvertExit(CatalogResult catalog, EventEngine engine, int uid, int destination, string hash, string label)
        {
            if (!ReviewedStockEntry(engine.GetObjUID(uid) as Quad, uid, hash)) return null;
            foreach (var target in catalog.Targets)
            {
                if (target.PhysicalIdentity.Kind != TargetKind.FieldExit || target.PhysicalIdentity.NativeId != uid ||
                    target.NextFields == null || Array.IndexOf(target.NextFields, destination) < 0 ||
                    !(target.ApproachCandidates?.Length > 0)) continue;
                target.Label = label;
                return target;
            }
            return null;
        }

        private static bool OeilvertHandoff(NavigationContext context, CatalogResult catalog, NavigationTarget exit, int milestone, string label)
        {
            catalog.Targets.Add(exit == null
                ? StoryTargetCatalog.Information(context, milestone, label, "The exit is available when its native passage is presented.")
                : StoryTargetCatalog.Wrap(context, milestone, exit, label));
            return true;
        }

        private static void RedirectOeilvertChest(NavigationContext context, CatalogResult catalog, EventEngine engine,
            NavigationTarget exit, int uid, int model, int collectedFlag, string hash, string suffix)
        {
            var chest = engine.GetObjUID(uid) as Actor;
            if (exit == null || chest?.model != model || !ReviewedStockEntry(chest, uid, hash)) return;
            var globals = FF9StateSystem.EventState.gEventGlobal;
            int flagByte = collectedFlag >> 3, local = 4 * chest.vofs;
            if (globals == null || flagByte >= globals.Length || (globals[flagByte] & (1 << (collectedFlag & 7))) != 0 ||
                chest.buffer == null || local < 0 || local >= chest.buffer.Length || chest.buffer[local] != 1) return;
            RedirectOeilvertObject(context, catalog, exit, uid, suffix);
        }

        private static void RedirectOeilvertObject(NavigationContext context, CatalogResult catalog, NavigationTarget exit, int uid, string suffix)
        {
            if (exit == null) return;
            var original = catalog.Find(new TargetIdentity(TargetKind.FieldActor, context.LogicalMapKey, uid));
            if (original == null || !original.IsInteractive || original.Category != NavigationCategory.Objects ||
                original.Evidence != VisibilityEvidence.RenderedActor && original.Evidence != VisibilityEvidence.NativeInteractionIcon) return;

            var passage = FieldTargetCatalog.Copy(exit);
            passage.Id = original.Id;
            passage.Category = original.Category;
            passage.Label = original.Label + suffix;
            passage.PhysicalId = exit.PhysicalIdentity;
            catalog.Targets[catalog.Targets.IndexOf(original)] = passage;
        }
    }
}
