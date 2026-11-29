using System;
using System.Collections.Generic;
namespace Memoria.Accessibility.Navigation
{
    public enum StoryPrerequisiteKind {FossilJunction,FossilBoarding,Pinnacle,Gulug}
    public sealed class StoryPrerequisiteField
    {
        public int Field,Floor,Ceiling,Milestone,FlowerByte=-1;
        public StoryPrerequisiteKind Kind;public string Director,Bgi;
        public Dictionary<int,string> Entries,Players;
        public int[] Components;public Dictionary<int,int> Fragments;
        public StoryPrerequisiteRoute[] Routes;
    }
    public sealed class StoryPrerequisiteRoute {public int Flags,Component;public string Action;public int[] Sids;}
    public sealed class StoryPrerequisiteObject {public int Sid,Model;public string Hash;}
    public sealed class StoryPrerequisiteEvidence
    {
        public int Field,PlayerSid,ActiveTriangle=-1;public string PlayerHash,DirectorHash,BgiHash;
        public int? FossilVineDismount;
        public Func<int,int?> GlobalByte,MapByte;
        public Func<TargetIdentity,StoryPrerequisiteObject> Object;
        public Func<int,NavigationTarget> PinnacleRoute;
    }
    // Consumes current native state and existing physical targets; never creates a hidden approach.
    public sealed class StoryPrerequisiteCatalog
    {
        private readonly Dictionary<int,StoryPrerequisiteField> _fields=new Dictionary<int,StoryPrerequisiteField>();
        public StoryPrerequisiteCatalog(StoryPrerequisiteField[] fields){foreach(var field in fields)_fields.Add(field.Field,field);}
        public bool HasScope(int field,int progress)
        {StoryPrerequisiteField rule;return _fields.TryGetValue(field,out rule) && progress>=rule.Floor && progress<rule.Ceiling;}
        public StoryPrerequisiteField Field(int field){StoryPrerequisiteField rule;return _fields.TryGetValue(field,out rule)?rule:null;}
        public bool TryAppend(NavigationContext context,CatalogResult catalog,StoryPrerequisiteEvidence evidence)
        {
            if(context==null || catalog==null || evidence==null || !HasScope(evidence.Field,context.StoryProgress))return false;
            var rule=_fields[evidence.Field];string expected;
            if(!context.Foreground || (!context.CanInspect && !context.CanControl) || evidence.DirectorHash!=rule.Director ||
                !rule.Players.TryGetValue(evidence.PlayerSid,out expected) || evidence.PlayerHash!=expected)return Unavailable(context,catalog,rule);
            int flags=0;string action=null,label=null;int[] sids=null;
            if(rule.Kind==StoryPrerequisiteKind.Pinnacle) {
                int? value=Read(evidence.GlobalByte,266);if(!value.HasValue || (value.Value & ~31)!=0)return Unavailable(context,catalog,rule);
                flags=value.Value;if(flags==31 && evidence.PinnacleRoute==null)return false;
                action="fragment";label=flags==31?"Return to Ramuh":"Collect a story fragment";
            }else if(rule.Kind==StoryPrerequisiteKind.Gulug) {
                int? complete=Read(evidence.GlobalByte,407);if(!complete.HasValue)return Unavailable(context,catalog,rule);
                if((complete.Value & 128)!=0)return false;
                int? count=Read(evidence.GlobalByte,401);if(!count.HasValue || count.Value>2)return Unavailable(context,catalog,rule);
                action="lever";sids=new[]{8};label="Use the lever to open the lower route";
            }else {
                int component=-1;
                if(rule.Kind==StoryPrerequisiteKind.FossilJunction) {
                    int? value=Read(evidence.GlobalByte,404);
                    if(!value.HasValue || evidence.BgiHash!=rule.Bgi)return Unavailable(context,catalog,rule);
                    if(rule.Field==1420 && evidence.FossilVineDismount.HasValue) {
                        string help=FossilRooStory.ClimbInstruction(value.Value,evidence.FossilVineDismount.Value);
                        catalog.Targets.Add(Information(context,rule,"Climb the vines",help));
                        return true;
                    }
                    if(evidence.ActiveTriangle<0 || evidence.ActiveTriangle>=rule.Components.Length)return Unavailable(context,catalog,rule);
                    flags=value.Value & 240;component=rule.Components[evidence.ActiveTriangle];
                }else {
                    int? value=Read(evidence.MapByte,rule.FlowerByte),switches=Read(evidence.GlobalByte,404);
                    if(!value.HasValue || !switches.HasValue || evidence.BgiHash!=rule.Bgi || evidence.ActiveTriangle<0 || evidence.ActiveTriangle>=rule.Components.Length)return Unavailable(context,catalog,rule);
                    flags=(switches.Value & 240)|((value.Value & 128)!=0?1:0);component=rule.Components[evidence.ActiveTriangle];
                }
                foreach(var route in rule.Routes)if(route.Flags==flags && route.Component==component){action=route.Action;sids=route.Sids;break;}
                if(action==null)return Unavailable(context,catalog,rule);
                if(FossilRooStory.TryVineTransit(rule.Field,evidence.ActiveTriangle,action,out string vineLabel,out string instruction)) {
                    return AppendVineTransit(context,catalog,evidence,rule,vineLabel,instruction);
                }
                label=FossilRooStory.Label(rule.Field,action,flags);
            }
            var chosen=new List<NavigationTarget>();
            foreach(var target in catalog.Targets) {
                if(target.Category==NavigationCategory.Story || target.Generation!=context.Generation || target.Id.MapKey!=context.LogicalMapKey || !target.IsInteractive || target.ApproachCandidates!=null && target.ApproachCandidates.Length==0)continue;
                var obj=evidence.Object==null?null:evidence.Object(target.PhysicalIdentity);
                if(obj==null || !rule.Entries.TryGetValue(obj.Sid,out expected) || expected!=obj.Hash)continue;
                if(rule.Kind==StoryPrerequisiteKind.Pinnacle) {
                    if(obj.Model!=102 || !IsPinnacleSpeaker(rule,flags,obj.Sid))continue;
                }else if(!Contains(sids,obj.Sid))continue;
                chosen.Add(target);
            }
            if(chosen.Count==0) {
                if(rule.Kind==StoryPrerequisiteKind.Pinnacle) {
                    var next=evidence.PinnacleRoute?.Invoke(flags);
                    if(next!=null) {
                        catalog.Targets.Add(StoryTargetCatalog.Wrap(context,rule.Milestone,next,next.Label));
                        return true;
                    }
                    if(flags==31)return false;
                }
                string help=rule.Kind==StoryPrerequisiteKind.Pinnacle?"Explore the area for the remaining fragments. No verified walking target is currently presented.":"No verified walking target is currently presented. Use the ordinary game interaction; this step may require manual movement.";
                catalog.Targets.Add(Information(context,rule,label,help));return true;
            }
            foreach(var physical in chosen)catalog.Targets.Add(StoryTargetCatalog.Wrap(context,rule.Milestone,physical,
                rule.Kind==StoryPrerequisiteKind.FossilJunction || rule.Kind==StoryPrerequisiteKind.FossilBoarding ||
                flags==31 && rule.Kind==StoryPrerequisiteKind.Pinnacle?label:label+" with "+physical.Label));
            return true;
        }
        internal static bool IsPinnacleSpeaker(StoryPrerequisiteField rule, int flags, int sid)
        {
            if (rule == null || rule.Kind != StoryPrerequisiteKind.Pinnacle || flags < 0 || flags > 31) return false;
            if (flags == 31) return rule.Field == 1254 && sid == 8;
            return rule.Fragments.TryGetValue(sid, out int mask) && (flags & mask) == 0;
        }

        private static bool AppendVineTransit(NavigationContext context,CatalogResult catalog,StoryPrerequisiteEvidence evidence,
            StoryPrerequisiteField rule,string label,string instruction)
        {
            NavigationTarget nearest=null;
            float distance=Single.MaxValue;
            foreach(var target in catalog.Targets) {
                if(target.Category==NavigationCategory.Story || target.Generation!=context.Generation || target.Id.MapKey!=context.LogicalMapKey ||
                    !target.IsInteractive || !target.UseApprovedApproaches || target.ApproachCandidates==null || target.ApproachCandidates.Length==0 ||
                    target.PhysicalIdentity.Kind!=TargetKind.FieldActor || target.PhysicalIdentity.NativeId!=target.InteractionUid)continue;
                var obj=evidence.Object?.Invoke(target.PhysicalIdentity);
                if(obj==null || obj.Sid<14 || obj.Sid>17 || !rule.Entries.TryGetValue(obj.Sid,out string hash) || obj.Hash!=hash)continue;
                float current=NavigationPoint.Distance(context.Position,target.Position);
                if(current>=distance)continue;
                nearest=target;
                distance=current;
            }
            catalog.Targets.Add(nearest==null?Information(context,rule,label,instruction):StoryTargetCatalog.Wrap(context,rule.Milestone,nearest,label));
            return true;
        }

        private static int? Read(Func<int,int?> read,int index){int? value=read==null?null:read(index);return value.HasValue && value.Value>=0 && value.Value<=255?value:null;}
        private static bool Contains(int[] values,int value){if(values!=null)foreach(int item in values)if(item==value)return true;return false;}
        private static bool Unavailable(NavigationContext c,CatalogResult catalog,StoryPrerequisiteField rule)
        {catalog.Diagnostics.Add("Story prerequisite state unverified: field="+rule.Field);catalog.Targets.Add(Information(c,rule,"Continue the current story","Current puzzle state is unavailable. Use the game's shown interactions; no verified walking target is available."));return true;}
        private static NavigationTarget Information(NavigationContext c,StoryPrerequisiteField rule,string label,string help)
        {return new NavigationTarget{Id=new TargetIdentity(TargetKind.Story,c.LogicalMapKey,-200000-rule.Field),Category=NavigationCategory.Story,Generation=c.Generation,Position=c.Position,Label=label,Availability=help,ApproachCandidates=new NavigationPoint[0]};}
    }
}
