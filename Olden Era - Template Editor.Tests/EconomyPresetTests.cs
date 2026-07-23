using Olden_Era___Template_Editor.Models;
using Olden_Era___Template_Editor.Services;
using OldenEraTemplateEditor.Models;
using OldenEraTemplateEditor.Services.ContentManagement;

namespace Olden_Era___Template_Editor.Tests;

public class EconomyPresetTests
{
    private static readonly string[] RareSids = EconomyDistributor.RareMineSids;

    private static List<(string Letter, NeutralZoneQuality Quality)> Neutrals(params NeutralZoneQuality[] qualities)
    {
        var list = new List<(string, NeutralZoneQuality)>();
        for (int i = 0; i < qualities.Length; i++)
            list.Add(($"N{i}", qualities[i]));
        return list;
    }

    // ── EconomyDistributor.Plan ──────────────────────────────────────────────

    [Fact]
    public void Plan_Abundant_ReturnsEmptyPlan()
    {
        var plan = EconomyDistributor.Plan(
            EconomyPreset.Abundant,
            ["A", "B"],
            Neutrals(NeutralZoneQuality.Low, NeutralZoneQuality.High),
            new Random(1));

        Assert.Empty(plan.StartZoneRares);
        Assert.Empty(plan.NeutralZoneMines);
        Assert.Empty(plan.BoostedGuardSids);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(8)]
    public void Plan_Classic_DealsTwoDistinctRaresPerStartZoneCoveringAllTypes(int playerCount)
    {
        var players = TemplateGenerator.ZoneLetters.Take(playerCount).ToList();

        for (int seed = 0; seed < 25; seed++)
        {
            var plan = EconomyDistributor.Plan(EconomyPreset.Classic, players, [], new Random(seed));

            Assert.Equal(playerCount, plan.StartZoneRares.Count);
            foreach (var letter in players)
            {
                var rares = plan.StartZoneRares[letter];
                Assert.Equal(2, rares.Count);
                Assert.Equal(2, rares.Distinct().Count());
                Assert.All(rares, sid => Assert.Contains(sid, RareSids));
            }

            // With 2+ players there are at least four slots, so the deal must cover
            // every rare type somewhere on the map.
            var union = plan.StartZoneRares.Values.SelectMany(s => s).Distinct().ToList();
            Assert.Equal(RareSids.Length, union.Count);
        }
    }

    [Fact]
    public void Plan_Sparse_DealsOneRarePerStartZone()
    {
        var players = new List<string> { "A", "B", "C", "D" };
        var plan = EconomyDistributor.Plan(EconomyPreset.Sparse, players, [], new Random(7));

        Assert.All(players, letter => Assert.Single(plan.StartZoneRares[letter]));
        Assert.Equal(RareSids.Length, plan.StartZoneRares.Values.SelectMany(s => s).Distinct().Count());
    }

    [Fact]
    public void Plan_Classic_TieredLadderPutsThreeTypesInLowAndFourthOneTierUp()
    {
        var neutrals = Neutrals(
            NeutralZoneQuality.Low, NeutralZoneQuality.Low, NeutralZoneQuality.Low,
            NeutralZoneQuality.Medium, NeutralZoneQuality.High);

        for (int seed = 0; seed < 25; seed++)
        {
            var plan = EconomyDistributor.Plan(EconomyPreset.Classic, ["A", "B"], neutrals, new Random(seed));

            var lowMines = new[] { "N0", "N1", "N2" }.SelectMany(l => plan.NeutralZoneMines[l]).ToList();
            var lowRares = lowMines.Where(s => RareSids.Contains(s)).ToList();

            // The outer set: three distinct rare types spread one-per-Low-zone.
            Assert.Equal(3, lowRares.Count);
            Assert.Equal(3, lowRares.Distinct().Count());
            // Gold prefers High > Medium, so none of it lands in a Low zone here.
            Assert.DoesNotContain(ContentIds.MineGold.Sid, lowMines);

            // The fourth type goes one tier up, so all four types exist across neutrals.
            var allNeutralRares = plan.NeutralZoneMines.Values.SelectMany(s => s).Where(s => RareSids.Contains(s));
            Assert.Equal(RareSids.Length, allNeutralRares.Distinct().Count());

            Assert.Empty(plan.BoostedGuardSids);
        }
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(5, 4)]
    public void Plan_Classic_GoldIsCappedAtPlayerCountMinusOneOnePerZone(int playerCount, int expectedGold)
    {
        var players = TemplateGenerator.ZoneLetters.Take(playerCount).ToList();
        var neutrals = Neutrals(
            NeutralZoneQuality.Low, NeutralZoneQuality.Low,
            NeutralZoneQuality.Medium, NeutralZoneQuality.Medium,
            NeutralZoneQuality.High, NeutralZoneQuality.High);

        for (int seed = 0; seed < 25; seed++)
        {
            var plan = EconomyDistributor.Plan(EconomyPreset.Classic, players, neutrals, new Random(seed));

            var goldZones = plan.NeutralZoneMines
                .Where(kv => kv.Value.Contains(ContentIds.MineGold.Sid))
                .Select(kv => kv.Key)
                .ToList();
            int totalGold = plan.NeutralZoneMines.Values.SelectMany(s => s).Count(s => s == ContentIds.MineGold.Sid);

            Assert.Equal(expectedGold, totalGold);
            Assert.Equal(totalGold, goldZones.Count); // one per zone
        }
    }

    [Fact]
    public void Plan_Classic_NoMediumOrHighDemotesFourthTypeToLowWithGuardBoost()
    {
        var neutrals = Neutrals(NeutralZoneQuality.Low, NeutralZoneQuality.Low);

        for (int seed = 0; seed < 25; seed++)
        {
            var plan = EconomyDistributor.Plan(EconomyPreset.Classic, ["A", "B"], neutrals, new Random(seed));

            string boosted = Assert.Single(plan.BoostedGuardSids);
            Assert.Contains(boosted, RareSids);

            // All four rare types still exist across the Low zones.
            var neutralRares = plan.NeutralZoneMines.Values.SelectMany(s => s).Where(s => RareSids.Contains(s));
            Assert.Equal(RareSids.Length, neutralRares.Distinct().Count());
        }
    }

    [Fact]
    public void Plan_Classic_NoNeutralZonesPlacesNothingOutsideStartZones()
    {
        var plan = EconomyDistributor.Plan(EconomyPreset.Classic, ["A", "B"], [], new Random(3));

        Assert.Empty(plan.NeutralZoneMines);
        Assert.Empty(plan.BoostedGuardSids);
    }

    // ── Generator wiring ─────────────────────────────────────────────────────

    [Fact]
    public void Generate_ClassicEconomyAddsGoldMineGuardOverride()
    {
        var settings = new GeneratorSettings { Economy = EconomyPreset.Classic };

        RmgTemplate template = TemplateGenerator.Generate(settings);

        Assert.NotNull(template.ValueOverrides);
        var gold = Assert.Single(template.ValueOverrides!, o => o.Sid == ContentIds.MineGold.Sid);
        Assert.Equal(EconomyDistributor.GoldMineGuardValue, gold.GuardValue);
    }

    [Fact]
    public void Generate_ClassicEconomyKeepsUserGoldMineOverride()
    {
        var settings = new GeneratorSettings
        {
            Economy = EconomyPreset.Classic,
            ValueOverridesText = "mine_gold=5000"
        };

        RmgTemplate template = TemplateGenerator.Generate(settings);

        var gold = Assert.Single(template.ValueOverrides!, o => o.Sid == ContentIds.MineGold.Sid);
        Assert.Equal(5000, gold.GuardValue);
    }

    [Fact]
    public void Generate_AbundantEconomyAddsNoOverrides()
    {
        var settings = new GeneratorSettings { Economy = EconomyPreset.Abundant };

        RmgTemplate template = TemplateGenerator.Generate(settings);

        Assert.Null(template.ValueOverrides);
    }

    [Fact]
    public void Generate_ClassicEconomyDistributesRaresIntoStartZoneMandatoryContent()
    {
        var settings = new GeneratorSettings
        {
            PlayerCount = 2,
            Economy = EconomyPreset.Classic
        };

        RmgTemplate template = TemplateGenerator.Generate(settings);

        var sideGroups = (template.MandatoryContent ?? [])
            .Where(g => g.Name.StartsWith("mandatory_content_side_", StringComparison.Ordinal))
            .ToList();
        Assert.Equal(2, sideGroups.Count);

        var allRares = new List<string>();
        foreach (var group in sideGroups)
        {
            var mines = (group.Content ?? [])
                .Where(c => c.IsMine == true && c.Sid != null && RareSids.Contains(c.Sid))
                .ToList();
            Assert.Equal(2, mines.Count);
            Assert.All(mines, m => Assert.True(m.IsGuarded));
            allRares.AddRange(mines.Select(m => m.Sid!));
        }

        Assert.Equal(RareSids.Length, allRares.Distinct().Count());
    }

    [Fact]
    public void Generate_ClassicEconomyFiltersNeutralPoolsByZoneIdentity()
    {
        var settings = new GeneratorSettings
        {
            PlayerCount = 2,
            Economy = EconomyPreset.Classic,
            Topology = MapTopology.Default,
            ZoneCfg = new ZoneConfiguration
            {
                Advanced = new AdvancedSettings
                {
                    Enabled = true,
                    NeutralLowNoCastleCount = 1,
                    NeutralMediumNoCastleCount = 1,
                    NeutralHighNoCastleCount = 1
                }
            }
        };

        RmgTemplate template = TemplateGenerator.Generate(settings);
        var zones = Assert.Single(template.Variants ?? []).Zones!;

        // Neutral plan order: Low → C, Medium → D, High → E (players hold A and B).
        Zone low = zones.First(z => z.Name == "Neutral-C");
        Zone medium = zones.First(z => z.Name == "Neutral-D");
        Zone high = zones.First(z => z.Name == "Neutral-E");

        void AssertPoolsLack(Zone zone, params string[] suffixes)
        {
            var pools = (zone.GuardedContentPool ?? []).Concat(zone.UnguardedContentPool ?? []).ToList();
            Assert.NotEmpty(pools);
            foreach (var suffix in suffixes)
                Assert.DoesNotContain(pools, p => p.EndsWith(suffix, StringComparison.Ordinal));
        }

        AssertPoolsLack(low, "_stat", "_magic", "_pandora");
        AssertPoolsLack(medium, "_res_bank", "_unit_bank", "_pandora");
        AssertPoolsLack(high, "_stat", "_magic", "_hire");
    }

    [Fact]
    public void Generate_ClassicEconomyHardensNeutralGuardsAndBorders()
    {
        var settings = new GeneratorSettings
        {
            PlayerCount = 2,
            Economy = EconomyPreset.Classic,
            Topology = MapTopology.Default,
            ZoneCfg = new ZoneConfiguration
            {
                Advanced = new AdvancedSettings
                {
                    Enabled = true,
                    NeutralMediumCastleCount = 2
                }
            }
        };

        RmgTemplate template = TemplateGenerator.Generate(settings);
        var variant = Assert.Single(template.Variants ?? []);
        var zones = variant.Zones!;

        Zone spawn = zones.First(z => z.Name.StartsWith("Spawn-", StringComparison.Ordinal));
        Zone neutral = zones.First(z => z.Name.StartsWith("Neutral-", StringComparison.Ordinal));

        Assert.Equal(1.0, spawn.GuardMultiplier);          // start zones untouched
        Assert.Equal(1.75, neutral.GuardMultiplier);       // 1.4 × 1.25

        // Ring of 4 zones: player↔medium borders take the hardened Medium base of 35000.
        Assert.All(variant.Connections!, c => Assert.Equal(35000, c.GuardValue));
    }

    [Fact]
    public void ContentCountLimits_ClassicCapsBuildingsAtOnePerZone()
    {
        var limits = ZoneContentManager.BuildAllContentCountLimits(
            new GeneratorSettings { Economy = EconomyPreset.Classic });

        foreach (var group in limits)
        {
            foreach (var sidLimit in group.Limits ?? [])
            {
                if (sidLimit.IncludeLists is not null) continue; // group caps have their own budget
                int allowed = sidLimit.Sid == ContentIds.PandoraBox.Sid ? 2 : 1;
                Assert.True(sidLimit.MaxCount <= allowed,
                    $"{sidLimit.Sid} allows {sidLimit.MaxCount} per zone under Classic.");
            }
        }
    }

    [Fact]
    public void ContentCountLimits_AddsGroupCapsForBankCategories()
    {
        var abundant = ZoneContentManager.BuildAllContentCountLimits(
            new GeneratorSettings { Economy = EconomyPreset.Abundant });
        var classic = ZoneContentManager.BuildAllContentCountLimits(
            new GeneratorSettings { Economy = EconomyPreset.Classic });

        static ContentSidLimit GroupCap(List<ContentCountLimit> limits, string listName) =>
            Assert.Single(limits[0].Limits ?? [],
                l => l.IncludeLists?.Contains(listName) == true);

        Assert.Equal(2, GroupCap(abundant, "basic_content_list_building_guarded_resource_banks_tier_3").MaxCount);
        Assert.Equal(1, GroupCap(classic, "basic_content_list_building_guarded_resource_banks_tier_3").MaxCount);
        Assert.Equal(4, GroupCap(abundant, "basic_content_list_building_guarded_units_banks").MaxCount);
        Assert.Equal(2, GroupCap(classic, "basic_content_list_building_guarded_units_banks").MaxCount);
        Assert.Equal(3, GroupCap(abundant, "basic_content_list_building_resource_banks_tier_1").MaxCount);
    }

    [Fact]
    public void ContentCountLimits_GroupCapsScaleWithMapContentScaleButSidCapsStayFixed()
    {
        var small = ZoneContentManager.BuildAllContentCountLimits(
            new GeneratorSettings { Economy = EconomyPreset.Abundant }, contentScale: 1.0);
        var xl = ZoneContentManager.BuildAllContentCountLimits(
            new GeneratorSettings { Economy = EconomyPreset.Abundant }, contentScale: 2.0);

        static ContentSidLimit GroupCap(List<ContentCountLimit> limits, string listName) =>
            Assert.Single(limits[0].Limits ?? [],
                l => l.IncludeLists?.Contains(listName) == true);

        // Bank category budgets track the bigger zones of an XL map...
        Assert.Equal(8, GroupCap(xl, "basic_content_list_building_guarded_units_banks").MaxCount);
        Assert.Equal(4, GroupCap(xl, "basic_content_list_building_guarded_resource_banks_tier_3").MaxCount);
        Assert.Equal(4, GroupCap(small, "basic_content_list_building_guarded_units_banks").MaxCount);

        // ...but per-SID caps stay fixed: more variety on XL, never more repeats.
        var wiseOwlSmall = Assert.Single(small[0].Limits ?? [], l => l.Sid == ContentIds.WiseOwl.Sid);
        var wiseOwlXl = Assert.Single(xl[0].Limits ?? [], l => l.Sid == ContentIds.WiseOwl.Sid);
        Assert.Equal(wiseOwlSmall.MaxCount, wiseOwlXl.MaxCount);
    }

    [Fact]
    public void ContentCountLimits_AbundantKeepsLegacyCaps()
    {
        var limits = ZoneContentManager.BuildAllContentCountLimits(
            new GeneratorSettings { Economy = EconomyPreset.Abundant });

        var wiseOwl = limits[0].Limits!.Single(l => l.Sid == ContentIds.WiseOwl.Sid);
        Assert.Equal(4, wiseOwl.MaxCount);
    }

    [Fact]
    public void ContentCountLimits_ClassicStillLiftsForExplicitMandatoryCounts()
    {
        var settings = new GeneratorSettings { Economy = EconomyPreset.Classic };
        settings.ZoneContent.PlayerZoneMandatoryContent.Add(new ContentItem { Sid = ContentIds.Fountain.Sid });
        settings.ZoneContent.PlayerZoneMandatoryContent.Add(new ContentItem { Sid = ContentIds.Fountain.Sid });
        settings.ZoneContent.PlayerZoneMandatoryContent.Add(new ContentItem { Sid = ContentIds.Fountain.Sid });

        var limits = ZoneContentManager.BuildAllContentCountLimits(settings);

        var fountain = limits[0].Limits!.Single(l => l.Sid == ContentIds.Fountain.Sid);
        Assert.Equal(3, fountain.MaxCount);
    }

    [Fact]
    public void Generate_ClassicEconomyScalesLooseResourceBudgetsDown()
    {
        var abundant = TemplateGenerator.Generate(new GeneratorSettings { Economy = EconomyPreset.Abundant });
        var classic = TemplateGenerator.Generate(new GeneratorSettings { Economy = EconomyPreset.Classic });

        Zone abundantSpawn = abundant.Variants![0].Zones!.First(z => z.Name.StartsWith("Spawn-", StringComparison.Ordinal));
        Zone classicSpawn = classic.Variants![0].Zones!.First(z => z.Name.StartsWith("Spawn-", StringComparison.Ordinal));

        // Both sides truncate independently, so allow a ±1 rounding difference.
        int expected = (int)(abundantSpawn.ResourcesValue!.Value * 0.55);
        Assert.InRange(classicSpawn.ResourcesValue!.Value, expected - 1, expected + 1);
        // Structure budgets are not affected by the economy preset.
        Assert.Equal(abundantSpawn.GuardedContentValue, classicSpawn.GuardedContentValue);
    }

    [Fact]
    public void Generate_ClassicEconomyClustersAmbientPickups()
    {
        var abundant = TemplateGenerator.Generate(new GeneratorSettings { Economy = EconomyPreset.Abundant });
        var classic = TemplateGenerator.Generate(new GeneratorSettings { Economy = EconomyPreset.Classic });

        static double SinglePileFraction(RmgTemplate template, string layoutName)
        {
            var layout = template.ZoneLayouts!.Single(l => l.Name == layoutName);
            var weights = layout.AmbientPickupDistribution!.GroupSizeWeights!;
            return (double)weights[0] / weights.Sum();
        }

        foreach (var layoutName in new[] { "zone_layout_spawns", "zone_layout_sides", "zone_layout_treasure_zone", "zone_layout_center" })
        {
            Assert.True(
                SinglePileFraction(classic, layoutName) < SinglePileFraction(abundant, layoutName),
                $"{layoutName} should favor grouped pickups under Classic.");
        }
    }
}
