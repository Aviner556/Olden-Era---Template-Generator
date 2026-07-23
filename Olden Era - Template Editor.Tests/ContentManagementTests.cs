using Olden_Era___Template_Editor.Models;
using OldenEraTemplateEditor.Models;
using OldenEraTemplateEditor.Services.ContentManagement;

namespace Olden_Era___Template_Editor.Tests;

public class ContentManagementTests
{
    // ── ContentItemBuilder ────────────────────────────────────────────────────

    [Fact]
    public void ContentItemBuilder_FluentChainPopulatesAllFields()
    {
        var rule = RulePresets.RoadDistance(DistancePresets.Near);

        ContentItem item = ContentItemBuilder.Create("arena")
            .WithName("name_arena_1")
            .WithVariant(2)
            .Guarded(true)
            .Mine()
            .SoloEncounter(true)
            .AddRule(rule)
            .AddIncludeList("basic_content_list_rare_mines")
            .Build();

        Assert.Equal("arena", item.Sid);
        Assert.Equal("name_arena_1", item.Name);
        Assert.Equal(2, item.Variant);
        Assert.True(item.IsGuarded);
        Assert.True(item.IsMine);
        Assert.True(item.SoloEncounter);
        Assert.Same(rule, Assert.Single(item.Rules ?? []));
        Assert.Equal("basic_content_list_rare_mines", Assert.Single(item.IncludeLists ?? []));
    }

    [Fact]
    public void ContentItemBuilder_WithoutRulesOrIncludeListsLeavesThemNull()
    {
        ContentItem item = ContentItemBuilder.Create("fountain").Build();

        Assert.Equal("fountain", item.Sid);
        Assert.Null(item.Rules);
        Assert.Null(item.IncludeLists);
        Assert.Null(item.Variant);
        Assert.Null(item.IsGuarded);
        Assert.Null(item.IsMine);
        Assert.Null(item.SoloEncounter);
    }

    [Fact]
    public void ContentItemBuilder_ParameterlessGuardedAndSoloEncounterResetToNull()
    {
        ContentItem item = ContentItemBuilder.Create("fountain")
            .Guarded(true)
            .SoloEncounter(true)
            .Guarded()
            .SoloEncounter()
            .Build();

        Assert.Null(item.IsGuarded);
        Assert.Null(item.SoloEncounter);
    }

    [Fact]
    public void ContentItemBuilder_AddRulesAndIncludeListsAccumulate()
    {
        ContentItem item = ContentItemBuilder.Create("pandora_box")
            .AddRule(RulePresets.RoadDistance(DistancePresets.Near))
            .AddRules(
            [
                RulePresets.TownDistance(DistancePresets.Far),
                RulePresets.CrossroadsDistance(DistancePresets.Medium)
            ])
            .AddIncludeList("list_a")
            .AddIncludeLists(["list_b", "list_c"])
            .Build();

        Assert.Equal(3, item.Rules?.Count);
        Assert.Equal(["list_a", "list_b", "list_c"], item.IncludeLists);
    }

    // ── ContentPresets.RemoteFoothold ─────────────────────────────────────────

    [Fact]
    public void RemoteFoothold_WithoutCastlesOnlyGetsCrossroadsRule()
    {
        ContentItem foothold = ContentPresets.RemoteFoothold(castleCount: 0);

        Assert.Equal(ContentIds.RemoteFoothold.Sid, foothold.Sid);
        Assert.Equal("name_remote_foothold_1", foothold.Name);
        Assert.False(foothold.IsGuarded);
        Assert.True(foothold.SoloEncounter); // matches remote_foothold entries in the example templates
        ContentPlacementRule rule = Assert.Single(foothold.Rules ?? []);
        Assert.Equal("Crossroads", rule.Type);
        Assert.Equal(0.2, rule.TargetMin);
        Assert.Equal(0.3, rule.TargetMax);
        Assert.Equal(0, rule.Weight);
    }

    [Fact]
    public void RemoteFoothold_WithOneCastleAnchorsToFirstMainObject()
    {
        ContentItem foothold = ContentPresets.RemoteFoothold(castleCount: 1);

        Assert.Equal(2, foothold.Rules?.Count);
        ContentPlacementRule castleRule = Assert.Single(foothold.Rules ?? [], r => r.Type == "MainObject");
        Assert.Equal(["0"], castleRule.Args);
        Assert.Equal(0.2, castleRule.TargetMin);
        Assert.Equal(0.4, castleRule.TargetMax);
        Assert.Equal(0, castleRule.Weight);
    }

    [Fact]
    public void RemoteFoothold_WithTwoCastlesAddsWeightedSecondCastleRule()
    {
        ContentItem foothold = ContentPresets.RemoteFoothold(castleCount: 2);

        Assert.Equal(3, foothold.Rules?.Count);
        ContentPlacementRule secondCastleRule = Assert.Single(foothold.Rules ?? [],
            r => r.Type == "MainObject" && r.Args?.FirstOrDefault() == "1");
        Assert.Equal(0.5, secondCastleRule.TargetMin);
        Assert.Equal(0.5, secondCastleRule.TargetMax);
        Assert.Equal(2, secondCastleRule.Weight);
    }

    // ── DistancePresets ───────────────────────────────────────────────────────

    [Fact]
    public void DistancePresets_ExposesAllFiveVariationsByDisplayName()
    {
        string[] names = DistancePresets.GetDisplayNames();

        Assert.Equal(5, names.Length);
        Assert.All(new[] { "Next To", "Near", "Medium", "Far", "Very Far" }, name => Assert.Contains(name, names));
    }

    [Fact]
    public void DistancePresets_LookupByNameReturnsMatchingRange()
    {
        DistanceVariation far = DistancePresets.GetDistanceVariationByName("Far");

        Assert.Equal("Far", far.Name);
        Assert.Equal(0.5, far.Min);
        Assert.Equal(0.75, far.Max);
    }

    [Fact]
    public void DistancePresets_UnknownNameReturnsDefaultVariation()
    {
        DistanceVariation unknown = DistancePresets.GetDistanceVariationByName("No Such Distance");

        Assert.Null(unknown.Name);
        Assert.Equal(0, unknown.Min);
        Assert.Equal(0, unknown.Max);
    }

    [Fact]
    public void DistancePresets_RangesAreOrderedAndNonOverlappingFromNextToToVeryFar()
    {
        DistanceVariation[] ordered =
        [
            DistancePresets.NextTo,
            DistancePresets.Near,
            DistancePresets.Medium,
            DistancePresets.Far,
            DistancePresets.VeryFar
        ];

        Assert.All(ordered, dv => Assert.True(dv.Min < dv.Max));
        for (int i = 1; i < ordered.Length; i++)
            Assert.Equal(ordered[i - 1].Max, ordered[i].Min);
    }

    // ── RulePresets ───────────────────────────────────────────────────────────

    [Fact]
    public void RulePresets_RoadDistanceProducesRoadRuleWithDistanceRange()
    {
        ContentPlacementRule rule = RulePresets.RoadDistance(DistancePresets.Near, weight: 3);

        Assert.Equal("Road", rule.Type);
        Assert.Empty(rule.Args ?? ["sentinel"]);
        Assert.Equal(DistancePresets.Near.Min, rule.TargetMin);
        Assert.Equal(DistancePresets.Near.Max, rule.TargetMax);
        Assert.Equal(3, rule.Weight);
    }

    [Fact]
    public void RulePresets_TownDistanceTargetsFirstMainObject()
    {
        ContentPlacementRule rule = RulePresets.TownDistance(DistancePresets.VeryFar);

        Assert.Equal("MainObject", rule.Type);
        Assert.Equal(["0"], rule.Args);
        Assert.Equal(0.75, rule.TargetMin);
        Assert.Equal(0.9, rule.TargetMax);
        Assert.Equal(1, rule.Weight);
    }

    [Fact]
    public void RulePresets_CrossroadsDistanceProducesCrossroadsRule()
    {
        ContentPlacementRule rule = RulePresets.CrossroadsDistance(DistancePresets.NextTo);

        Assert.Equal("Crossroads", rule.Type);
        Assert.Equal(0.05, rule.TargetMin);
        Assert.Equal(0.1, rule.TargetMax);
    }

    // ── SidMapping / ContentIds / GlobalContent ───────────────────────────────

    [Fact]
    public void ContentIds_GetAllReturnsEveryDeclaredMappingWithUniqueSids()
    {
        IReadOnlyList<SidMapping> all = ContentIds.GetAll();

        Assert.NotEmpty(all);
        Assert.Contains(all, m => ReferenceEquals(m, ContentIds.DragonUtopia));
        Assert.All(all, m => Assert.False(string.IsNullOrWhiteSpace(m.Sid)));
        Assert.All(all, m => Assert.False(string.IsNullOrWhiteSpace(m.Name)));
        Assert.Equal(all.Count, all.Select(m => m.Sid).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void IncludeListIds_AllSidsCarryTheContentListIdentifier()
    {
        IReadOnlyList<SidMapping> all = IncludeListIds.GetAll();

        Assert.NotEmpty(all);
        Assert.All(all, m => Assert.Contains(IncludeListIds.Identifier, m.Sid));
    }

    [Fact]
    public void GlobalContent_ContainsBothContentIdsAndIncludeLists()
    {
        var globalList = GlobalContent.GlobalContentList;

        Assert.Equal(ContentIds.GetAll().Count + IncludeListIds.GetAll().Count, globalList.Count);
        Assert.Contains(globalList, m => ReferenceEquals(m, ContentIds.Arena));
        Assert.Contains(globalList, m => ReferenceEquals(m, IncludeListIds.RandomRareMines));
    }

    [Fact]
    public void GlobalContent_GetBySidIsCaseSensitiveAndNullSafe()
    {
        Assert.Same(ContentIds.DragonUtopia, GlobalContent.GetBySid("dragon_utopia"));
        Assert.Null(GlobalContent.GetBySid("DRAGON_UTOPIA"));
        Assert.Null(GlobalContent.GetBySid(""));
        Assert.Null(GlobalContent.GetBySid("   "));
        Assert.Null(GlobalContent.GetBySid("not_a_real_sid"));
    }

    [Fact]
    public void GlobalContent_GetByNameIsCaseInsensitive()
    {
        Assert.Same(ContentIds.DragonUtopia, GlobalContent.GetByName("dragon utopia"));
        Assert.Same(ContentIds.TheGorge, GlobalContent.GetByName("Carrion Pile"));
        Assert.Null(GlobalContent.GetByName("No Such Building"));
        Assert.Null(GlobalContent.GetByName(""));
    }

    // ── VariantMapping ────────────────────────────────────────────────────────

    [Fact]
    public void VariantMapping_DisplayTextUsesFirstVariantDescriptionOrContentName()
    {
        var withVariants = new VariantMapping(ContentIds.DragonUtopia,
            new Dictionary<int, string> { { 2, "Large Guard" } });
        var withoutVariants = new VariantMapping(ContentIds.DragonUtopia, new Dictionary<int, string>());

        Assert.Equal("Large Guard", withVariants.DisplayText);
        Assert.Equal("Large Guard", withVariants.ToString());
        Assert.Equal("Dragon Utopia", withoutVariants.DisplayText);
    }

    [Fact]
    public void VariantMappingManager_GetVariantsForContentSplitsMappingIntoSingleVariantEntries()
    {
        List<VariantMapping> utopiaVariants = VariantMappingManager.GetVariantsForContent(ContentIds.DragonUtopia);

        Assert.Equal(4, utopiaVariants.Count);
        Assert.All(utopiaVariants, mapping =>
        {
            Assert.Same(ContentIds.DragonUtopia, mapping.content);
            Assert.Single(mapping.variants);
        });
        Assert.Contains(utopiaVariants, mapping => mapping.variants.TryGetValue(3, out string? name) && name == "Maximum Guard");
    }

    [Fact]
    public void VariantMappingManager_ContentWithoutVariantsYieldsEmptyList()
    {
        Assert.Empty(VariantMappingManager.GetVariantsForContent(ContentIds.Arena));
    }

    [Fact]
    public void VariantMappingManager_GetVariantForContentByIdFindsExactVariant()
    {
        VariantMapping? variant = VariantMappingManager.GetVariantForContentById(ContentIds.PandoraBox, 7);

        Assert.NotNull(variant);
        Assert.Equal("Experience T4 (High)", variant.variants[7]);
        Assert.Null(VariantMappingManager.GetVariantForContentById(ContentIds.PandoraBox, 999));
        Assert.Null(VariantMappingManager.GetVariantForContentById(ContentIds.Arena, 0));
    }

    // ── IContentRule implementations ──────────────────────────────────────────

    [Fact]
    public void RuleGuarded_DefaultsToUnguardedAndNegatedMarker()
    {
        var rule = new RuleGuarded();

        Assert.False(rule.Value.isGuarded);
        Assert.Equal("!G", rule.Marker);
        Assert.Equal("Guarded: False", rule.GetDisplayText());
    }

    [Fact]
    public void RuleGuarded_RoundTripsThroughRowSave()
    {
        var original = new RuleGuarded(isGuarded: true);
        Assert.Equal("G", original.Marker);

        ContentRuleRowSave saved = original.SerializeToRowSave();
        Assert.Equal(RuleGuarded.RuleName, saved.Name);
        Assert.True(saved.IsGuarded);

        var restored = new RuleGuarded(saved);
        Assert.True(restored.Value.isGuarded);
    }

    [Fact]
    public void RuleGuarded_RowSaveConstructorRequiresIsGuarded()
    {
        Assert.Throws<ArgumentException>(() => new RuleGuarded(new ContentRuleRowSave { Name = RuleGuarded.RuleName }));
    }

    [Fact]
    public void RuleGuarded_InterfaceValueSetterRejectsForeignRuleValues()
    {
        IContentRule rule = new RuleGuarded(true);

        Assert.Throws<ArgumentException>(() =>
            rule.Value = new RuleSoloEncounter.SoloEncounterValue(true));
    }

    [Fact]
    public void RuleSoloEncounter_RoundTripsThroughRowSaveAndTogglesMarker()
    {
        Assert.Equal("!S", new RuleSoloEncounter().Marker);

        var original = new RuleSoloEncounter(isSoloEncounter: true);
        Assert.Equal("S", original.Marker);
        Assert.Equal("Solo Encounter: True", original.GetDisplayText());

        var restored = new RuleSoloEncounter(original.SerializeToRowSave());
        Assert.True(restored.Value.isSoloEncounter);
        Assert.Throws<ArgumentException>(() => new RuleSoloEncounter(new ContentRuleRowSave { Name = RuleSoloEncounter.RuleName }));
    }

    [Fact]
    public void RuleDistanceToRoad_DefaultsToMediumAndRoundTripsDistanceName()
    {
        var defaultRule = new RuleDistanceToRoad();
        Assert.Equal("Medium", defaultRule.Value.distanceVariation.Name);
        Assert.Equal("R", defaultRule.Marker);

        var farRule = new RuleDistanceToRoad(DistancePresets.Far);
        ContentRuleRowSave saved = farRule.SerializeToRowSave();
        Assert.Equal(RuleDistanceToRoad.RuleName, saved.Name);
        Assert.Equal("Far", saved.DistanceName);

        var restored = new RuleDistanceToRoad(saved);
        Assert.Equal(0.5, restored.Value.distanceVariation.Min);
        Assert.Equal(0.75, restored.Value.distanceVariation.Max);
        Assert.Equal("Distance to road: Far", restored.GetDisplayText());
    }

    [Fact]
    public void RuleDistanceToRoad_RowSaveConstructorRequiresDistanceName()
    {
        Assert.Throws<ArgumentException>(() => new RuleDistanceToRoad(new ContentRuleRowSave { Name = RuleDistanceToRoad.RuleName }));
    }

    [Fact]
    public void RuleDistanceToTown_DefaultsToMediumAndRoundTripsDistanceName()
    {
        var defaultRule = new RuleDistanceToTown();
        Assert.Equal("Medium", defaultRule.Value.distanceVariation.Name);
        Assert.Equal("T", defaultRule.Marker);

        var restored = new RuleDistanceToTown(new RuleDistanceToTown(DistancePresets.NextTo).SerializeToRowSave());
        Assert.Equal("Next To", restored.Value.distanceVariation.Name);
        Assert.Equal("Distance to town: Next To", restored.GetDisplayText());
    }

    [Fact]
    public void RuleVariant_DefaultConstructorFallsBackToFirstUtopiaVariant()
    {
        var rule = new RuleVariant();

        Assert.Same(VariantMappingManager.utopiaVariants, rule.Value.variantMapping);
        Assert.Equal(0, rule.Value.variantId);
        Assert.Equal("Variant: Small Guard", rule.GetDisplayText());
    }

    [Fact]
    public void RuleVariant_RejectsVariantIdMissingFromMapping()
    {
        Assert.Throws<ArgumentException>(() => new RuleVariant(VariantMappingManager.utopiaVariants, variantId: 42));
    }

    [Fact]
    public void RuleVariant_RowSaveConstructorResolvesMappingFromContentItem()
    {
        var saved = new ContentRuleRowSave { Name = RuleVariant.RuleName, VariantId = 14 };

        var rule = new RuleVariant(saved, ContentIds.PandoraBox);

        Assert.Equal(14, rule.Value.variantId);
        Assert.Equal("Variant: Units T7 (High)", rule.GetDisplayText());
        Assert.Equal(14, rule.SerializeToRowSave().VariantId);
    }

    [Fact]
    public void RuleVariant_RowSaveConstructorRejectsUnknownVariantForContent()
    {
        var saved = new ContentRuleRowSave { Name = RuleVariant.RuleName, VariantId = 0 };

        Assert.Throws<ArgumentException>(() => new RuleVariant(saved, ContentIds.Arena));
        Assert.Throws<ArgumentException>(() => new RuleVariant(new ContentRuleRowSave { Name = RuleVariant.RuleName }, ContentIds.PandoraBox));
    }

    // ── ContentRuleManager ────────────────────────────────────────────────────

    [Fact]
    public void ContentRuleManager_GetRulesExposesAllFiveRuleTypesWithUniqueNames()
    {
        IContentRule[] rules = ContentRuleManager.GetRules();

        Assert.Equal(5, rules.Length);
        Assert.Equal(5, rules.Select(rule => rule.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.Contains(rules, rule => rule is RuleGuarded);
        Assert.Contains(rules, rule => rule is RuleVariant);
        Assert.Contains(rules, rule => rule is RuleSoloEncounter);
        Assert.Contains(rules, rule => rule is RuleDistanceToRoad);
        Assert.Contains(rules, rule => rule is RuleDistanceToTown);
    }

    [Fact]
    public void CreateRuleFromSavedRule_MatchesRuleNameCaseInsensitively()
    {
        var saved = new ContentRuleRowSave { Name = "gUaRdEd", IsGuarded = true };

        IContentRule? rule = ContentRuleManager.CreateRuleFromSavedRule(saved, ContentIds.Arena);

        RuleGuarded guarded = Assert.IsType<RuleGuarded>(rule);
        Assert.True(guarded.Value.isGuarded);
    }

    [Fact]
    public void CreateRuleFromSavedRule_ReturnsNullForUnknownRuleName()
    {
        var saved = new ContentRuleRowSave { Name = "Teleport To Moon" };

        Assert.Null(ContentRuleManager.CreateRuleFromSavedRule(saved, ContentIds.Arena));
    }

    [Fact]
    public void CreateRuleFromSavedRule_SwallowsConstructorValidationFailures()
    {
        // Guarded row without IsGuarded makes the RuleGuarded constructor throw;
        // the manager must skip the bad rule instead of propagating.
        var saved = new ContentRuleRowSave { Name = RuleGuarded.RuleName };

        Assert.Null(ContentRuleManager.CreateRuleFromSavedRule(saved, ContentIds.Arena));
    }

    [Fact]
    public void CreateRuleFromSavedRule_UsesContentItemForVariantRules()
    {
        var saved = new ContentRuleRowSave { Name = RuleVariant.RuleName, VariantId = 2 };

        IContentRule? rule = ContentRuleManager.CreateRuleFromSavedRule(saved, ContentIds.DragonUtopia);

        RuleVariant variantRule = Assert.IsType<RuleVariant>(rule);
        Assert.Equal(2, variantRule.Value.variantId);
        Assert.Equal("Variant: Large Guard", variantRule.GetDisplayText());
    }

    [Fact]
    public void CreateRuleFromSavedRule_ReturnsNullWhenVariantContentHasNoSuchVariant()
    {
        var saved = new ContentRuleRowSave { Name = RuleVariant.RuleName, VariantId = 0 };

        Assert.Null(ContentRuleManager.CreateRuleFromSavedRule(saved, ContentIds.Arena));
    }

    [Fact]
    public void ApplyRulesToFinalContentItem_MapsEveryRuleKindOntoTheContentItem()
    {
        var contentItem = new ContentItem { Sid = "pandora_box" };
        var uiItem = new ZoneContentItemUI
        {
            SidMapping = ContentIds.PandoraBox,
            Rules =
            [
                new RuleGuarded(true),
                new RuleSoloEncounter(true),
                new RuleVariant(VariantMappingManager.pandoraBoxVariants, 3),
                new RuleDistanceToRoad(DistancePresets.Near),
                new RuleDistanceToTown(DistancePresets.Far)
            ]
        };

        ContentRuleManager.ApplyRulesToFinalContentItem(contentItem, uiItem);

        Assert.True(contentItem.IsGuarded);
        Assert.True(contentItem.SoloEncounter);
        Assert.Equal(3, contentItem.Variant);
        Assert.Equal(2, contentItem.Rules?.Count);
        ContentPlacementRule roadRule = Assert.Single(contentItem.Rules ?? [], r => r.Type == "Road");
        Assert.Equal(0.1, roadRule.TargetMin);
        Assert.Equal(0.25, roadRule.TargetMax);
        ContentPlacementRule townRule = Assert.Single(contentItem.Rules ?? [], r => r.Type == "MainObject");
        Assert.Equal(["0"], townRule.Args);
        Assert.Equal(0.5, townRule.TargetMin);
        Assert.Equal(0.75, townRule.TargetMax);
    }

    [Fact]
    public void ApplyRulesToFinalContentItem_WithoutDistanceRulesLeavesPlacementRulesNull()
    {
        var contentItem = new ContentItem { Sid = "arena" };
        var uiItem = new ZoneContentItemUI
        {
            SidMapping = ContentIds.Arena,
            Rules = [new RuleGuarded(false)]
        };

        ContentRuleManager.ApplyRulesToFinalContentItem(contentItem, uiItem);

        Assert.False(contentItem.IsGuarded);
        Assert.Null(contentItem.Rules);
    }

    [Fact]
    public void ApplyRulesToFinalContentItem_AppendsToExistingPlacementRules()
    {
        var preexisting = RulePresets.CrossroadsDistance(DistancePresets.Medium);
        var contentItem = new ContentItem { Sid = "arena", Rules = [preexisting] };
        var uiItem = new ZoneContentItemUI
        {
            SidMapping = ContentIds.Arena,
            Rules = [new RuleDistanceToRoad(DistancePresets.NextTo)]
        };

        ContentRuleManager.ApplyRulesToFinalContentItem(contentItem, uiItem);

        Assert.Equal(2, contentItem.Rules?.Count);
        Assert.Same(preexisting, contentItem.Rules?[0]);
        Assert.Equal("Road", contentItem.Rules?[1].Type);
    }

    // ── ZoneContentManager: mandatory content builders ────────────────────────

    [Fact]
    public void BuildPlayerZoneMandatoryContent_PrependsRemoteFootholdWhenEnabled()
    {
        var settings = new GeneratorSettings { SpawnRemoteFootholds = true };
        settings.ZoneCfg.PlayerZoneCastles = 2;
        var configured = new ContentItem { Sid = "mine_wood" };
        settings.ZoneContent.PlayerZoneMandatoryContent.Add(configured);

        List<ContentItem> content = ZoneContentManager.BuildPlayerZoneMandatoryContent(settings);

        Assert.Equal(2, content.Count);
        Assert.Equal(ContentIds.RemoteFoothold.Sid, content[0].Sid);
        Assert.Equal(3, content[0].Rules?.Count); // 2-castle foothold rules
        Assert.Same(configured, content[1]);
    }

    [Fact]
    public void BuildPlayerZoneMandatoryContent_WithoutFootholdsReturnsOnlyConfiguredContent()
    {
        var settings = new GeneratorSettings { SpawnRemoteFootholds = false };
        settings.ZoneContent.PlayerZoneMandatoryContent.Add(new ContentItem { Sid = "mine_wood" });

        List<ContentItem> content = ZoneContentManager.BuildPlayerZoneMandatoryContent(settings);

        Assert.Equal("mine_wood", Assert.Single(content).Sid);
    }

    [Fact]
    public void BuildNeutralMandatoryContent_EachTierUsesItsOwnConfiguredList()
    {
        var settings = new GeneratorSettings { SpawnRemoteFootholds = false };
        settings.ZoneContent.LowNeutralMandatoryContent.Add(new ContentItem { Sid = "low_item" });
        settings.ZoneContent.MediumNeutralMandatoryContent.Add(new ContentItem { Sid = "medium_item" });
        settings.ZoneContent.HighNeutralMandatoryContent.Add(new ContentItem { Sid = "high_item" });

        Assert.Equal("low_item", Assert.Single(ZoneContentManager.BuildLowNeutralMandatoryContent(settings)).Sid);
        Assert.Equal("medium_item", Assert.Single(ZoneContentManager.BuildMediumNeutralMandatoryContent(settings)).Sid);
        Assert.Equal("high_item", Assert.Single(ZoneContentManager.BuildHighNeutralMandatoryContent(settings)).Sid);
    }

    [Fact]
    public void BuildNeutralMandatoryContent_AddsFootholdToEveryTierWhenEnabled()
    {
        var settings = new GeneratorSettings { SpawnRemoteFootholds = true };

        Assert.Equal(ContentIds.RemoteFoothold.Sid, Assert.Single(ZoneContentManager.BuildLowNeutralMandatoryContent(settings)).Sid);
        Assert.Equal(ContentIds.RemoteFoothold.Sid, Assert.Single(ZoneContentManager.BuildMediumNeutralMandatoryContent(settings)).Sid);
        Assert.Equal(ContentIds.RemoteFoothold.Sid, Assert.Single(ZoneContentManager.BuildHighNeutralMandatoryContent(settings)).Sid);
    }

    // ── ZoneContentManager.StripNearCastleRules ──────────────────────────────

    [Fact]
    public void StripNearCastleRules_RemovesOnlyMainObjectRules()
    {
        var item = new ContentItem
        {
            Sid = "arena",
            Name = "name_arena",
            IsGuarded = true,
            Rules =
            [
                RulePresets.TownDistance(DistancePresets.Near),
                RulePresets.RoadDistance(DistancePresets.Far)
            ]
        };

        List<ContentItem> stripped = ZoneContentManager.StripNearCastleRules([item]);

        ContentItem result = Assert.Single(stripped);
        Assert.NotSame(item, result);
        Assert.Equal("arena", result.Sid);
        Assert.Equal("name_arena", result.Name);
        Assert.True(result.IsGuarded);
        ContentPlacementRule remaining = Assert.Single(result.Rules ?? []);
        Assert.Equal("Road", remaining.Type);
        // Original item is untouched.
        Assert.Equal(2, item.Rules?.Count);
    }

    [Fact]
    public void StripNearCastleRules_NullsOutRulesWhenOnlyMainObjectRulesExisted()
    {
        var item = new ContentItem
        {
            Sid = "remote_foothold",
            Rules = [RulePresets.TownDistance(DistancePresets.Medium)]
        };

        ContentItem result = Assert.Single(ZoneContentManager.StripNearCastleRules([item]));

        Assert.Null(result.Rules);
    }

    [Fact]
    public void StripNearCastleRules_KeepsItemsWithoutMainObjectRulesAsSameInstances()
    {
        var noRules = new ContentItem { Sid = "fountain" };
        var roadOnly = new ContentItem { Sid = "arena", Rules = [RulePresets.RoadDistance(DistancePresets.Near)] };

        List<ContentItem> stripped = ZoneContentManager.StripNearCastleRules([noRules, roadOnly]);

        Assert.Equal(2, stripped.Count);
        Assert.Same(noRules, stripped[0]);
        Assert.Same(roadOnly, stripped[1]);
    }

    // ── ZoneContentManager.BuildAllContentCountLimits ─────────────────────────

    [Fact]
    public void BuildAllContentCountLimits_CreatesGlobalZeroPlayerAndAllPlayerRangeEntries()
    {
        var settings = new GeneratorSettings();

        List<ContentCountLimit> limits = ZoneContentManager.BuildAllContentCountLimits(settings);

        // 1 unbounded + 1 for 0-0 players + C(6,2)=15 player-range entries.
        Assert.Equal(17, limits.Count);
        Assert.Contains(limits, l => l.Name == "content_limits_side" && l.PlayerMin is null && l.PlayerMax is null);
        Assert.Contains(limits, l => l.Name == "content_limits_side_0_0" && l.PlayerMin == 0 && l.PlayerMax == 0);
        Assert.Contains(limits, l => l.Name == "content_limits_side_1_6" && l.PlayerMin == 1 && l.PlayerMax == 6);
        Assert.Contains(limits, l => l.Name == "content_limits_side_5_6" && l.PlayerMin == 5 && l.PlayerMax == 6);
        Assert.All(limits, l => Assert.NotEmpty(l.Limits ?? []));
    }

    [Fact]
    public void BuildAllContentCountLimits_BansBlackTowerEverywhere()
    {
        List<ContentCountLimit> limits = ZoneContentManager.BuildAllContentCountLimits(new GeneratorSettings());

        Assert.All(limits, limit =>
        {
            ContentSidLimit blackTower = Assert.Single(limit.Limits ?? [], sidLimit => sidLimit.Sid == "black_tower");
            Assert.Equal(0, blackTower.MaxCount);
        });
    }

    [Fact]
    public void BuildAllContentCountLimits_CapsEveryKnownBuildingByDefault()
    {
        List<ContentCountLimit> limits = ZoneContentManager.BuildAllContentCountLimits(new GeneratorSettings());

        ContentCountLimit sideLimits = Assert.Single(limits, l => l.Name == "content_limits_side");
        // A building without an explicit hand-tuned limit falls back to the default cap.
        ContentSidLimit alchemyLab = Assert.Single(sideLimits.Limits ?? [], l => l.Sid == ContentIds.AlchemyLab.Sid);
        Assert.Equal(2, alchemyLab.MaxCount);
        // Mines and loose pickups stay uncapped — their counts are planned elsewhere.
        Assert.DoesNotContain(sideLimits.Limits ?? [], l => l.Sid == ContentIds.MineGold.Sid);
        Assert.DoesNotContain(sideLimits.Limits ?? [], l => l.Sid == ContentIds.RandomItemCommon.Sid);
    }

    [Fact]
    public void BuildAllContentCountLimits_LiftsLimitsToMatchMandatoryContentCounts()
    {
        var settings = new GeneratorSettings();
        for (int i = 0; i < 6; i++)
            settings.ZoneContent.HighNeutralMandatoryContent.Add(new ContentItem { Sid = ContentIds.PandoraBox.Sid });

        List<ContentCountLimit> limits = ZoneContentManager.BuildAllContentCountLimits(settings);

        ContentCountLimit sideLimits = Assert.Single(limits, l => l.Name == "content_limits_side");
        ContentSidLimit pandora = Assert.Single(sideLimits.Limits ?? [], l => l.Sid == ContentIds.PandoraBox.Sid);
        Assert.Equal(6, pandora.MaxCount); // default of 4 lifted to the configured 6
    }

    [Fact]
    public void BuildAllContentCountLimits_EntriesDoNotShareLimitInstances()
    {
        List<ContentCountLimit> limits = ZoneContentManager.BuildAllContentCountLimits(new GeneratorSettings());

        // Mutating one entry's limits must not leak into the others.
        ContentSidLimit pandora = Assert.Single(limits[0].Limits ?? [], l => l.Sid == ContentIds.PandoraBox.Sid);
        pandora.MaxCount = 99;

        Assert.All(limits.Skip(1), limit =>
        {
            ContentSidLimit other = Assert.Single(limit.Limits ?? [], l => l.Sid == ContentIds.PandoraBox.Sid);
            Assert.Equal(4, other.MaxCount);
        });
    }

    [Fact]
    public void BuildAllContentCountLimits_KeepsDefaultWhenMandatoryCountIsBelowLimit()
    {
        var settings = new GeneratorSettings();
        settings.ZoneContent.PlayerZoneMandatoryContent.Add(new ContentItem { Sid = ContentIds.PandoraBox.Sid });

        List<ContentCountLimit> limits = ZoneContentManager.BuildAllContentCountLimits(settings);

        ContentCountLimit sideLimits = Assert.Single(limits, l => l.Name == "content_limits_side");
        ContentSidLimit pandora = Assert.Single(sideLimits.Limits ?? [], l => l.Sid == ContentIds.PandoraBox.Sid);
        Assert.Equal(4, pandora.MaxCount);
    }

    // ── ZoneMandatoryContent (ZoneContent.cs) ─────────────────────────────────

    [Fact]
    public void ZoneMandatoryContent_AllItemsSpansEveryCollection()
    {
        var content = new ZoneMandatoryContent();
        content.mines.Add(new ZoneContentItemUI { SidMapping = ContentIds.MineWood });
        content.treasures.Add(new ZoneContentItemUI { SidMapping = ContentIds.PandoraBox });
        content.unitRecruitment.Add(new ZoneContentItemUI { SidMapping = ContentIds.RandomHire1 });
        content.resourceBanks.Add(new ZoneContentItemUI { SidMapping = ContentIds.StorageGold });
        content.utilityStructures.Add(new ZoneContentItemUI { SidMapping = ContentIds.Market });
        content.heroImprovementStructures.Add(new ZoneContentItemUI { SidMapping = ContentIds.University });

        Assert.Equal(6, content.AllItems.Count());
    }

    [Fact]
    public void ZoneMandatoryContent_RemoveFindsItemInAnyCollection()
    {
        var content = new ZoneMandatoryContent();
        var treasure = new ZoneContentItemUI { SidMapping = ContentIds.PandoraBox };
        var bank = new ZoneContentItemUI { SidMapping = ContentIds.StorageGold };
        content.treasures.Add(treasure);
        content.resourceBanks.Add(bank);

        Assert.True(content.Remove(bank));
        Assert.Empty(content.resourceBanks);
        Assert.Single(content.treasures);
        Assert.False(content.Remove(new ZoneContentItemUI { SidMapping = ContentIds.Arena }));
    }

    [Fact]
    public void ZoneMandatoryContent_ClearEmptiesEveryCollection()
    {
        var content = new ZoneMandatoryContent();
        content.mines.Add(new ZoneContentItemUI { SidMapping = ContentIds.MineOre });
        content.utilityStructures.Add(new ZoneContentItemUI { SidMapping = ContentIds.Forge });

        content.Clear();

        Assert.Empty(content.AllItems);
    }

    // ── ContentItemGroup ──────────────────────────────────────────────────────

    [Fact]
    public void ContentItemGroup_GroupsOnlyContainKnownGlobalContent()
    {
        List<SidMapping>[] groups =
        [
            ContentItemGroup.Mines,
            ContentItemGroup.UtilityStructures,
            ContentItemGroup.Treasures,
            ContentItemGroup.UnitRecruitment,
            ContentItemGroup.ResourceBanks,
            ContentItemGroup.HeroImprovementStructures
        ];

        Assert.All(groups, group =>
        {
            Assert.NotEmpty(group);
            Assert.All(group, mapping => Assert.Contains(mapping, GlobalContent.GlobalContentList));
        });
    }

    [Fact]
    public void ContentItemGroup_NoGroupContainsDuplicateEntries()
    {
        List<SidMapping>[] groups =
        [
            ContentItemGroup.Mines,
            ContentItemGroup.UtilityStructures,
            ContentItemGroup.Treasures,
            ContentItemGroup.UnitRecruitment,
            ContentItemGroup.ResourceBanks,
            ContentItemGroup.HeroImprovementStructures
        ];

        Assert.All(groups, group => Assert.Equal(group.Count, group.Distinct().Count()));
    }

    [Fact]
    public void ContentItemGroup_MinesGroupCoversAllBasicAndRareMines()
    {
        Assert.Contains(ContentIds.MineWood, ContentItemGroup.Mines);
        Assert.Contains(ContentIds.MineOre, ContentItemGroup.Mines);
        Assert.Contains(ContentIds.MineGold, ContentItemGroup.Mines);
        Assert.Contains(ContentIds.MineMercury, ContentItemGroup.Mines);
        Assert.Contains(ContentIds.MineCrystals, ContentItemGroup.Mines);
        Assert.Contains(ContentIds.MineGemstones, ContentItemGroup.Mines);
        Assert.Contains(ContentIds.AlchemyLab, ContentItemGroup.Mines);
        Assert.Contains(IncludeListIds.RandomRareMines, ContentItemGroup.Mines);
    }
}
