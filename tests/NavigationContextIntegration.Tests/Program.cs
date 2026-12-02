using System;
using System.Linq;
using Memoria.Accessibility.Navigation;

internal static class Program
{
    private static FF9StateSystem state;
    private static EventEngine engine;
    private static UIManager ui;
    private static DialogManager dialogs;
    private static int Main()
    {
        Action[] tests={WalkingWithCandleHintAcceptsAllNavigationKeys,WalkingWithDismissibleHintAcceptsNavigation,
            ChoiceKeepsNavigationBlocked,NativeMovementPermissionsStillGateNavigation,
            TutorialPauseLoadingAndFocusKeepNavigationBlocked,HeldTutorialKeyNeedsReleaseBeforeNavigation,
            WorldHintUsesTheSameNativeControlRule,BattleAndUnknownActorStayBlocked,
            SharedReferencesKeepSameFrameControlChangesLive,DestroyedReferenceIsReplacedWithinTheSameFrame,NewFrameAndGenerationRefreshReferences,
            QuietPresentationTests.ScreenReaderKeepsTitleStableAcrossMapCameraAndMovie,
            QuietPresentationTests.DisabledSpeechPreservesDebugTitleWithoutDuplicateWrites,
            QuietPresentationTests.EnablingSpeechRestoresStableTitleOnce,
            QuietPresentationTests.FailedTitleWriteCanRetry,
            FieldLocationUsesNativeLocalizedName,FieldLocationPreferenceKeepsStatusButDisablesAutomaticSpeech,FieldContextRetainsTheActualMovementInputKind,
            MissingLocationStaysEmptyAndLateTextCanAppear,
            CaptureBudgetTests.MenuDoesNotScanFieldTargets,
            CaptureBudgetTests.MenuDoesNotScanWorldTargetsOrGeometry,
            CaptureBudgetTests.BlockedFramesDoNotEraseLastSeenPeople,
            CaptureBudgetTests.NativeMenuIsDistinctFromLoading,
            DisplayedIdentityTests.OriginalNativeSubjectSurvivesRemovedBubbleTail,
            DisplayedIdentityTests.ReusedUidCannotTakeAnOldSpeaker,
            DisplayedIdentityTests.ChangedModelOrScriptCannotTakeAnOldSpeaker,
            DisplayedIdentityTests.DifferentMapGenerationAndSaveRejectStaleSpeaker,
            DisplayedIdentityTests.PlayerAndUnattributedSubjectsRemainUnassigned,
            ObservedExitTests.ManualTraversalLearnsExactPresentedExit,
            ObservedExitTests.UnknownReusedOrChangedQuadCannotBeLearned,
            ObservedExitTests.OtherActorAndIndirectOwnerCannotClaimPlayerExit,
            ObservedExitTests.UnpresentedAndUnexecutedTriggersRemainUnknown,
            ObservedExitTests.FinishedPushCannotNameALaterJumpByTheSameOwner,
            ObservedExitTests.NestedReturnPreservesTheOriginalPushButAnotherDepthCannotJump,
            ObservedExitTests.IndependentSharedScriptCannotClaimAnActivePlayerPush,
            PrerequisiteTests.NativeFragmentUsesActualUidAndShownIdentity,
            PrerequisiteTests.NativeFossilReadsCurrentFlagsAndActualTriangle,
            PrerequisiteTests.NativeArrivalPlatformReadsGeometryAndKeepsTheHubExit,
            PrerequisiteTests.BlockedPrerequisiteFramesDoNotLoadGeometryOrAssumeCompletion,
            PrerequisiteTests.ModifiedNativeDirectorAndBgiFailClosed,
            OpeningBoothTests.NativeBoothArtProvidesItsCurrentLocalRegionBeforeAnyBubble,
            OpeningBoothTests.NativeBoothRejectsStaleSceneObjectAndPlayerEvidence,
            AreaNameTests.NativeNameCacheSeparatesAreasAndRefreshesAfterLanguageChanges,
            PositionTargetTests.CurrentPositionGoalProvidesAWalkableStoryTarget,
            PositionTargetTests.ManualMovementKeepsTheSameRooftopAnchors,
            PositionTargetTests.CurrentHeightGoalPlansToTheStairSurface,
            PositionTargetTests.LosingOnlyThePlannedEndpointReplacesTheOwnedTarget,
            PositionTargetTests.SatisfiedOrUnpresentedGoalReplacesTheOwnedTargetWithInformation,
            PositionTargetTests.BlockingNativeRegionCannotBecomeARooftopGoal,
            PositionTargetTests.BattleAndNoControlFramesDoNoPositionWork};
        int failed=0;
        foreach(var test in tests)try { Reset();test();Console.WriteLine("PASS "+test.Method.Name); }
        catch(Exception error) { failed++;Console.WriteLine("FAIL "+test.Method.Name+": "+error.Message); }
        Console.WriteLine("NavigationContextIntegration: "+(tests.Length-failed)+" passed, "+failed+" failed");
        return failed==0?0:1;
    }
    private static void Reset()
    {
        UnityEngine.Time.frameCount++;
        state=new FF9StateSystem{mode=1};engine=new EventEngine{Controlled=new Actor(),UserControl=true};
        ui=new UIManager{State=UIManager.UIState.FieldHUD,IsPlayerControlEnable=true};dialogs=new DialogManager();
        UnityEngine.Object.Set(state);UnityEngine.Object.Set(engine);UnityEngine.Object.Set(ui);UnityEngine.Object.Set(dialogs);
        HonoInputManager.Active=true;EventInput.IsMovementControl=true;EventHUD.CurrentHUD=MinigameHUD.None;
        FF9StateSystem.Field.FF9Field.loc.map.nextMode=0;FF9StateSystem.World.FF9World.map.nextMode=0;
        Memoria.Configuration.Accessibility.AnnounceRegionChanges=true;
        Assets.Sources.Scripts.UI.Common.FF9TextTool.Names.Clear();
        FF9StateSystem.Common.FF9.fldMapNo=50;
    }
    private static void SharedReferencesKeepSameFrameControlChangesLive()
    {
        UnityEngine.Object.Lookups.Clear();
        Require(NativeNavigationContext.Read().CanControl,"initial native control unavailable");
        engine.UserControl=false;
        Require(NativeNavigationContext.Read().GateReason==GateReason.NoControl,"same-frame native control change was cached");
        foreach(var type in new[]{typeof(FF9StateSystem),typeof(EventEngine),typeof(UIManager),typeof(DialogManager)})
            Require(UnityEngine.Object.Lookups[type]==1,"native identity lookup repeated within the frame: "+type.Name);
    }
    private static void DestroyedReferenceIsReplacedWithinTheSameFrame()
    {
        Require(NativeNavigationContext.Read().CanControl,"initial native control unavailable");
        var replacement=new EventEngine{Controlled=engine.Controlled,UserControl=false};UnityEngine.Object.Set(replacement);
        Require(engine.Destroyed,"fixture did not destroy the former native engine");
        Require(NativeNavigationContext.Read().GateReason==GateReason.NoControl,"destroyed native identity was reused");
    }
    private static void NewFrameAndGenerationRefreshReferences()
    {
        NativeNavigationContext.Read();
        var replacement=new EventEngine{Controlled=engine.Controlled,UserControl=false};UnityEngine.Object.Set(replacement,false);
        UnityEngine.Time.frameCount++;
        Require(NativeNavigationContext.Read().GateReason==GateReason.NoControl,"new frame retained former native identity");
        UnityEngine.Object.Set(engine,false);NavigationLifecycleBridge.Generation++;
        Require(NativeNavigationContext.Read().CanControl,"new lifecycle generation retained former native identity");
    }
    private static void FieldContextRetainsTheActualMovementInputKind()
    {
        engine.Controlled.fieldMapActorController.NavigationMovementBasis=FieldInputBasis.Stick;
        Require(NativeNavigationContext.Read().FieldInputBasis==FieldInputBasis.Stick,"actual stick input choice was lost at rest");
        engine.Controlled.fieldMapActorController.NavigationMovementBasis=FieldInputBasis.Digital;
        Require(NativeNavigationContext.Read().FieldInputBasis==FieldInputBasis.Digital,"actual digital input choice was replaced");
    }
    private static void FieldLocationUsesNativeLocalizedName()
    {
        FF9StateSystem.Common.FF9.fldMapNo=2950;
        Assets.Sources.Scripts.UI.Common.FF9TextTool.Names[2950]="Forêt des Chocobo[ENDN]";
        var context=NativeNavigationContext.Read();
        Require(context.CurrentLocation=="Forêt des Chocobo" && context.CurrentRegion=="Forêt des Chocobo","field announcement is missing the actual localized location name");
        Require(Assets.Sources.Scripts.UI.Common.FF9TextTool.LastLookup==2950,"location lookup did not use the active field ID");
    }
    private static void FieldLocationPreferenceKeepsStatusButDisablesAutomaticSpeech()
    {
        Assets.Sources.Scripts.UI.Common.FF9TextTool.Names[50]="Cargo Room";
        Memoria.Configuration.Accessibility.AnnounceRegionChanges=false;
        var context=NativeNavigationContext.Read();
        Require(context.CurrentLocation=="Cargo Room" && String.IsNullOrEmpty(context.CurrentRegion),"disabled automatic announcements must retain the readable location for status");
    }
    private static void MissingLocationStaysEmptyAndLateTextCanAppear()
    {
        var context=NativeNavigationContext.Read();
        Require(String.IsNullOrEmpty(context.CurrentLocation) && String.IsNullOrEmpty(context.CurrentRegion),"missing location exposed a fabricated/raw-ID fallback");
        Assets.Sources.Scripts.UI.Common.FF9TextTool.Names[50]="Cargo Room";
        context=NativeNavigationContext.Read();Require(context.CurrentRegion=="Cargo Room","late native location text was permanently lost");
    }
    private static void WalkingWithCandleHintAcceptsAllNavigationKeys()
    {
        dialogs.ActiveDialogList.Add(new Dialog{FlagButtonInh=true});
        var context=NativeNavigationContext.Read();
        Require(context.CanControl && context.CanInspect,"native walking is available, but the visible hint disabled navigation: "+context.GateReason);
        var bindings=NavigationBindings.Parse(null).Bindings;var broker=new NavigationInputBroker(bindings);
        broker.Update(context,new PhysicalInputSnapshot());
        foreach(var binding in bindings.All) {
            var physical=new PhysicalInputSnapshot{Shift=binding.Gesture.StartsWith("Shift+")};physical.KeysHeld.Add(binding.Key);
            Require(broker.Update(context,physical).Contains(binding.Command),"no command for "+binding.Gesture);
            broker.Update(context,new PhysicalInputSnapshot());
        }
    }
    private static void WalkingWithDismissibleHintAcceptsNavigation()
    {
        dialogs.ActiveDialogList.Add(new Dialog{FlagButtonInh=false});
        var context=NativeNavigationContext.Read();
        Require(context.CanControl && context.CanInspect,"a dismissible prompt cannot override the game's walking permissions");
        Require(Press(context,"I").Contains(NavigationCommand.ToggleGuidance),"guidance key suppressed");
        Require(Press(context,"P").Contains(NavigationCommand.ToggleAutomatic),"automatic key suppressed");
    }
    private static void ChoiceKeepsNavigationBlocked()
    {
        dialogs.ActiveDialogList.Add(new Dialog{HasChoices=true,FlagButtonInh=true});
        var context=NativeNavigationContext.Read();
        Require(!context.CanControl && !context.CanInspect && context.GateReason==GateReason.Dialogue,"a choice must keep input ownership");
        Require(Press(context,"P").Length==0,"automatic walking started while choosing");
    }
    private static void NativeMovementPermissionsStillGateNavigation()
    {
        dialogs.ActiveDialogList.Add(new Dialog{FlagButtonInh=true});
        engine.UserControl=false;RequireBlocked("event control");engine.UserControl=true;
        EventInput.IsMovementControl=false;RequireBlocked("movement mask");EventInput.IsMovementControl=true;
        ui.IsPlayerControlEnable=false;RequireBlocked("UI player control");
        dialogs.ActiveDialogList.Clear();RequireBlocked("native control without a dialog");
    }
    private static void TutorialPauseLoadingAndFocusKeepNavigationBlocked()
    {
        dialogs.ActiveDialogList.Add(new Dialog{FlagButtonInh=true});
        ui.State=UIManager.UIState.Tutorial;RequireBlocked("tutorial");ui.State=UIManager.UIState.FieldHUD;
        ui.IsPause=true;RequireBlocked("pause");ui.IsPause=false;
        ui.IsLoading=true;RequireBlocked("loading");ui.IsLoading=false;
        HonoInputManager.Active=false;RequireBlocked("background");
    }
    private static void HeldTutorialKeyNeedsReleaseBeforeNavigation()
    {
        dialogs.ActiveDialogList.Add(new Dialog{FlagButtonInh=true});
        var broker=new NavigationInputBroker(NavigationBindings.Parse(null).Bindings);
        var held=new PhysicalInputSnapshot();held.KeysHeld.Add("P");
        ui.State=UIManager.UIState.Tutorial;Require(!broker.Update(NativeNavigationContext.Read(),held).Contains(NavigationCommand.ToggleAutomatic),"tutorial started walking");
        ui.State=UIManager.UIState.FieldHUD;
        Require(!broker.Update(NativeNavigationContext.Read(),held).Contains(NavigationCommand.ToggleAutomatic),"held tutorial key replayed");
        broker.Update(NativeNavigationContext.Read(),new PhysicalInputSnapshot());
        Require(broker.Update(NativeNavigationContext.Read(),held).Contains(NavigationCommand.ToggleAutomatic),"fresh automatic key failed after tutorial");
    }
    private static void WorldHintUsesTheSameNativeControlRule()
    {
        state.mode=3;ui.State=UIManager.UIState.WorldHUD;
        var actor=engine.Controlled;actor.wmActor=new WMActor{originalActor=actor};ff9.w_moveActorPtr=actor.wmActor;
        dialogs.ActiveDialogList.Add(new Dialog{FlagButtonInh=true});
        Require(NativeNavigationContext.Read().CanControl,"world walking was blocked by a hint");
        ff9.w_naviMode = 2;
        try
        {
            var chart = NativeNavigationContext.Read();
            Require(chart.WorldMapOpen && chart.CanInspect && !chart.CanControl, "The full world map did not preserve inspection without movement");
        }
        finally
        {
            ff9.w_naviMode = 0;
        }
        dialogs.ActiveDialogList.Add(new Dialog{HasChoices=true});RequireBlocked("world choice");
    }
    private static void BattleAndUnknownActorStayBlocked()
    {
        engine.Controlled=null;RequireBlocked("unknown actor");engine.Controlled=new Actor();
        FF9StateSystem.Field.FF9Field.loc.map.nextMode=2;RequireBlocked("pending battle");
        FF9StateSystem.Field.FF9Field.loc.map.nextMode=0;state.mode=2;RequireBlocked("battle");
    }
    private static NavigationCommand[] Press(NavigationContext context,string key)
    {
        var broker=new NavigationInputBroker(NavigationBindings.Parse(null).Bindings);
        broker.Update(context,new PhysicalInputSnapshot());var physical=new PhysicalInputSnapshot();physical.KeysHeld.Add(key);
        return broker.Update(context,physical);
    }
    private static void RequireBlocked(string label)
    {
        var context=NativeNavigationContext.Read();
        Require(!context.CanControl,label+" allowed navigation movement");
        Require(!Press(context,"P").Contains(NavigationCommand.ToggleAutomatic),label+" accepted automatic walking");
    }
    private static void Require(bool condition,string message) { if(!condition)throw new Exception(message); }
}
