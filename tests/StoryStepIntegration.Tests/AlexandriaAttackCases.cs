using System.Collections.Generic;
using System.Linq;
using Memoria.Accessibility.Navigation;

internal static partial class Program
{
    private static void AlexandriaAttackCases()
    {
        const string entry = "ea8bd4b831b2f19a5472ea5606c6442bda3527f7f3f5fdf9d653d808a7bf8720";
        const string stairHall = "5fcc1e44463addd5f2a76338b593e8183384f44323dda3e5438a0420081c3f3c";
        const string royalHall = "0b376b8d3f4528c39b35e7e719cba3471061ca60a18bc8a86f77a0e8e5fdddd3";
        const string stairs = "b278c991f559c3d4b4df94f916f0835591c6366e4d5b5628aa6a658ef1ac6c17";
        const string roof = "564ac223bba09802fe4dc751d666a6b54ca2f28306140252d5bfd2c003972a22";

        Check(AlexandriaAttackRoute(8340, 1807, entry, AlexandriaDoor(1807, 21, 1806), AlexandriaDoor(1807, 20, 1806))
            .PhysicalIdentity.NativeId == 21, "Dagger follows her own native door from the castle entrance");
        Check(AlexandriaAttackRoute(8340, 1806, stairHall, AlexandriaDoor(1806, 9, 1821), AlexandriaDoor(1806, 6, 1821))
            .PhysicalIdentity.NativeId == 9, "Dagger uses her royal-hall door above the castle stairs");
        Check(AlexandriaAttackRoute(8340, 1821, royalHall, AlexandriaDoor(1821, 9, 2008),
            AlexandriaDoor(1821, 10, 2008), AlexandriaDoor(1821, 5, 2001)).PhysicalIdentity.NativeId == 9,
            "Dagger uses the left doorway with her own active hallway trigger");
        Check(AlexandriaAttackRoute(8340, 2008, stairs, AlexandriaDoor(2008, 6, 2007), AlexandriaDoor(2008, 5, 2007))
            .PhysicalIdentity.NativeId == 6, "Dagger uses her own upper stairway trigger");

        Check(AlexandriaAttackRoute(8600, 1807, entry, AlexandriaDoor(1807, 20, 1806), AlexandriaDoor(1807, 21, 1806))
            .PhysicalIdentity.NativeId == 20, "Zidane uses his current entrance door after the rescue starts");
        Check(AlexandriaAttackRoute(8600, 1821, royalHall, AlexandriaDoor(1821, 10, 2008),
            AlexandriaDoor(1821, 9, 2008), AlexandriaDoor(1821, 5, 2001)).PhysicalIdentity.NativeId == 10,
            "Zidane uses the left staircase door and the right side-room exit stays optional");
        Check(!AlexandriaAttackRoute(8340, 1821, royalHall, AlexandriaDoor(1821, 10, 2008)).PhysicalId.HasValue &&
            !AlexandriaAttackRoute(8600, 1821, royalHall, AlexandriaDoor(1821, 9, 2008)).PhysicalId.HasValue,
            "neither Alexandria visit can offer the other character's stale hallway trigger");

        var falseDestination = AlexandriaAttackRoute(8600, 1821, royalHall,
            AlexandriaDoor(1821, 10, 2001), AlexandriaDoor(1821, 5, 2001));
        Check(!falseDestination.PhysicalId.HasValue, "the Story route requires the 2008 destination as well as doorway UID 10");

        var upper = new NavigationPoint(162, 1499, 935);
        var lower = new NavigationPoint(-71, 1, 2061);
        var hallDoor = AlexandriaDoor(1806, 6, 1807);
        hallDoor.NextFields = new[] { 1807, 1821 };
        hallDoor.ApproachCandidates = new[] { lower, upper };
        hallDoor.DestinationApproaches = new Dictionary<int, NavigationPoint[]> { [1807] = new[] { lower }, [1821] = new[] { upper } };
        var upperRoute = AlexandriaAttackRoute(8600, 1806, stairHall, hallDoor);
        Check(upperRoute.PhysicalIdentity.Equals(hallDoor.Id) && upperRoute.NextFields.SequenceEqual(new[] { 1821 }) &&
            upperRoute.ApproachCandidates.SequenceEqual(new[] { upper }), "Story follows only the already-proven royal-hall branch of the shared exit");
        hallDoor.DestinationApproaches[1821] = new NavigationPoint[0];
        Check(!AlexandriaAttackRoute(8600, 1806, stairHall, hallDoor).PhysicalId.HasValue,
            "the lower stairs exit stays usable without giving Story an upper route");

        Check(AlexandriaAttackRoute(8600, 2008, stairs, AlexandriaDoor(2008, 5, 2007)).NextFields?.SequenceEqual(new[] { 2007 }) == true &&
            !AlexandriaAttackRoute(8600, 2008, stairs, AlexandriaDoor(2008, 5, 1821)).PhysicalId.HasValue,
            "Zidane's staircase turns into a Story route only on the roof-side branch");
        Check(AlexandriaAttackRoute(8600, 2007, roof, AlexandriaDoor(2007, 5, 2006)).PhysicalIdentity.NativeId == 5,
            "Story continues to the next roof scene after the staircase");

        var returns = new[]
        {
            (1801, 5, 1821, "1203bfa7d2cc4d9a82aba0ac8510e33c81488023018007a43c4dd31519d861bf"),
            (1803, 11, 1806, "75e6072db478fbc6c047bd833708fd0573612dc15e6b9517744e8ee90c58277c"),
            (1809, 4, 1807, "858a60dfc8554d517e87b326d0d3134adff0a86759354e210a3d1a3add9e6c0d"),
            (1824, 2, 1806, "3a940738631c97dcac76775f0c29bab12ca6bf05db955acbccf8eeb6a4d6a20d"),
            (2001, 3, 1821, "2e648cffaddbaccdfb16768bb655929807d4cbbca8e27c16859fb99f253545da"),
            (2009, 2, 1806, "3e26361761e1e150c73db034a9e3c4ffbb17dd0a48a268a2d56a0a845fb3504e")
        };
        foreach (var (field, uid, destination, director) in returns)
        {
            var door = AlexandriaDoor(field, uid, destination);
            Check(AlexandriaAttackRoute(8600, field, director, door).PhysicalIdentity.Equals(door.Id),
                $"Zidane can rejoin the Story from the observed exit in Alexandria room {field}");
        }

        Check(!AlexandriaAttackRoute(8600, 1821, "modified", AlexandriaDoor(1821, 10, 2008)).PhysicalId.HasValue,
            "the reviewed hallway guide requires the original active director");
    }

    private static NavigationTarget AlexandriaDoor(int field, int uid, int destination)
    {
        var point = new NavigationPoint(1, 0, 1);
        return new NavigationTarget
        {
            Id = new TargetIdentity(TargetKind.FieldExit, "field:" + field + ":test", uid),
            Category = NavigationCategory.Exits,
            Label = "Door",
            Generation = 1,
            IsInteractive = true,
            Position = point,
            ApproachCandidates = new[] { point },
            NextFields = new[] { destination }
        };
    }

    private static NavigationTarget AlexandriaAttackRoute(int counter, int field, string director, params NavigationTarget[] doors)
    {
        SetCounter(counter);
        NativeStorySteps.RefreshTransitState();
        var result = new CatalogResult();
        foreach (var door in doors)
            result.Targets.Add(door);
        var catalog = new StoryTargetCatalog(null, NativeStorySteps.Transit);
        catalog.SetTransitEvaluator(NativeStorySteps.EvaluateTransit);
        catalog.SetPhaseSelector((progress, room, scripts) => NativeStorySteps.SelectPhase(progress, room, scripts));
        var context = new NavigationContext { StoryProgress = counter, LogicalMapKey = "field:" + field + ":test", Generation = 1 };
        catalog.Append(context, result, field, scripts: sid => sid == 0 ? director : null);
        return result.Targets.First(target => target.Category == NavigationCategory.Story);
    }
}
