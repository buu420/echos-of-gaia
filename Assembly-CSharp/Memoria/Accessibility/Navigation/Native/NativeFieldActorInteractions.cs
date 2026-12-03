using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEngine;
using Memoria.Prime;
using Code = EventEngineUtils.BinaryScript.Entry.Function.Code;
namespace Memoria.Accessibility.Navigation
{
    // Applies the live native interaction gates to an observed field actor, and binds proven
    // region-mediated conversations (FieldInteractionBindings) to their rendered speaker. Reads only:
    // no Request, KeyOn, icon, listener or EBin expression-stack writes. Confirm stays player controlled.
    public static class NativeFieldActorInteractions
    {
        private static long _generation=long.MinValue;
        private static readonly Dictionary<byte[],string> _hashes=new Dictionary<byte[],string>();
        private static readonly Dictionary<byte[],Dictionary<int,List<ScriptInstruction>>> _decoded=new Dictionary<byte[],Dictionary<int,List<ScriptInstruction>>>();
        private static readonly HashSet<string> _logs=new HashSet<string>();
        private static readonly Dictionary<Actor,int> _observedActors=new Dictionary<Actor,int>();
        private static int _snapshotFrame=-1;private static ScriptSnapshot _frameSnapshot;
        private static readonly Dictionary<Obj,Dictionary<int,FieldInteractionState>> _guards=new Dictionary<Obj,Dictionary<int,FieldInteractionState>>();
        private static readonly FieldInteractionOpcodes _opcodes=new FieldInteractionOpcodes{IconOpcode=(int)EBin.event_code_binary.FICON};
        // Called by NativeFieldTargets after its own actor, story and Forest annotation.
        public static void Annotate(NavigationContext context,EventEngine engine,Actor player,Actor actor,FieldMap field,FieldTargetObservation observation)
        {
            try {
                if(context==null || engine==null || actor==null || observation==null || actor.ebData==null || context.LogicalMapKey==null || !context.LogicalMapKey.StartsWith("field:"))return;
                Reset(context);
                if(observation.Visible)_observedActors[actor]=observation.NativePresentationIdentity;
                else if(!observation.OutOfView)_observedActors.Remove(actor);
                // Only this actor's own bubble is presented and no body is drawn (model-less touch props):
                // the game offers something here, and nothing about it is guessed.
                if(!observation.Visible && observation.ShowsIcon && String.IsNullOrEmpty(observation.VisibleLabel))observation.VisibleLabel=FieldBackgroundObjects.PresentedPrompt;
                // A reviewed binding already owns this actor's interaction (Forest Mene).
                if(observation.InteractionUid>=0)return;
                Quad region;FieldInteractionBinding binding;
                if(TryBind(context,engine,player,actor,out region,out binding)) {
                    var polygon=Polygon(region);
                    // An examined prop's Confirm spot is planned inside its region inset by the follower's
                    // arrival radius, so the stop stays inside the native quad. Reviewed counters keep their polygon.
                    var planned=FieldInteractionBindings.RequestedObjectIsPlayer(binding)?
                        FieldInteractionBindings.StoppingRegion(polygon,FieldAnalogMovement.ArrivalRadius(player.fieldMapActorController==null?4:player.fieldMapActorController.radius,1)+.5f):polygon;
                    observation.InteractionUid=region.uid;observation.InteractionRegion=planned;observation.HasInteraction=true;observation.UseViewingPoint=false;
                    observation.ShowsIcon|=observation.Visible && EIcon.NavigationPresentedUid==region.uid && PlayerOnScreen(field,context);
                    // The requested function runs on this actor (its windows open on it): its role heading
                    // may describe the person when the person's own Talk heading gives none.
                    if(observation.IsPerson && NativeFieldTargets.OwnSpeakerLabel(context,engine,actor)==null) {
                        string role=NativeFieldTargets.RequestedSpeakerLabel(context,engine,actor,binding.RequestedTag);
                        if(role!=null)observation.VisibleLabel=FieldSpeakerRoles.Prefer(role,observation.VisibleLabel);
                    }
                    // The region is not listed separately, so its own Story evidence belongs to this person.
                    NativeFieldTargets.AnnotateBoundRegionStory(context,engine,region,observation);
                    Note(context,actor,"bound talk region "+region.uid+" (sid "+region.sid+", "+binding.Evidence+")");
                    return;
                }
                ApplyGates(context,engine,player,actor,observation);
            }catch(Exception exception){if(_logs.Count<64 && _logs.Add("error:"+exception.GetType().Name))Log.Message("[FF9Access] Field interaction state unavailable: {0}",exception.Message);}
        }
        // True when the region's reviewed actor currently owns it, so no second generic object is needed.
        public static bool IsBoundRegion(NavigationContext context,EventEngine engine,Quad quad)
        {
            try {
                if(context==null || engine==null || quad==null || quad.ebData==null || !FieldInteractionBindings.HasField(FF9StateSystem.Common.FF9.fldMapNo))return false;
                Reset(context);
                var binding=FieldInteractionBindings.FindRegion(FF9StateSystem.Common.FF9.fldMapNo,quad.sid,Hash(quad.ebData));
                if(binding==null)return false;
                var actor=engine.GetObjUID(binding.ActorUid) as Actor;Quad bound;FieldInteractionBinding owner;
                return actor!=null && TryBind(context,engine,engine.GetControlChar() as Actor,actor,out bound,out owner) && ReferenceEquals(bound,quad);
            }catch(Exception){return false;}
        }
        // NativeInteractionProbe: the presented target's reviewed talk region.
        public static bool IsBoundPair(NavigationContext context,EventEngine engine,Actor player,Actor actor,Quad region)
        {
            try {Reset(context);Quad bound;FieldInteractionBinding binding;return region!=null && TryBind(context,engine,player,actor,out bound,out binding) && ReferenceEquals(bound,region);}
            catch(Exception){return false;}
        }
        // Readiness at a reviewed counter (for NativeInteractionProbe). The native facing arc of
        // IsQuadTalkable decides only "turn to face"; the first selected Talk region, containment,
        // talk bytes, level and map rule must already hold. Reads only; Confirm stays with the player.
        public static InteractionReadiness ReadBoundReadiness(NavigationContext context,EventEngine engine,Actor player,Actor actor,Quad region)
        {
            try {
                if(!IsBoundPair(context,engine,player,actor,region) || player.fieldMapActorController==null)return null;
                var position=player.fieldMapActorController.curPos;
                bool permitted=region.level>1 && NativeFieldTalkability.IsTalkable(region) && FieldInteractionBindings.QuadTalkPermitted(FF9StateSystem.Common.FF9.fldMapNo,region.sid);
                bool facing=EventCollision.NavigationCanTalkQuad(player,region);
                bool selected=engine.TreadQuad(player,4)==region;
                bool contains=engine.NavigationContainsQuad(region,position.x,position.z);
                bool presented=EIcon.NavigationPresentedUid==region.uid;
                // The region's own bubble guard may test the player's heading (OBJ(250).3). When another
                // heading would show the bubble, only the turn is missing; the shown bubble still confirms.
                // Evaluate alternate headings only at this selected interaction with no current bubble.
                // Distant targets and a currently shown prompt need no hypothetical heading replays.
                if(permitted && selected && contains && !presented) {
                    var gate=FacingGate(engine,region,player);
                    if(gate!=null && !gate.OfferedNow && gate.OfferedByTurning)facing=false;
                }
                var result=FieldInteractionBindings.Readiness(selected,contains,permitted,facing,presented);
                result.Evidence="Reviewed native talking region of this speaker, selected quad, request level and native facing arc; Confirm remains player controlled";
                return result;
            }catch(Exception){return null;}
        }
        // Read-only replay of the region's push handler (the bubble) with the player's current heading,
        // exactly as EBin.getvobj case 3 reads it. Null without a handler; nothing is requested or pressed.
        private static FieldFacingGate FacingGate(EventEngine engine,Quad region,Actor player)
        {
            var code=Decode(engine,region,EventEngine.tagPush);if(code.Count==0)return null;
            int heading=EventEngineUtils.ConvertFloatAngleToFixedPoint(player.rotAngle[1])>>4&255;
            return FieldInteractionGuard.FacingGate(code,FrameSnapshot(engine).WithInstance(ScriptSnapshot.InstanceBytes(region.buffer,region.vofs)),_opcodes,player.uid,heading);
        }
        private static ScriptSnapshot FrameSnapshot(EventEngine engine)
        {
            if(_snapshotFrame!=Time.frameCount){_guards.Clear();_snapshotFrame=Time.frameCount;_frameSnapshot=null;}
            // The evaluator stops before every assignment. Read-only global/map
            // copies can therefore be shared within one observed game frame.
            if(_frameSnapshot==null)_frameSnapshot=new ScriptSnapshot(FF9StateSystem.EventState.gEventGlobal,engine.GetMapVar(),null){UserControl=true};
            return _frameSnapshot;
        }
        // Readiness of a contact prop such as a chest (for NativeInteractionProbe): the actor has a push
        // handler and its Talk channel is closed. CollisionRequest selects it with walkMesh.Collision mode 2
        // (talk collision skips flagTalkInh actors) and its handler shows the bubble for itself (FICON keeps
        // the executing UID) before waiting for Confirm. Only that presented bubble makes it ready.
        // Reads only; nothing is requested or pressed.
        public static InteractionReadiness ReadPushReadiness(NavigationContext context,EventEngine engine,Actor player,Actor npc)
        {
            try {
                if(context==null || engine==null || engine.gMode!=1 || player==null || npc==null || npc.ebData==null || player.fieldMapActorController==null || player.fieldMapActorController.walkMesh==null)return null;
                if(engine.GetIP(npc.sid,EventEngine.tagPush,npc.ebData)==engine.nil)return null;
                // An open Talk channel (as NativeInteractionProbe reads it) keeps the ordinary talk readiness.
                if(engine.GetIP(npc.sid,EventEngine.tagTalk,npc.ebData)!=engine.nil && (npc.flags&EventEngine.flagTalkInh)==0 &&
                    (NativeFieldTalkability.IsTalkable(npc) || NativeFieldTargets.IsReviewedListener(context,engine,npc)))return null;
                float distance;bool selected=ReferenceEquals(player.fieldMapActorController.walkMesh.Collision(player.fieldMapActorController,2,out distance),npc);
                bool presented=EIcon.NavigationPresentedUid==npc.uid;
                bool permitted=EventCollision.NavigationCanPushNpc(npc) &&
                    !((player.flags&FieldInteractionFlags.CollisionInhibitOther)!=0 && (npc.flags&FieldInteractionFlags.CollisionInhibitControl)!=0) &&
                    (npc.level>1 || npc.level==1 && selected && distance<0 && presented &&
                        engine.GetIP(npc.sid,EventEngine.tagTalk,npc.ebData)==engine.nil &&
                        HasQueuedChestOffer(context,engine,npc,Rendered(npc)));
                var result=FieldInteractionRules.PushReadiness(selected,distance<0,permitted,presented);
                result.Evidence="Native push contact selection, request level and the bubble this actor presents; Confirm remains player controlled";
                return result;
            }catch(Exception){return null;}
        }
        private static bool HasQueuedChestOffer(NavigationContext context, EventEngine engine, Actor actor, bool rendered)
        {
            int shownUid = EIcon.NavigationPresentedUid;
            if (!rendered || !context.CanControl || shownUid != actor.uid || actor.level != 1 ||
                FieldVisibleLabels.Read(actor.model) != "Chest") return false;
            int offset = 4 * actor.sofs;
            if (actor.buffer == null || offset > actor.buffer.Length - 8) return false;
            int entry = engine.GetIP(actor.sid, EventEngine.tagPush, actor.ebData);
            var state = new FieldTouchConfirmation {
                CanControl = context.CanControl, Uid = actor.uid, ShownUid = shownUid,
                Level = actor.level, Ip = actor.ip, Depth = actor.sx, Wait = actor.wait,
                OriginalBytes = !actor.isAdditionCommand && ReferenceEquals(actor.currentByte, actor.ebData),
                Running = actor.state == EventEngine.stateRunning,
                SavedIp = BitConverter.ToInt32(actor.buffer, offset),
                SavedStatus = BitConverter.ToInt32(actor.buffer, offset + 4)
            };
            int resumeIp = ChestPushResumeIp(context, actor);
            if (!state.IsQueuedPush(entry, resumeIp)) return false;
            Reset(context);
            var snapshot = FrameSnapshot(engine).WithInstance(ScriptSnapshot.InstanceBytes(actor.buffer, actor.vofs));
            var guard = FieldInteractionGuard.Evaluate(Decode(engine, actor, EventEngine.tagPush), snapshot, _opcodes, true);
            return state.CanConfirmQueuedPush(entry, rendered, guard, resumeIp);
        }

        // Route requests detached native Push colliders only for a selected, stock chest.
        // Visibility admits the chest through the current catalog. Actors in the
        // collision roster contribute only to candidate selection and body clearance.
        internal static FieldChestContact ReadChestContact(NavigationContext context, NavigationTarget target, EventEngine engine)
        {
            if (!context.CanControl || !target.IsInteractive || target.InteractionUid >= 0 || target.UseViewingPoint ||
                target.UseApprovedApproaches || target.ActorInteractionRange.ContactLimit <= 0 ||
                target.PhysicalIdentity.Kind != TargetKind.FieldActor)
                return null;

            if (engine == null || engine.gMode != 1 || !engine.GetUserControl()) return null;
            var player = engine.GetControlChar() as Actor;
            var chest = engine.GetObjUID(target.PhysicalIdentity.NativeId) as Actor;
            var controller = player?.fieldMapActorController;
            if (player == null || player.uid != context.PlayerIdentity || controller?.isPlayer != true || controller.fieldMap == null ||
                !StationaryChest(chest) || !ReferenceEquals(controller.fieldMap, chest.fieldMapActorController.fieldMap) ||
                engine.GetIP(chest.sid, EventEngine.tagTalk, chest.ebData) != engine.nil ||
                !EventCollision.NavigationCanPushNpc(chest) || !Rendered(chest)) return null;

            Reset(context);
            var memory = FrameSnapshot(engine).WithInstance(ScriptSnapshot.InstanceBytes(chest.buffer, chest.vofs));
            if (FieldInteractionGuard.Evaluate(Decode(engine, chest, EventEngine.tagPush), memory, _opcodes, true) != FieldInteractionState.Available)
                return null;

            var colliders = new List<FieldPushCollider>();
            var center = new NavigationPoint(chest.pos[0], chest.pos[1], chest.pos[2]);
            if (!center.IsFinite) return null;
            float playerRadius = 4 * player.collRad;
            float reach = playerRadius + 4 * chest.collRad + chest.speed + 60;
            bool suppressControlCollision = (player.flags & FieldInteractionFlags.CollisionInhibitOther) != 0;
            for (var node = engine.GetActiveObjList(); node != null; node = node.next)
            {
                if (!(node.obj is Actor actor) || actor == player || actor.cid != 4 || actor.ebData == null ||
                    suppressControlCollision && (actor.flags & FieldInteractionFlags.CollisionInhibitControl) != 0 ||
                    engine.GetIP(actor.sid, EventEngine.tagPush, actor.ebData) == engine.nil)
                    continue;
                var position = new NavigationPoint(actor.pos[0], actor.pos[1], actor.pos[2]);
                float body = playerRadius + 4 * actor.collRad;
                float range = body + actor.speed + 60;
                if (!position.IsFinite || Math.Abs(position.Y - center.Y) >= 800 ||
                    FieldGeometrySnapshot.Horizontal(position, center) >= reach + range) continue;
                colliders.Add(new FieldPushCollider(actor.uid, position, range, StationaryChest(actor) ? body : 0));
            }
            return colliders.Exists(actor => actor.Uid == chest.uid) ? new FieldChestContact(chest.uid, colliders.ToArray()) : null;
        }

        private static bool StationaryChest(Actor actor)
        {
            var controller = actor?.fieldMapActorController;
            return controller != null && !controller.hasTarget && (actor.actf & EventEngine.actMove) == 0 &&
                actor.state == EventEngine.stateRunning && actor.ebData != null && !actor.isAdditionCommand &&
                ReferenceEquals(actor.currentByte, actor.ebData) && FieldVisibleLabels.Read(actor.model) == "Chest";
        }

        private static int ChestPushResumeIp(NavigationContext context, Actor actor)
        {
            if (context.LogicalMapKey != MadainSariWalkways.DiningRoom || actor.uid != actor.sid)
                return -1;
            string entry = actor.sid == 26 ? "9692b5bedae9cf7d93eac2d24b08316a472cfad00da836b758ccff1199e34810" :
                actor.sid == 27 ? "fc0cffce81e88b47ae8cbe6de7f991b33fd7635cd2d30ab342bf4578ab2f259a" : null;
            // These stock chests resume their scale loop after the one-frame wait.
            return entry != null && Hash(actor.ebData) == entry ? 125 : -1;
        }

        private static bool TryBind(NavigationContext context,EventEngine engine,Actor player,Actor actor,out Quad region,out FieldInteractionBinding binding)
        {
            region=null;binding=null;int map=FF9StateSystem.Common.FF9.fldMapNo;
            if(context==null || engine==null || player==null || actor==null || actor.ebData==null || engine.gMode!=1 || !FieldInteractionBindings.HasField(map) || !context.LogicalMapKey.StartsWith("field:"+map+":"))return false;
            binding=FieldInteractionBindings.FindActor(map,actor.sid,Hash(actor.ebData),actor.model,actor.uid);
            if(binding==null)return false;
            // REQ 250 runs on whoever is controlled now; a party member without that function makes the
            // native Confirm do nothing, so the prop then stays scenery (exactly what the game offers).
            if(FieldInteractionBindings.RequestedObjectIsPlayer(binding) && (player.ebData==null || engine.GetIP(player.sid,binding.RequestedTag,player.ebData)==engine.nil))return false;
            int observedIdentity;
            // An examined prop's handler requests the controlled player (REQ 250): the player's level gates it.
            var live=new FieldInteractionPresence{ActorRendered=Rendered(actor),ActorLevel=FieldInteractionBindings.RequestedObjectIsPlayer(binding)?player.level:actor.level,
                ActorObserved=_observedActors.TryGetValue(actor,out observedIdentity) && actor.go!=null && observedIdentity==actor.go.GetInstanceID(),
                ActorPosition=actor.fieldMapActorController==null?new NavigationPoint(actor.pos[0],actor.pos[1],actor.pos[2]):Point(actor.fieldMapActorController.curPos)};
            Quad found=null;
            for(var list=engine.GetActiveObjList();list!=null;list=list.next) {
                var quad=list.obj as Quad;
                if(quad==null || quad.cid!=3 || quad.sid!=binding.RegionSid || quad.ebData==null || quad.q==null || quad.n<3 || quad.n>quad.q.Length || Hash(quad.ebData)!=binding.RegionHash)continue;
                live.LiveRegions++;found=quad;
            }
            if(live.LiveRegions==1) {
                // Native Confirm permission of the talk spot itself. The facing arc (IsQuadTalkable) is
                // readiness only: a person across a counter is not dropped while the player looks away.
                live.Region=Polygon(found);live.RegionLevel=found.level;live.RegionTalkable=NativeFieldTalkability.IsTalkable(found);
                live.MapTalkPermitted=FieldInteractionBindings.QuadTalkPermitted(map,found.sid);
            }
            if(!FieldInteractionBindings.Present(binding,live))return false;
            live.RegionGuard=Guard(engine,found,EventEngine.tagTalk);
            if(!FieldInteractionBindings.Present(binding,live))return false;
            region=found;return true;
        }
        private static void ApplyGates(NavigationContext context,EventEngine engine,Actor player,Actor actor,FieldTargetObservation observation)
        {
            var gates=new FieldInteractionGates{
                HasTalkHandler=engine.GetIP(actor.sid,EventEngine.tagTalk,actor.ebData)!=engine.nil,
                HasPushHandler=engine.GetIP(actor.sid,EventEngine.tagPush,actor.ebData)!=engine.nil,
                Level=actor.level,Flags=actor.flags,PlayerFlags=player==null?0:player.flags};
            if(!gates.HasTalkHandler && !gates.HasPushHandler)return;
            if(gates.HasTalkHandler) {
                gates.TalkBytesActive=NativeFieldTalkability.IsTalkable(actor);
                gates.ReviewedListener=!gates.TalkBytesActive && NativeFieldTargets.IsReviewedListener(context,engine,actor);
                gates.MapTalkAllowed=NativeInteractionProbe.NativeTalkGuard(engine,actor);
            }
            if(gates.HasPushHandler) {
                gates.MapPushAllowed=EventCollision.NavigationCanPushNpc(actor);
                gates.QueuedPushOffer=gates.MapPushAllowed && !gates.HasTalkHandler && observation.ShowsIcon &&
                    HasQueuedChestOffer(context,engine,actor,Rendered(actor));
            }
            var talk=FieldInteractionRules.Talk(gates,FieldInteractionState.Unknown);
            if(talk==FieldInteractionState.Unknown && !gates.ReviewedListener)talk=FieldInteractionRules.Talk(gates,Guard(engine,actor,EventEngine.tagTalk));
            var push=FieldInteractionRules.Push(gates,gates.QueuedPushOffer?FieldInteractionState.Available:FieldInteractionState.Unknown);
            if(push==FieldInteractionState.Unknown)push=FieldInteractionRules.Push(gates,Guard(engine,actor,EventEngine.tagPush));
            bool? interactive=FieldInteractionRules.Interactive(talk,push);
            if(!interactive.HasValue)return;
            observation.HasInteraction=interactive.Value;
            if(!interactive.Value) {
                observation.UseViewingPoint=true;
                Note(context,actor,"native interaction unavailable (talk "+talk+", push "+push+", level "+gates.Level+", flags 0x"+gates.Flags.ToString("X2")+")");
            }
        }
        // The detached Confirm guard of a background object region (NativeFieldBackgroundObjects).
        internal static FieldInteractionState QuadTalkGuard(NavigationContext context,EventEngine engine,Quad quad)
        {
            try {Reset(context);return quad==null || quad.ebData==null?FieldInteractionState.Unknown:Guard(engine,quad,EventEngine.tagTalk);}
            catch(Exception){return FieldInteractionState.Unknown;}
        }
        private static FieldInteractionState Guard(EventEngine engine,Obj obj,int tag)
        {
            var frame=FrameSnapshot(engine);
            Dictionary<int,FieldInteractionState> states;FieldInteractionState cached;
            if(!_guards.TryGetValue(obj,out states)){states=new Dictionary<int,FieldInteractionState>();_guards[obj]=states;}
            if(states.TryGetValue(tag,out cached))return cached;
            var code=Decode(engine,obj,tag);if(code.Count==0)return FieldInteractionState.Unknown;
            var snapshot=frame.WithInstance(ScriptSnapshot.InstanceBytes(obj.buffer,obj.vofs));
            cached=FieldInteractionGuard.Evaluate(code,snapshot,_opcodes);states[tag]=cached;return cached;
        }
        private static void Reset(NavigationContext context)
        {
            if(_generation==context.Generation)return;
            _generation=context.Generation;_hashes.Clear();_decoded.Clear();_logs.Clear();_observedActors.Clear();_guards.Clear();_frameSnapshot=null;_snapshotFrame=-1;
        }
        private static bool Rendered(Actor actor)
        {
            if((actor.flags&EventEngine.flagShow)==0 || !actor.isEnableRenderer || actor.go==null || !actor.go.activeInHierarchy)return false;
            foreach(Renderer renderer in actor.go.GetComponentsInChildren<Renderer>())if(renderer.enabled)return true;
            return false;
        }
        private static NavigationPoint[] Polygon(Quad quad)
        {
            var points=new NavigationPoint[quad.n];for(int i=0;i<quad.n;i++)points[i]=Point(quad.q[i].Vector3Val);return points;
        }
        private static bool PlayerOnScreen(FieldMap field,NavigationContext context)
        {
            if(field==null)return false;var camera=field.GetMainCamera();var bg=field.GetCurrentBgCamera();if(camera==null || bg==null)return false;
            Vector3 projected=PSX.CalculateGTE_RTPT(new Vector3(context.Position.X,context.Position.Y,context.Position.Z),Matrix4x4.identity,bg.GetMatrixRT(),bg.GetViewDistance(),field.GetProjectionOffset());
            projected=camera.WorldToScreenPoint(projected);
            return projected.x>=-24 && projected.x<=Screen.width+24 && projected.y>=-24 && projected.y<=Screen.height+24;
        }
        private static void Note(NavigationContext context,Actor actor,string message)
        {
            string key=actor.uid+":"+message;if(_logs.Count>=64 || !_logs.Add(key))return;
            Log.Message("[FF9Access] Field interaction: map={0}; uid={1}; sid={2}; model={3}; {4}",context.LogicalMapKey,actor.uid,actor.sid,actor.model,message);
        }
        // Bounded, cached decoding of one native function (same reader as the event engine).
        private static List<ScriptInstruction> Decode(EventEngine engine,Obj obj,int tag)
        {
            var result=new List<ScriptInstruction>();if(obj==null || obj.ebData==null)return result;
            int start=engine.GetIP(obj.sid,tag,obj.ebData);if(start==engine.nil || start<0)return result;
            Dictionary<int,List<ScriptInstruction>> functions;List<ScriptInstruction> cached;
            if(!_decoded.TryGetValue(obj.ebData,out functions)){functions=new Dictionary<int,List<ScriptInstruction>>();_decoded[obj.ebData]=functions;}
            if(functions.TryGetValue(start,out cached))return cached;
            int end=obj.ebData.Length;int count=obj.ebData.Length>1?obj.ebData[1]:0;
            for(int i=0;i<count;i++){int p=2+4*i;if(p+3>=obj.ebData.Length)break;int offset=2+obj.ebData[p+2]+(obj.ebData[p+3]<<8);if(offset>start && offset<end)end=offset;}
            try {
                uint cursor=(uint)start;
                while(cursor<end && result.Count<1024) {
                    int offset=(int)cursor;var code=new Code(obj.ebData,ref cursor);if(cursor>end){result.Clear();break;}
                    var item=new ScriptInstruction(offset,(int)cursor,code.opcode){Arguments=new int?[code.arguments.Count],ArgumentExpressions=new byte[code.arguments.Count][]};
                    for(int argument=0;argument<code.arguments.Count;argument++) {
                        var constant=code.arguments[argument] as Code.ArgumentConstant;if(constant!=null)item.Arguments[argument]=(int)constant.value;
                        var expression=code.arguments[argument] as Code.ArgumentExpression;
                        if(expression!=null){var bytes=new List<byte>();foreach(var operation in expression.operations){bytes.Add(operation.operation);if(operation.arguments!=null)bytes.AddRange(operation.arguments);}item.ArgumentExpressions[argument]=bytes.ToArray();}
                    }
                    item.Argument=item.Constant(0);item.Expression=item.ArgumentExpression(0);result.Add(item);
                }
            }catch(Exception){result.Clear();}
            functions[start]=result;return result;
        }
        private static string Hash(byte[] bytes)
        {
            string hash;if(_hashes.TryGetValue(bytes,out hash))return hash;
            using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
            _hashes[bytes]=hash;return hash;
        }
        private static NavigationPoint Point(Vector3 value){return new NavigationPoint(value.x,value.y,value.z);}
    }
}
