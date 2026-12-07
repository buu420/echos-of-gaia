using Memoria.ScreenReader;

namespace Memoria.Accessibility.Navigation
{
    internal static class NativeIpsenLadderCue
    {
        private const string Stairwell = "field:2506:FBG_N43_IPSN_MAP745_IP_HL1_0";
        private const string Zidane = "10a4e922fb0b10a9f2f28fb82655f47a60af6914f334acc1bccd9f9501d6296d";
        private const string LadderPrompt = "70378a6a7d9c52915e9f31c46f4510f278f4e9335e052e88174baa51bdcad896";
        private static long _generation;
        private static bool _announced;

        internal static void Tick(NavigationContext context, ScreenReaderManager speech)
        {
            if (_generation != context.Generation)
            {
                _generation = context.Generation;
                _announced = false;
            }
            if (context.LogicalMapKey != Stairwell || context.StoryProgress < 10540 || context.StoryProgress >= 10550)
            {
                _announced = false;
                return;
            }

            var engine = NativeSceneReferences.Read<EventEngine>();
            var map = engine?.GetMapVar();
            if (map == null || map.Length <= 25 || map[24] != 1 || map[25] != 0)
            {
                _announced = false;
                return;
            }

            // This native exclamation opens the get-off choice for the exit landing.
            // The higher prompt on the same ladder opens a different choice.
            if (_announced || !speech.Enabled || !context.CanInspect || context.GateReason != GateReason.NoControl ||
                !EventInput.IsProcessingInput || context.Position.Y < 1750 || context.Position.Y > 2050 ||
                EIcon.SFIconType != BubbleUI.IconType.Exclamation || EIcon.NavigationScriptIconUid != 7 ||
                EIcon.NavigationPresentedUid != 7)
                return;

            var player = engine.GetControlChar() as Actor;
            var prompt = engine.GetObjUID(7);
            if (player == null || player.ebData == null || player.sid != 9 || player.uid != 9 || player.fieldMapActorController?.activeTri != -1 ||
                NativeFieldTargets.Fingerprint(player.ebData) != Zidane || prompt == null || prompt.ebData == null || prompt.sid != 7 ||
                NativeFieldTargets.Fingerprint(prompt.ebData) != LadderPrompt)
                return;

            _announced = speech.TrySpeak("Ladder exit. Press Confirm to get off.", false);
        }
    }
}
