"""Offline guide/native census join. Never imported or loaded by the game.

Generate using the retained, independently researched inputs; --check verifies
the public artifact without requiring copyrighted game assets or private paths.
The latter checks consistency and source drift, not a fresh game extraction.
"""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
OUT = Path('docs/accessibility/guide-coverage.json')
BUNDLE = '1404f0244bf069acb0cab059684c9603589ba9ae070222447b644f9150ca9690'
BASELINE = '41f8e68a9f7f182d49ffb5aada52f79d3f71924d'
TOPICS = {
    'tetra-master', 'jump-rope-mini-game', 'mognet', 'friendly160creatures',
    'ragtime-mouse', 'frog-catching', 'chocobo-hot-and-cold', 'morrids-coffees',
    'kupo-nuts', 'stiltzkin-shopping', 'treno-auction-house', 'stellazzio',
    'weapon-shop-monsters', 'conde-petie-colored-stones', 'oglop-trading',
    'hippaul-racing', 'double-or-nothing', 'daguerreo', 'magical-fingertip',
    'nero-brothers', 'the-master-synthesist', 'the-ultimate-monster',
    'storyline-mini-games',
}
SOURCE_FILES = [
    'docs/accessibility/story-navigation.json',
    'docs/accessibility/story-steps.json',
    'docs/accessibility/story-step-coverage.json',
    'docs/accessibility/story-action-chains.json',
    'docs/accessibility/story-palace-actions.json',
    'docs/accessibility/reviewed-background-objects.json',
    'docs/accessibility/field-loop-prompts.json',
    'tools/Export-FF9FieldLoopPrompts.py',
    'docs/accessibility/field-exit-functions.json',
    'docs/accessibility/field-exit-evidence.json',
    'tools/Export-FF9StorySteps.py',
    'tools/story_native_graph.py',
    'tools/story_action_validation.py',
    'tools/story_step_analysis.py',
    'docs/accessibility/story-prerequisites.json',
    'docs/accessibility/reviewed-field-labels.json',
    'docs/accessibility/field-interaction-evidence.json',
    'docs/accessibility/opening-ticket-booth.json',
    'Assembly-CSharp/Global/Quad/Mist/QuadMistAccessibility.cs',
    'Assembly-CSharp/Global/Quad/Mist/Game/QuadMistGame.cs',
    'Assembly-CSharp/Global/Quad/Mist/QuadMistStockDialog.cs',
    'Assembly-CSharp/Global/Quad/Mist/QuadMistUI.cs',
    'Assembly-CSharp/Global/ResultText.cs',
    'Assembly-CSharp/Global/Button/ButtonInputHandler.cs',
    'Assembly-CSharp/Global/Bubble/BubbleUI.cs',
    'Assembly-CSharp/Global/EIcon.cs',
    'Assembly-CSharp/Global/Event/EventCollision.cs',
    'Assembly-CSharp/Global/Event/Engine/EventEngine.cs',
    'Assembly-CSharp/Global/ff9/ff9.cs',
    'Assembly-CSharp/Global/Dialog/Dialog.cs',
    'Assembly-CSharp/Global/Event/Engine/EventEngine.TreadQuad.cs',
    'Assembly-CSharp/Global/ETb/ETb.cs',
    'Assembly-CSharp/Global/Hono/HonoInputManager.cs',
    'Assembly-CSharp/Memoria/Accessibility/AudioDescriptions/Native/NativePromptInputSource.cs',
    'Assembly-CSharp/Memoria/Accessibility/AudioDescriptions/Core/PromptButtonNames.cs',
    'Assembly-CSharp/Memoria/Accessibility/AudioDescriptions/Core/TelescopeViews.cs',
    'Assembly-CSharp/Memoria/Accessibility/AudioDescriptions/Core/ChocographPictureDescriptions.cs',
    'Assembly-CSharp/Memoria/Accessibility/AudioDescriptions/Native/NativeJumpRopeCue.cs',
    'Assembly-CSharp/Memoria/Accessibility/AudioDescriptions/Native/NativeTelescopeCue.cs',
    'Assembly-CSharp/Memoria/Accessibility/AudioDescriptions/Native/NativePandemoniumLightCue.cs',
    'Assembly-CSharp/Memoria/Accessibility/AudioDescriptions/Native/NativeGulugWellRopeCue.cs',
    'Assembly-CSharp/Memoria/Accessibility/AudioDescriptions/Core/BlackjackSpeech.cs',
    'Assembly-CSharp/Global/ChocographUI.cs',
    'Assembly-CSharp/Global/End/Game/EndGame.cs',
    'Assembly-CSharp/Global/End/Game/EndGameHUD.cs',
    'Assembly-CSharp/Global/MainMenuUI.cs',
    'Assembly-CSharp/Global/Hono/HonoFading.cs',
    'Assembly-CSharp/Global/Hono/Tween/HonoTweenPosition.cs',
    'Assembly-CSharp/Global/Field/Map/Actor/FieldMapActorController.cs',
    'tests/FF9Access.Tests/Fixtures/opening-street-scripts.json',
    'tests/FF9Access.Tests/Fixtures/opening-booth-geometry.json',
    'tests/FF9Access.Tests/Fixtures/story-region-surfaces.json',
] + ['Assembly-CSharp/Memoria/Accessibility/Navigation/' + path for path in [
    'Core/StoryPrerequisiteCatalog.cs', 'Core/StoryPrerequisiteData.cs', 'Core/AlexandriaRescueBridge.cs',
    'Native/NativeAlexandriaRescueBridge.cs',
    'Core/OpeningTicketBoothEvidence.cs', 'Core/ExitScriptAnalyzer.cs',
    'Core/FieldPanoramaPresentation.cs', 'Core/NavigationAnnouncements.cs',
    'Core/FieldPanoramaEvidence.cs',
    'Core/DisplayedChoice.cs', 'Core/FieldAreaNames.cs',
    'Core/FieldScenePresentation.cs', 'Core/FieldStoryRegionApproaches.cs',
    'Core/NavigationTargets.cs', 'Core/FieldTargetCatalog.cs', 'Core/FieldTargetApproaches.cs',
    'Core/OpeningRooftopEvidence.cs', 'Core/OpeningPositionApproaches.cs',
    'Core/OpeningCastleStory.cs', 'Core/FieldExitDestinations.cs', 'Core/ScriptStoryAnalyzer.cs',
    'Core/FieldInputOrientation.cs', 'Core/ManualRouteGuidance.cs',
    'Core/GuidanceRouteValidation.cs', 'Core/NavigationModels.cs', 'Core/FieldActorApproaches.cs', 'Core/FieldChestPassages.cs',
    'Core/ExitScriptAnalyzer.cs', 'Core/FieldLoopPrompt.cs', 'Core/FieldRegionApproaches.cs', 'Core/FieldChestContact.cs', 'Core/OwnedFieldPlanner.cs',
    'Core/FrameReference.cs', 'Core/FieldExitNames.cs',
    'Core/RouteGuidanceProgress.cs', 'Core/RouteInstruction.cs',
    'Core/RoutePlan.cs', 'Core/FieldRoutePlanner.cs', 'Core/WorldRoutePlanner.cs',
    'Core/FieldNativeGeometryContract.cs', 'Core/FieldExitDestinations.cs',
    'Core/SummitCableCarAisle.cs', 'Native/NativeSummitStation.cs', 'Native/NativeBurmeciaVault.cs',
    'Core/WorldBoatLanding.cs', 'Core/WorldEntranceScripts.cs', 'Core/WorldGeometry.cs', 'Core/WorldTargetCatalog.cs',
    'Core/WorldReachability.cs', 'Core/WorldTerrainRules.cs',
    'Native/NativeWorldEntrances.cs', 'Native/NativeWorldGeometry.cs', 'Native/NativeWorldLandings.cs',
    'Native/NativeWorldLandmarks.cs', 'Native/NativeWorldTargets.cs', 'Native/NativeWorldMovement.cs',
    'Native/NativeWorldAirship.cs',
    'Native/NativeNavigationContext.cs',
    'Native/NativeSceneReferences.cs', 'Native/NativeDisplayedIdentity.cs',
    'Native/NativeFieldGeometry.cs', 'Native/NativeNavigationInput.cs', 'Core/NavigationInputBroker.cs',
    'Native/NativeFieldAreaNames.cs', 'Native/NativeFieldStoryRegions.cs',
    'Native/NativeFieldExitDestinations.cs',
    'Native/NativeOpeningPositionTargets.cs',
    'Core/StoryTargetCatalog.cs', 'Core/NavigationCoordinator.cs',
    'Core/FieldVisibleLabels.cs', 'Core/FieldTouchConfirmation.cs',
    'Core/NumericInputReader.cs', 'Native/NativeStoryPrerequisites.cs',
    'Native/NativeFieldTouchReadiness.cs', 'Native/NativeNumericDialogs.cs',
    'Native/NativeFieldTargets.cs', 'Native/NativeTrenoLadders.cs', 'Native/NativeReviewedStoryPrompts.cs', 'Native/NativeCleyraTrunkPassages.cs', 'Native/NativeStoryTargets.cs', 'Native/NativeMemoriaOrigin.cs', 'Native/NativeFieldActorInteractions.cs',
    'Native/NativeGroundPickupReadiness.cs', 'Native/NativeFieldChestJumps.cs', 'Native/NativeDaliCrateChest.cs', 'Native/NativeSouthGateChest.cs',
    'Native/NativeOeilvert.cs', 'Native/NativeOeilvertPrompts.cs',
    'Core/PalaceDoorways.cs', 'Native/NativeDesertPalace.cs',
    'Core/PinnacleRocksWalkways.cs', 'Native/NativePinnacleRocks.cs', 'Native/NativeFieldGeometry.cs',
    'Core/CleyraReturnRoutes.cs', 'Native/NativeRedRoseStory.cs',
    'Core/FossilRooStory.cs', 'Core/FossilRooBoardingRoutes.cs', 'Core/FossilRooWalkways.cs', 'Native/NativeFossilRooVines.cs',
    'Native/NativeFieldBackgroundObjects.cs',
    'Core/CondePetiePassages.cs', 'Native/NativeCondePetie.cs',
    'Native/NativeCondePetieWedding.cs', 'Native/NativeMountainPath.cs', 'Core/MountainPathStatues.cs',
    'Native/NativeMountainPathStatues.cs', 'Native/NativeMountainPathChests.cs',
    'Core/BlackMageVillageRoutes.cs', 'Native/NativeBlackMageVillage.cs',
    'Core/BurmeciaStatuePassage.cs', 'Core/FieldGeometry.cs', 'Core/FieldExitInwardApproaches.cs', 'Native/NativeBurmeciaUptown.cs',
    'Core/AlexandriaHallWalkways.cs', 'Core/AlexandriaAltarStairs.cs', 'Native/NativeAlexandriaHallway.cs',
    'Native/NativeLindblumRoyalChamber.cs',
    'Native/NativeInteractionProbe.cs', 'Native/NavigationRuntime.cs', 'Native/NativeFieldMovement.cs', 'Core/OwnedFieldFollower.cs',
    'Native/NavigationLifecycleBridge.cs',
    'Native/NativeOpeningTicketBooth.cs', 'Native/NativeTicketBoothPresentation.cs',
    'Core/StoryStepCatalog.cs', 'Core/FieldSpeakerRoles.cs', 'Core/ArrivalNotice.cs', 'Core/ObservedIdentityStore.cs',
    'Core/StoryPhasePlan.cs', 'Core/FieldExitPaths.cs', 'Core/FieldPhysicalAreas.Generated.cs',
    'Native/NativeStorySteps.cs', 'Native/NativeFieldSpeakers.cs', 'Native/NativeFieldLoopTargets.cs', 'Native/NativeFieldExitRoutes.cs',
]]
PREREQUISITE_CHAPTERS = {
    32: ('oeilvert-orb-balcony-and-bridge', 'Story uses the upper hall door for the color-changing orb and returns through the lower door for the first projection. The four lights follow their native order, and the walkway uses the bridge entrance on the current side. The display-room chests use the door for their floor.'),
    1: ('opening-cross-zone', 'Opening travel uses actual native street exits toward the square. The rendered ticket sign binds its native front hotspot; room104 is the dialogue/completion scene. Unknown routes identify the next area without creating a walking target.'),
    3: ('ice-cavern-ledge-chest', 'The visible ledge chest uses the reachable native jump prompt until the landing enables chest contact.'),
    4: ('dali-crate-chest', 'The storage-room chest follows the two native crate jumps, with the correct facing cue for each ascent. Items offers a reachable search spot for the windmill pickup while the native interaction is available.'),
    14: ('alexandria-rescue-route', 'Story follows the native doors from the grounds to the queen’s room and through the tunnels to the ceremonial chamber. A visible walking step brings the upstairs hallway into view. The rotating bridge uses the current boarding bank and the native jump prompt.'),
    15: ('pinnacle-rocks-routes', 'The current fragment flags choose between rendered trails, native exits, and the apparitions once their interactions are presented. The field map keeps the upper walkway and the lower shelf separate. The ledge chest uses the original jump prompt.'),
    17: ('marsh-and-fossil-route', 'The route through Qu’s Marsh uses the current forward exit until the reed approach. Fossil Roo follows the current switch positions, boarding routes, and reachable ledges. Climbing and dismounting use the original vine prompts and player controls.'),
    18: ('conde-petie-first-visit', 'Story uses the shrine, the item shop, and the forest handoff during the first visit. The upper and lower corridor doors have distinct labels. The watchmen announcement follows the visible guards and the closed native passage.'),
    19: ('black-mage-village-first-visit', 'Story and exits can lead to the item shop’s walk-through passage from the Alley side before the Inn. The original door uses its required facing. Visiting the Inn follows the current speaker and native Rest choice.'),
    20: ('conde-petie-mountain-path', 'Story leads from the Shrine to the high priest by the inn stairs. On Mountain Path, the current ledge determines the next trail or climb. Visible chests and statues use the reachable trail or the original interaction on their ledge.'),
    33: ('palace-lamps', 'Story follows the lower balcony to the Library and uses the current candle states to reopen the middle shelf passage when needed. It routes through the Stairwell between the two Shadow Chamber banks, then distinguishes the final candelabrum landing from the altar. Walk-out choices use their native trigger heights and the current walkmesh. The Cid cue reads the native timing state.'),
    34: ('gulug-lever', 'The presented lever remains the objective until the native completion flag changes. Pull direction and Confirm stay under player control.'),
    42: ('crystal-world-approach', 'At the end of Crystal World, Story follows the visible trail into the original walk-in scene trigger. The gate interaction remains a separate step after that scene.'),
}
SHA = re.compile(r'^[a-f0-9]{64}$')


def load(path):
    return json.loads(Path(path).read_text(encoding='utf-8-sig'))


def digest(path):
    # Git checkouts may use CRLF; source identity uses canonical LF text.
    data = Path(path).read_bytes().replace(b'\r\n', b'\n')
    return hashlib.sha256(data).hexdigest()


def identity(rows):
    data = json.dumps(rows, separators=(',', ':'), sort_keys=True).encode('utf-8')
    return hashlib.sha256(data).hexdigest()


def require(condition, message):
    if not condition:
        raise ValueError(message)


def validate(report, root=ROOT):
    require(report['schema'] == 1 and report['baselineSourceHead'] == BASELINE, 'Unrecognized audit baseline')
    require(report['eventBundleSha256'] == BUNDLE, 'Different game event bundle')
    require(report['runtimeLoadsGuide'] is False, 'Guide facts must remain offline')
    fields = report['fields']
    by_field = {row['field']: row for row in fields}
    require(len(fields) == len(by_field) == 818, 'All 818 fields must remain represented')
    require(identity([[f['field'], f['scriptSha256'], f['entries']] for f in fields]) == report['nativeFieldIdentity'], 'Native census identity changed')
    for row in fields:
        require(SHA.fullmatch(row['scriptSha256']), 'Unbound native field')
        require(row['entries'] == row['actors'] + row['regions'] + row['otherEntries'], 'Entry accounting mismatch')
        require(row['staticAudit'] == 'decoded-all-entries' and row['liveValidated'] is False, 'Static extraction is not live proof')
        require(row['semanticLabelStatus'] == 'partial' and row['presentationStatus'] == 'native-gates-live-unverified', 'Do not imply all entities are semantically or visibly verified')
    require(sum(f['entries'] for f in fields) == 16067, 'Native entry census incomplete')
    chapters = report['storyChapters']
    require(len(chapters) == 44 and {c['number'] for c in chapters} == set(range(1, 45)), 'All 44 main guide chapters required')
    stages = load(root / 'docs/accessibility/story-navigation.json')['stages']
    checkpoints = {s['milestone'] for s in stages}
    ticket = next(s for s in stages if s['milestone'] == 1150)
    require(ticket.get('approachFields') == [103] and ticket['fields'] == [104], 'Ticket physical approach and dialogue completion must stay distinct')
    require({m for c in chapters for m in c['checkpoints']} == checkpoints and len(checkpoints) == report['totals']['storyCheckpoints'], 'Every current catalog checkpoint is required')
    for c in chapters:
        require(c['liveValidated'] is False and c['fullyAccessibleProven'] is False and c['remainingGaps'], 'Story must retain proof limits')
        require(c['guideUrl'].startswith(report['guide']['root'] + '/'), 'Chapter has no exact guide page')
        require(set(c['nativeFields']) <= set(by_field), 'Chapter uses foreign native fields')
    topics = report['optionalTopics']
    require(len(topics) == 23 and {t['id'] for t in topics} == TOPICS, 'All 23 optional guide topics required')
    require(sum(len(t['nativeBindings']) for t in topics) == 87, 'Optional binding evidence lost')
    for t in topics:
        require(t['fullyAccessibleProven'] is False and t['liveValidated'] is False and t['remainingGaps'], 'Script presence cannot establish complete accessibility')
        require(t['guideUrl'].startswith(report['guide']['root'] + '/'), 'Topic has no exact guide page')
        for b in t['nativeBindings']:
            require(b['field'] in by_field and b['fieldSha256'] == by_field[b['field']]['scriptSha256'] and SHA.fullmatch(b['entrySha256']), 'Optional binding has different native provenance')
    require(len(next(t for t in topics if t['id'] == 'chocobo-hot-and-cold')['subactivities']) == 6, 'Chocobo quest parts omitted')
    require(len(next(t for t in topics if t['id'] == 'storyline-mini-games')['subactivities']) == 7, 'Story minigames omitted')
    require({s['path'] for s in report['sourceArtifacts']} == set(SOURCE_FILES), 'Required runtime/source evidence omitted')
    for source in report['sourceArtifacts']:
        require(digest(root / source['path']) == source['sha256'], 'Source changed; refresh audit: ' + source['path'])
    labels = load(root / 'docs/accessibility/reviewed-field-labels.json')['entries']
    require(report['totals']['reviewedAppearanceModels'] == len(labels) and len(labels)>=47, 'Appearance catalog count mismatch')
    bindings=load(root / 'docs/accessibility/field-interaction-evidence.json')['bindings']
    require(report['totals']['reviewedInteractionBindings'] == len(bindings) and len(bindings)>=18, 'Actor/region binding count mismatch')
    require(report['reviewedStoryActions']==reviewed_actions(root), 'Reviewed action summary differs from the data loaded by Story')
    native = load(root / 'docs/accessibility/story-navigation.json')['fields']
    native_fields = {f['field']: f for f in native}
    captured = load(root / 'tests/FF9Access.Tests/Fixtures/opening-street-scripts.json')
    require(captured['EventBundleSha256'] == BUNDLE and len(captured['Functions']) == 17, 'Opening native function inventory changed')
    for row in captured['Functions']:
        field = native_fields[row['Field']]
        entries = {e['sid']: e for e in field['entries']}
        require(row['FieldSha256'] == field['hash'] and row['EntrySha256'] == entries[row['Sid']]['hash'], 'Opening fixture native identity drift')
    booth = load(root / 'docs/accessibility/opening-ticket-booth.json')
    geometry = load(root / 'tests/FF9Access.Tests/Fixtures/opening-booth-geometry.json')
    require(booth['source']['fieldSha256'] == native_fields[103]['hash'] and booth['source']['eventBundleSha256'] == BUNDLE, 'Booth has different native field evidence')
    require(booth['source']['walkmeshSha256'] == geometry['WalkmeshSha256'] and booth['region'] == geometry['Booth'] and len(geometry['Triangles']) == 151, 'Booth art/region/geometry evidence differs')


def reviewed_actions(root):
    packs=[load(root / 'docs/accessibility' / name) for name in ('story-action-chains.json','story-palace-actions.json')]
    return dict(steps=sum(len(p['steps']) for p in packs),loopActions=sum(len(p.get('loopActions',[])) for p in packs),phases=sum(len(p['phases']) for p in packs))


def build(research, root=ROOT):
    story = load(research / 'story/main-story-checklist.json')
    optional = load(research / 'optional/optional-checklist.json')
    entities = load(research / 'entities/entities-census.json')
    cache = load(research / 'entities/cache-validation.json')
    require(entities['eventBundleSha256'] == cache['eventBundleSha256'] == BUNDLE and not cache['decodeErrors'], 'Unverified native census')
    require(len(cache['fields']) == 818 and all(f['baseline818HashMatch'] for f in cache['fields']), 'Retained full native census drift')
    require(all(f['cache817AllEntryHashesMatch'] for f in cache['fields'] if f['field'] != 70)
            and next(f for f in cache['fields'] if f['field'] == 70)['retainedCacheEntryCount'] == 0,
            'Retained 817-field Story cache drift (field70 was absent from that older cache)')
    labels = load(root / 'docs/accessibility/reviewed-field-labels.json')['entries']
    models = {l['model'] for l in labels}
    conditional = {l['model'] for l in labels if l.get('visibilityRequirement')}
    bindings = load(root / 'docs/accessibility/field-interaction-evidence.json')['bindings']
    actor_regions = {(b['field'], b['region']) for b in bindings}
    fields = []
    pair_counts = Counter()
    for f in entities['fields']:
        pairs = [(a, m) for a in f['actors'] for m in a['models']]
        counts = Counter()
        for actor, model in pairs:
            state = 'conditional' if model in conditional else 'reviewed' if model in models else 'generic'
            counts[state] += 1
            pair_counts[state] += 1
            if not actor['possiblePlayerEntry']:
                pair_counts['nonplayer-' + state] += 1
        policies = Counter('reviewed-opening-ticket-booth-art-binding' if (f['field'], r['entry']) == (103, 28) else 'reviewed-actor-region-binding' if (f['field'], r['entry']) in actor_regions else r['runtimePresentationPolicy'] for r in f['regions'])
        icon_actionable = sum(r['runtimePresentationPolicy'] == 'current-native-icon-only' and (f['field'], r['entry']) not in actor_regions and (f['field'], r['entry']) != (103, 28) and (r['hasTalkHandler'] or r['hasPushHandler']) for r in f['regions'])
        fields.append(dict(field=f['field'], scriptSha256=f['scriptSha256'], entries=f['entryCount'], actors=len(f['actors']), regions=len(f['regions']), otherEntries=f['otherEntryCount'],
                           actorModelPairs=dict(counts), regionPolicies=dict(policies), iconOnlyActionableRegions=icon_actionable,
                           staticAudit='decoded-all-entries', semanticLabelStatus='partial', presentationStatus='native-gates-live-unverified', liveValidated=False))
    checkpoints={s['milestone'] for s in load(root / 'docs/accessibility/story-navigation.json')['stages']}
    chapters = []
    for c in story['chapters']:
        change = PREREQUISITE_CHAPTERS.get(c['number'])
        gap = c['runtimeAndProofGap'] if not change else change[1] + ' Full scene transitions, puzzle inputs, controller and speech still need live validation.'
        chapters.append(dict(number=c['number'], disc=c['disc'], title=c['guideChapter'], guideUrl=c['sourceURL'],
                             expectedActions=c['expectedRequiredActions'], nativeFields=c['nativeFamilyFields'], checkpoints=[m for m in c['catalogCheckpoints'] if m in checkpoints],
                             staticStatus='guide-order-and-native-scenes-compared', runtimeCorrection=change[0] if change else None,
                             remainingGaps=[gap], fullyAccessibleProven=False, liveValidated=False))
    topics = []
    for t in optional['topics']:
        resolved = [g for g in t['gaps'] if re.match(r'B0[1-4]|B09', g)]
        gaps = [g for g in t['gaps'] if g not in resolved]
        support = t['existingSupport']
        if t['id'] == 'conde-petie-colored-stones':
            support = dict(support, dedicatedReader='Stock artwork and interaction regions identify the four pickup statues and return statue.')
            resolved.append('Visible statues have branch-aware approaches and native Confirm readiness.')
            gaps = ['Verify visits from all branches and the native insertion menu with a physical controller and screen reader.']
        topics.append(dict(id=t['id'], title=t['title'], guideUrl=t['sourceUrl'], checklist=t['interactionChecklist'], subactivities=t.get('subactivities', []),
                           nativeBindings=[dict(field=b['field'], fieldSha256=b['fieldSha256'], entry=b['entry'], entrySha256=b['entrySha256'], tags=b['tags']) for b in t['nativeStaticBindings']],
                           existingSupport=support, correctedBaselineFindings=resolved, remainingGaps=gaps,
                           fullyAccessibleProven=False, liveValidated=False))
    steps = load(root / 'docs/accessibility/story-step-coverage.json')
    native_steps = dict(summary=steps['summary'], proofBoundary=steps['proofBoundary'],
                        chapters=[dict(chapter=c['chapter'], counter=c['counter'], stageMilestones=c['stageMilestones'],
                                       playerActionBound=c['playerActionBound'], positionWaitBound=c['positionWaitBound'],
                                       arrivalOrAutomaticOnly=len(c['arrivalOrAutomaticOnly'])) for c in steps['chapters']])
    return dict(schema=1, auditDate='2026-11-04', baselineSourceHead=BASELINE, eventBundleSha256=BUNDLE,
                guide=story['guide'], additionalGuide='https://gamefaqs.gamespot.com/ps/197338-final-fantasy-ix/faqs/29957',
                runtimeLoadsGuide=False,
                proofBoundary='Static guide/native-source comparison. All 818 fields and all listed guide topics accounted for; no claim of all visible props, full semantic labeling, full accessibility or a completed live playthrough. Story checkpoints are chapter/counter metadata, not native action bindings. Generated and reviewed actions are counted separately. Native field IDs below are developer evidence, never spoken labels.',
                nativeStoryStepBindings=native_steps,
                reviewedStoryActions=reviewed_actions(root),
                retainedInputs=[dict(name=p, sha256=digest(research / p)) for p in ['story/main-story-checklist.json', 'optional/optional-checklist.json', 'entities/entities-census.json', 'entities/cache-validation.json']],
                sourceArtifacts=[dict(path=p, sha256=digest(root / p)) for p in SOURCE_FILES],
                nativeFieldIdentity=identity([[f['field'], f['scriptSha256'], f['entries']] for f in fields]),
                totals=dict(fields=len(fields), entries=sum(f['entries'] for f in fields), actors=sum(f['actors'] for f in fields), regions=sum(f['regions'] for f in fields),
                            storyChapters=len(chapters), storyCheckpoints=len(checkpoints), optionalTopics=len(topics), optionalBindings=sum(len(t['nativeBindings']) for t in topics),
                            reviewedAppearanceModels=len(labels), reviewedInteractionBindings=len(bindings), actorModelPairs=dict(pair_counts),
                            iconOnlyActionableRegions=sum(f['iconOnlyActionableRegions'] for f in fields)),
                remainingEntityGaps=[
                    'Most of the 345 constant actor models still lack individually reviewed appearance descriptions. Displayed native names may be learned; generic labels remain elsewhere.',
                    'Non-exit backdrop regions without a verified actor/art presentation binding require the current native icon. A raw script region is not proof of a visible prop.',
                    'Observed generic icon-only regions do not yet have retained offscreen art-visibility evidence. They may disappear when their current bubble ends.',
                    'Viewport anchor checks and projected exit surfaces still require live tests, including partly visible meshes, changing branches and all map entrances.',
                    'Random-encounter battle-only entities are outside this field census. Optional timed, visual and world-clue tasks retain the per-topic gaps below.',
                ], storyChapters=chapters, optionalTopics=topics, fields=fields)


def markdown(report):
    t = report['totals']
    lines = ['# Whole-game guide comparison', '',
        'This is an offline audit, not a complete accessibility or playthrough certification.', '',
        f"The current English event bundle has **{t['fields']} fields and {t['entries']:,} entries**. All were decoded and matched to retained native fingerprints. The comparison accounts for **44 main-guide chapters, {t['storyCheckpoints']} Story checkpoints and 23 optional topics** (87 native entry bindings). Every field and guide topic has an explicit result in `guide-coverage.json`.", '',
        "Story checkpoints are scenario-counter metadata. Native Story step bindings are generated separately (`tools/Export-FF9StorySteps.py`, `story-steps.json`, `story-step-coverage.json`): " + f"**{report['nativeStoryStepBindings']['summary']['steps']} current-state step bindings** (" + ', '.join(f'{v} {k}' for k, v in sorted(report['nativeStoryStepBindings']['summary']['stepsByKind'].items())) + f") and {report['nativeStoryStepBindings']['summary']['transit']} typed transitions (" + ', '.join(f'{v} {k}' for k, v in sorted(report['nativeStoryStepBindings']['summary']['transitByKind'].items())) + f"). {report['nativeStoryStepBindings']['summary']['unresolved']} analysis records describe unproven waits, setters or instances. They do not count missing required steps.", '',
        f"Reviewed packs supply **{report['reviewedStoryActions']['steps']} explicit actions, {report['reviewedStoryActions']['loopActions']} native loop actions and {report['reviewedStoryActions']['phases']} state rules**. Several rules can cover the same action or different entrances to one room. The native approach and current interaction still have to pass at runtime.", '',
        "The main reference is [bover_87's guide, version 2.01](https://gamefaqs.gamespot.com/ps/197338-final-fantasy-ix/faqs/71891); [Andrew_Testa's guide](https://gamefaqs.gamespot.com/ps/197338-final-fantasy-ix/faqs/29957) is the user's additional reference. Short checklists here are original summaries. Guide information is never loaded by the runtime or used to disclose hidden NPC names, rewards or coordinates.", '',
        '## Corrections from this audit', '',
        '- Opening Story uses captured street transitions and names the next local area. The square is the physical approach to the ticket objective; the booth dialogue runs in a separate room. Its reviewed visible sign/hotspot is listed before bubble discovery. Informational steps explain the next area without starting a route to a remote objective.',
        '- Pinnacle Rocks now keeps fragment collection ahead of the final conversation. Only currently presented, interactive fragments can supply walking targets.',
        '- Qu’s Marsh uses the active forward exits toward the reed approach. Fossil Roo follows the current switches and ledges. Flowers, gargant boarding, and vines use their own native prompts.',
        '- Items offers search spots for reachable native pickups, including hidden cards. The live exclamation governs when auto-walk reports that Confirm is ready. Objects includes verified inspection spots and chests. Chest routes account for native contact priority when several objects are close, and the South Gate chest route leads to the ladder prompt. The Ice Cavern ledge and Dali storage chest use their original jumps.',
        '- Desert Palace reads visible candle states in the Library and Shadow Chamber. Story uses the current floor and candle states to select the next candle or doorway, including the return to the final candelabrum.',
        '- Memoria and the Crystal World expose three rendered save spheres with verified approaches. Four hidden save points receive a name only after the game shows their prompt. Story now follows the native walk-in trigger before the last gate in Crystal World.',
        '- Mount Gulug keeps the lever step until its native completion flag changes. The rope reader announces native climb and descent controls when the player is hanging on it.',
        '- The world destination list uses the current event trigger and connected terrain for walking entrances. The original route replay covers Ice Cavern, Dali, the Mountain Path crossings and the two Blue Narciss story landings. The Memoria target uses the rendered flight portal.',
        '- Current visual cues have speech or sound for Desert Palace sand plumes, Pandemonium bridge pins, both Jump Rope scenes, owned Chocograph pictures and the PC Blackjack display. Their live timing and delivery need verification.',
        '- Card speech uses the displayed face grades, includes placed-card defenses and reads initial hand/board focus. Triple Triad follows its displayed layout and hidden-arrow setting.',
        '- Auction bids/current price/funds and Daguerreo quantities read changes from completed, visible native text parsers. Original instructions and clocks remain intact. Only the verified English numeric layouts are supported.',
        '- Exact source UIDs are retained for field touch bubbles. Two additional native inn actor/region bindings and a narrowly verified touch-only confirmation state are recognized.',
        f"- The reviewed appearance catalog includes {t['reviewedAppearanceModels']} models. Exact native interaction and actor identities have separate bindings.", '',
        '## Remaining limits', '',
        'All rows retain `fullyAccessibleProven: false` and/or `liveValidated: false`. Script presence, guide order and passing fixtures do not establish that every NPC, prop, exit, puzzle or optional activity works in all live states. There are 345 constant actor models; many still use generic labels before an attributed native name appears.', '',
        f"{t['iconOnlyActionableRegions']} region entries have a Talk/Push handler and still require the current native icon rather than a verified backdrop/actor binding. This is a static candidate count, not a count of visible missing props. Generic icon-only observations also lack a durable offscreen art-visibility proof.", '',
        'World cracks, bubbles, tracks and shadows, race progress, shuffle tracking, guard-facing tasks and several puzzle sequences still need dedicated presentation evidence or live validation. The retained chapter and optional research rows describe the state at the time of their original audit. Check current source evidence against the remaining live cases.', '',
        'The census and checkpoint comparison are static. Live checks from isolated saves cover individual interactions. Complete transitions across all game states, physical controller input, audible NVDA delivery and complete main and optional playthroughs still need verification.', '',
        '## Reproduce the checks', '',
        'Run `python tools/guide_audit.py --check` and `python tools/compile_story_prerequisites.py --check`. These validate the committed census accounting, all guide topics/checkpoints and current source fingerprints. They do not re-extract the installed game. A fresh extraction/research input refresh is required when the event-bundle identity changes.', '',
        '## Main-story chapters', '', '| Chapter | Comparison result |', '| --- | --- |']
    for c in report['storyChapters']:
        result = c['remainingGaps'][0].replace('|', '/')
        lines.append(f"| [{c['number']}. {c['title']}]({c['guideUrl']}) | {result} |")
    lines += ['', '## Native Story step bindings by chapter', '', 'Counts are stage milestones in the chapter whose counter write has a native player-action step, a native player-position wait, or only arrival/automatic scene writers. Arrival-only does not mean broken: those scenes play on entering the field, and the route must still reach that field through walkable transitions.', '',
              '| Chapter | Stages | Player action | Position wait | Arrival/automatic only |', '| --- | --- | --- | --- | --- |']
    for c in report['nativeStoryStepBindings']['chapters']:
        lines.append(f"| {c['chapter']} | {c['stageMilestones']} | {c['playerActionBound']} | {c['positionWaitBound']} | {c['arrivalOrAutomaticOnly']} |")
    lines += ['', '## Optional topics', '', '| Topic | Remaining work |', '| --- | --- |']
    for topic in report['optionalTopics']:
        lines.append(f"| [{topic['title']}]({topic['guideUrl']}) | {' '.join(topic['remainingGaps']).replace('|', '/')} |")
    return '\n'.join(lines) + '\n'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--research-root', type=Path)
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    if args.research_root:
        report = build(args.research_root)
        validate(report)
        data = json.dumps(report, indent=2, ensure_ascii=True) + '\n'
        if args.check:
            require((ROOT / OUT).read_text(encoding='utf-8') == data, 'Retained research differs from committed report')
        else:
            (ROOT / OUT).write_text(data, encoding='utf-8', newline='\n')
            (ROOT / OUT.with_suffix('.md')).write_text(markdown(report), encoding='utf-8', newline='\n')
    else:
        require(args.check, 'Use --research-root to generate, or --check to validate')
        report = load(ROOT / OUT)
        validate(report)
    require((ROOT / OUT.with_suffix('.md')).read_text(encoding='utf-8') == markdown(report), 'Markdown report differs from machine-readable audit')
    print(f"PASS guide audit: 818 fields, 44 chapters, {report['totals']['storyCheckpoints']} checkpoints, 23 optional topics/87 bindings; live proof remains open")


if __name__ == '__main__':
    main()
