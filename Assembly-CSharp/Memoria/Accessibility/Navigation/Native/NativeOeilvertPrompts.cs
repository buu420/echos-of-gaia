using System;

namespace Memoria.Accessibility.Navigation
{
    public static partial class NativeFieldTargets
    {
        private const string OeilvertLights = "field:2254:FBG_N39_UUVL_MAP667_UV_DP2_0";
        private const string OeilvertLift = "field:2255:FBG_N39_UUVL_MAP670_UV_ELV_0";
        private const string OeilvertBridge = "field:2257:FBG_N39_UUVL_MAP668A_UV_VSL_1";
        private const string OeilvertPedestal = "field:2260:FBG_N39_UUVL_MAP672_UV_FDP_0";
        private const string OeilvertBridgePlayer = "fb554638d3dcdfd74c89cdb27c6f0e32f6ed4c405da35cd1f8c2d72389dfcef9";
        private const string OeilvertBridgeMesh = "6a57be8af1bd7704c0025c9e5f34b3ed9370cfe0d67ec1c7901f9222b6e84cc3";
        private const string OeilvertBridgeArt = "edcedf47d9b2c9b3fabd059911f8adcc72c0bd1b3b61e7a76514a01f394de057";

        private sealed class OeilvertPrompt
        {
            internal readonly int Uid;
            internal readonly string Hash, Label;

            internal OeilvertPrompt(int uid, string hash, string label)
            {
                Uid = uid;
                Hash = hash;
                Label = label;
            }
        }

        private static readonly OeilvertPrompt DisplayOrb = new OeilvertPrompt(6, OeilvertOrbScript, "Glowing orb");
        private static readonly OeilvertPrompt LiftControl = new OeilvertPrompt(2,
            "57cc95d80954dee7a1c0629d8365ec2de88797f7a4e406023beb59cd642c386a", "Lift control");
        private static readonly OeilvertPrompt BridgeOrb = new OeilvertPrompt(5,
            "61c19c93bd5f0d03a5be8fa2f296285d40a6bb9a908f910e423829375f95f0df", "Bridge projection orb");
        private static readonly OeilvertPrompt StonePedestal = new OeilvertPrompt(3,
            "bca4a029a235e159c26378f4b7fa8e0a38661627b16e712c49b4315ef9191a6d", "Stone pedestal");
        private static readonly OeilvertPrompt[] DisplayLights =
        {
            new OeilvertPrompt(6, "4495e73fec29b9f1b0a4ba0c1994b1641d9eb3a64825cad56c7b9c544f76fab6", "Upper-left light"),
            new OeilvertPrompt(3, "9f896847fc9df673c64eda1ede13b736514e3cefe42c52b791cfede38b63cdfe", "Upper-right light"),
            new OeilvertPrompt(9, "19b1f3e56a71677210a2b287e822f5b5bf3db902dafe2a26121d8a20fac71442", "Lower-right light"),
            new OeilvertPrompt(12, "9c24fa062f5ca6369d0ba13b1cce5e9f4b6cb2c149d54934a2ad106cfef62fdf", "Lower-left light")
        };

        private static OeilvertPrompt FindOeilvertPrompt(NavigationContext context, EventEngine engine, FieldMap field, Actor player, Quad quad)
        {
            if (quad == null || context.StoryProgress < OrbBefore || context.StoryProgress >= 9790) return null;
            OeilvertPrompt prompt;
            switch (context.LogicalMapKey)
            {
                case OeilvertDisplay:
                    prompt = DisplayOrb;
                    if (quad.uid != prompt.Uid || !IsOeilvertDisplayScene(context, engine, field, player)) return null;
                    break;
                case OeilvertLights:
                    prompt = Array.Find(DisplayLights, light => light.Uid == quad.uid);
                    if (prompt == null || !ReviewedPromptScene(context, engine, field, player, 17,
                        "9567ec1d1c855314f52ef1049d41cb242bba883473a97cfdb5ab7cc28f4423b9",
                        "2222528e49c9371a2b2e4f3eed25bfd1a7abefbbf3d671490cbe713e884b901d",
                        "a4f6d566588273aa4ba32d6302ed0ae83d66c29fc943eb41e75d935f0b9e27cd", 98)) return null;
                    break;
                case OeilvertBridge:
                    prompt = BridgeOrb;
                    if (quad.uid != prompt.Uid || !IsOeilvertBridgeScene(context, engine, field, player)) return null;
                    break;
                case OeilvertLift:
                    prompt = LiftControl;
                    if (quad.uid != prompt.Uid || !ReviewedPromptScene(context, engine, field, player, 3,
                        "6bce6cb94f6ce0f7d453eceef8c7f0fffcda522345b7bc3e24f067725a5033f0",
                        "3d8954116d6055762c3c08ef2e5db4ae8f19cd3244e12df46fc352e5526c4ad6",
                        "664ca8c9292cf0cb1dc3fcede40b560a733a71f7ce43079ca7cfc8dce9c758b9", 98)) return null;
                    break;
                case OeilvertPedestal:
                    prompt = StonePedestal;
                    if (quad.uid != prompt.Uid || !ReviewedPromptScene(context, engine, field, player, 4,
                        "641d729a8c31fd43a3cd839f1cf25094678eca1a61435c9e86a397c4d3bc1015",
                        "03429e654f993f7af7737d3045642d5ee80bceb969760f325f6d5dcb9812b38d",
                        "1cb1c5d9375df38f1103e0b7b8090eb2b7bb3c6785f6b04c5662ee958d58799f", 98)) return null;
                    break;
                default: return null;
            }

            if (!ReviewedPromptQuad(quad, prompt.Uid, prompt.Hash)) return null;
            var state = new ScriptSnapshot(FF9StateSystem.EventState.gEventGlobal, engine.GetMapVar(),
                ScriptSnapshot.InstanceBytes(quad.buffer, quad.vofs));
            return FieldInteractionGuard.Evaluate(Decode(engine, quad, EventEngine.tagPush), state, _exitPromptOpcodes, true) ==
                FieldInteractionState.Available ? prompt : null;
        }

        private static bool IsOeilvertBridgeScene(NavigationContext context, EventEngine engine, FieldMap field, Actor player) =>
            ReviewedPromptScene(context, engine, field, player, 6, OeilvertBridgePlayer, OeilvertBridgeMesh, OeilvertBridgeArt, 98);

        private static FieldTargetObservation ReadOeilvertObject(NavigationContext context, EventEngine engine, FieldMap field, Actor player,
            Quad quad, ref FieldGeometrySnapshot geometry, ref bool geometryRead)
        {
            var prompt = FindOeilvertPrompt(context, engine, field, player, quad);
            if (prompt == null || !EventCollision.NavigationCanApproachTalkQuad(player, quad) && !IsQueuedStockQuadPush(engine, quad))
                return null;
            if (!geometryRead) { geometry = NativeFieldGeometry.Read(context); geometryRead = true; }
            if (geometry == null) return null;

            var surface = Surface(geometry, quad);
            float margin = FieldAnalogMovement.ArrivalRadius(geometry.Radius, 1) + 0.5f;
            var approaches = FieldStoryRegionApproaches.Read(true, true, surface.Approaches,
                point => engine.NavigationTalkQuadAt(point.X, point.Z) == quad && engine.NavigationTouchQuadAt(point.X, point.Z) == quad,
                point => FieldRegionApproaches.CanStopInside(surface.Region, point, margin) && StorySurfacePresented(field, point),
                surface.Region[0]);
            if (approaches.Length == 0) return null;
            return new FieldTargetObservation
            {
                Id = new TargetIdentity(TargetKind.FieldActor, context.LogicalMapKey, quad.uid),
                NativePresentationIdentity = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(quad),
                LabelIdentity = ExitLabelSignature(quad), Visible = true, VisibleLabel = prompt.Label, Position = approaches[0],
                HasInteraction = true, ShowsIcon = PresentedStoryPrompt(quad), InteractionUid = quad.uid,
                InteractionRegion = surface.Region, ApproachCandidates = approaches, UseApprovedApproaches = true
            };
        }

        internal static InteractionReadiness ReadOeilvertPromptReadiness(NavigationContext context, EventEngine engine, Actor player, Quad quad)
        {
            return FindOeilvertPrompt(context, engine, player.fieldMapActorController.fieldMap, player, quad) == null
                ? null : ReadPresentedStoryPrompt(engine, player, quad, null, waitForTouch: true);
        }
    }
}
