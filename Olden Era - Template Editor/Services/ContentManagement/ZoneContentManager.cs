using OldenEraTemplateEditor.Models;
using Olden_Era___Template_Editor.Models;
using System;
using System.Linq;
namespace OldenEraTemplateEditor.Services.ContentManagement
{
/* Content manager for defining zone-specific content */
public static class ZoneContentManager
{
    /// <summary>
    /// Player spawn zone — guaranteed starter mines anchored near the castle, a full rare mine
    /// set spread along roads, utility/economic buildings, tier-split hiring picks, one hero
    /// stat trainer, guarded resource banks, and starter loot.
    /// Grounded in the consensus across Exodus, Staircase, Kerberos, Blitz, Universe, and
    /// Yin Yang spawn zones from the example template corpus.
    /// </summary>
    public static List<ContentItem> BuildPlayerZoneMandatoryContent(GeneratorSettings settings)
    {
        var content = new List<ContentItem>();

        if (settings.SpawnRemoteFootholds)
            content.Add(ContentPresets.RemoteFoothold(settings.ZoneCfg.PlayerZoneCastles));

        content.AddRange(settings.ZoneContent.PlayerZoneMandatoryContent);

        return content;
    }

    /// <summary>
    /// Low-quality neutral zone — t2 pools, intentionally lean mandatory content.
    /// The t2 content pools supply most of the variety; mandatory content only guarantees
    /// the essential items that every low zone must have: a few rare mines, basic utility
    /// buildings, and a handful of random hires. Modelled after Universe side zones,
    /// Kerberos connector zones, and Madness side zones from the template corpus.
    /// No high-end encounters (no dragon utopias, research labs, unstable ruins).
    /// </summary>
    public static List<ContentItem> BuildLowNeutralMandatoryContent(GeneratorSettings settings)
    {
        var content = new List<ContentItem>();

        if (settings.SpawnRemoteFootholds)
            content.Add(ContentPresets.RemoteFoothold(settings.ZoneCfg.PlayerZoneCastles));

        content.AddRange(settings.ZoneContent.LowNeutralMandatoryContent);       

        return content;
    }

    /// <summary>
    /// Medium-quality neutral zone — t3 pools, tier-3 resource banks, medium hires, stat buildings,
    /// epic+legendary loot, pandora boxes, gold and rare mines.
    /// Based on t3-pool side/treasure zones found in Staircase, Shamrock, Blitz, Kerberos, and similar templates.
    /// No high-end encounters (no dragon utopias, research labs, unstable ruins).
    /// </summary>
    public static List<ContentItem> BuildMediumNeutralMandatoryContent(GeneratorSettings settings)
    {
        var content = new List<ContentItem>();

        if (settings.SpawnRemoteFootholds)
            content.Add(ContentPresets.RemoteFoothold(settings.ZoneCfg.PlayerZoneCastles));

        content.AddRange(settings.ZoneContent.MediumNeutralMandatoryContent);

        return content;
    }

    /// <summary>
    /// High-quality neutral zone — t4/t5 pools, highest-challenge encounters: dragon utopias,
    /// unstable ruins, research labs, mythic scroll boxes, tier-3 hero stats, many unit banks
    /// (including biome-restricted), legendary loot, many pandora boxes, gold-heavy mines.
    /// Based on t4/t5-pool treasure zones found in Staircase, Symphony, Blitz, Crossroads, and
    /// high-zone mandatory content across the example template corpus.
    /// Only this tier spawns dragon utopias, unstable ruins, and research laboratories.
    /// </summary>
    public static List<ContentItem> BuildHighNeutralMandatoryContent(GeneratorSettings settings)
    {
        var content = new List<ContentItem>();

        if (settings.SpawnRemoteFootholds)
            content.Add(ContentPresets.RemoteFoothold(settings.ZoneCfg.PlayerZoneCastles));

        content.AddRange(settings.ZoneContent.HighNeutralMandatoryContent);

        return content;
    }

    /// <summary>
    /// Returns a copy of <paramref name="items"/> with every NearCastle (MainObject) rule removed.
    /// Used when a zone has no castle so the rule cannot meaningfully be satisfied.
    /// </summary>
    public static List<ContentItem> StripNearCastleRules(List<ContentItem> items)
    {
        var result = new List<ContentItem>(items.Count);
        foreach (var item in items)
        {
            if (item.Rules == null || !item.Rules.Any(r => r.Type == "MainObject"))
            {
                result.Add(item);
                continue;
            }
            var stripped = new ContentItem
            {
                Name = item.Name,
                Sid = item.Sid,
                Variant = item.Variant,
                IsGuarded = item.IsGuarded,
                IsMine = item.IsMine,
                SoloEncounter = item.SoloEncounter,
                IncludeLists = item.IncludeLists,
                Rules = item.Rules.Where(r => r.Type != "MainObject").ToList()
            };
            if (stripped.Rules.Count == 0)
                stripped.Rules = null;
            result.Add(stripped);
        }
        return result;
    }

    // ── Content count limits ─────────────────────────────────────────────────
    private static void TrimContentCountLimits(List<ContentItem> content, List<ContentSidLimit> limits)
    {
        var contentSidCounts = content
            .Where(item => !string.IsNullOrWhiteSpace(item.Sid))
            .GroupBy(item => item.Sid!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);

        foreach (var sidLimit in limits)
        {
            if (string.IsNullOrEmpty(sidLimit.Sid)) continue; // group limits have no SID
            if (contentSidCounts.TryGetValue(sidLimit.Sid, out int count))
            {
                sidLimit.MaxCount = Math.Max(sidLimit.MaxCount, count);
            }
        }
    }
    /// <summary>
    /// Builds the full set of contentCountLimits derived from all example templates.
    /// Counts reflect the typical maximum values observed across templates.
    /// <paramref name="contentScale"/> is the generator's map-size content multiplier
    /// (1.0 at the 160×160/4-zone baseline): per-SID caps stay fixed so buildings never
    /// repeat more just because the map is bigger, but the category-wide group caps
    /// scale with it so an XL zone's bank allowance tracks its bigger content budget.
    /// </summary>
    public static List<ContentCountLimit> BuildAllContentCountLimits(GeneratorSettings settings, double contentScale = 1.0)
    {
        int ScaleGroupCap(int cap) =>
            Math.Max(1, (int)Math.Round(cap * Math.Clamp(contentScale, 0.5, 2.5), MidpointRounding.AwayFromZero));
        var sidLimits = new List<ContentSidLimit>
        {
            // ── Banned in generated zones ────────────────────────────────────
            // black_tower sid is missing from the known values content list. To be investigated...
            new() { Sid = "black_tower",          MaxCount = 0 }, // tier-1 resource bank; too weak/out-of-place in neutral zones
            // ── Utility / buff buildings ─────────────────────────────────────
            new() { Sid = ContentIds.Fountain.Sid,             MaxCount = 2 },
            new() { Sid = ContentIds.Fountain2.Sid,           MaxCount = 2 },
            new() { Sid = ContentIds.ManaWell.Sid,            MaxCount = 2 },
            new() { Sid = ContentIds.BeerFountain.Sid,        MaxCount = 2 },
            new() { Sid = ContentIds.Market.Sid,               MaxCount = 1 },
            new() { Sid = ContentIds.Forge.Sid,                MaxCount = 2 },
            new() { Sid = ContentIds.Stables.Sid,              MaxCount = 1 },
            new() { Sid = ContentIds.Watchtower.Sid,           MaxCount = 1 },
            new() { Sid = ContentIds.WindRose.Sid,            MaxCount = 1 },
            new() { Sid = ContentIds.QuixsPath.Sid,           MaxCount = 2 },
            new() { Sid = ContentIds.CrystalTrail.Sid,        MaxCount = 3 },
            new() { Sid = ContentIds.MysteriousStone.Sid,     MaxCount = 2 },

            // ── Learning / XP buildings ──────────────────────────────────────
            new() { Sid = ContentIds.University.Sid,           MaxCount = 2 },
            new() { Sid = ContentIds.WiseOwl.Sid,             MaxCount = 4 },
            new() { Sid = ContentIds.CelestialSphere.Sid,     MaxCount = 2 },
            new() { Sid = ContentIds.PileOfBooks.Sid,        MaxCount = 2 },
            new() { Sid = ContentIds.InsarasEye.Sid,          MaxCount = 2 },
            new() { Sid = ContentIds.TearOfTruth.Sid,        MaxCount = 3 },
            new() { Sid = ContentIds.TreeOfAbundance.Sid,    MaxCount = 2 },
            new() { Sid = ContentIds.LearningStone.Sid,    MaxCount = 5 },

            // ── Hire buildings ───────────────────────────────────────────────
            new() { Sid = ContentIds.HuntsmansCamp.Sid,       MaxCount = 2 },
            new() { Sid = ContentIds.ShadyDen.Sid,            MaxCount = 2 },
            new() { Sid = ContentIds.RandomHire1.Sid,        MaxCount = 6 },
            new() { Sid = ContentIds.RandomHire2.Sid,        MaxCount = 6 },
            new() { Sid = ContentIds.RandomHire3.Sid,        MaxCount = 6 },
            new() { Sid = ContentIds.RandomHire4.Sid,        MaxCount = 6 },
            new() { Sid = ContentIds.RandomHire5.Sid,        MaxCount = 6 },
            new() { Sid = ContentIds.RandomHire6.Sid,        MaxCount = 6 },
            new() { Sid = ContentIds.RandomHire7.Sid,        MaxCount = 6 },

            // ── Combat / encounter buildings ─────────────────────────────────
            new() { Sid = ContentIds.Arena.Sid,                MaxCount = 2 },
            new() { Sid = ContentIds.SacrificialShrine.Sid,   MaxCount = 2 },
            new() { Sid = ContentIds.Chimerologist.Sid,        MaxCount = 2 },
            new() { Sid = ContentIds.Circus.Sid,               MaxCount = 2 },
            new() { Sid = ContentIds.InfernalCirque.Sid,      MaxCount = 2 },
            new() { Sid = ContentIds.FlatteringMirror.Sid,    MaxCount = 2 },
            new() { Sid = ContentIds.FickleShrine.Sid,        MaxCount = 1 },
            new() { Sid = ContentIds.PointOfBalance.Sid,     MaxCount = 3 },

            // ── Special / loot ───────────────────────────────────────────────
            new() { Sid = ContentIds.PandoraBox.Sid,          MaxCount = 4 },

            // ── Map-feature objects (typically 0 = disabled, 99 = unlimited;
            //    we cap at a sensible value so they can occasionally appear) ──
            new() { Sid = ContentIds.RitualPyre.Sid,          MaxCount = 3 },
            new() { Sid = ContentIds.BorealCall.Sid,          MaxCount = 3 },
            new() { Sid = ContentIds.JoustingRange.Sid,       MaxCount = 1 },
            new() { Sid = ContentIds.UnforgottenGrave.Sid,    MaxCount = 1 },
            new() { Sid = ContentIds.PetrifiedMemorial.Sid,   MaxCount = 1 },
            new() { Sid = ContentIds.TheGorge.Sid,            MaxCount = 1 },
        };

        // Every other known building SID gets a conservative default cap so no single
        // structure can flood a zone. Only genuinely repeatable content is exempt:
        // mines (their counts are planned by the economy/mandatory content), loose
        // pickups (items, scrolls), and generator-placed infrastructure.
        var exemptFromDefaultCap = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ContentIds.MineWood.Sid, ContentIds.MineOre.Sid, ContentIds.MineGold.Sid,
            ContentIds.MineCrystals.Sid, ContentIds.MineGemstones.Sid, ContentIds.MineMercury.Sid,
            ContentIds.RandomItemCommon.Sid, ContentIds.RandomItemRare.Sid,
            ContentIds.RandomItemEpic.Sid, ContentIds.RandomItemLegendary.Sid,
            ContentIds.ScrollBox.Sid, ContentIds.EnchantedScrollBox.Sid, ContentIds.MythicScrollBox.Sid,
            ContentIds.RemoteFoothold.Sid, ContentIds.TownGate.Sid,
        };
        var explicitlyLimited = sidLimits
            .Select(l => l.Sid)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var mapping in ContentIds.GetAll())
        {
            if (explicitlyLimited.Contains(mapping.Sid) || exemptFromDefaultCap.Contains(mapping.Sid))
                continue;
            sidLimits.Add(new ContentSidLimit { Sid = mapping.Sid, MaxCount = 2 });
        }

        // Sparse/Classic: buildings must not repeat inside a single zone. The limits are
        // per-zone, so per-player symmetry across the map is unaffected. Pandora boxes are
        // loot rather than a building and keep a small allowance; 0-caps (bans) stay 0.
        // Mandatory content still lifts its own limits below, so explicit counts always win.
        if (settings.Economy != EconomyPreset.Abundant)
        {
            foreach (var limit in sidLimits)
            {
                if (limit.MaxCount > 1)
                    limit.MaxCount = limit.Sid == ContentIds.PandoraBox.Sid ? 2 : 1;
            }
        }

        // Category-wide caps: per-SID limits alone can't stop the "fight creatures,
        // get loot" banks from dominating a zone, because there are ~30 distinct bank
        // SIDs and each one is individually legal. These group limits cap the whole
        // category per zone via includeLists — the same schema the official templates
        // use. Added after the economy pass on purpose: these ARE the anti-spam knob,
        // so they keep their own per-preset values instead of collapsing to 1.
        bool tightEconomy = settings.Economy != EconomyPreset.Abundant;
        sidLimits.Add(new ContentSidLimit
        {
            IncludeLists =
            [
                "basic_content_list_building_resource_banks_tier_1",
                "basic_content_list_building_resource_banks_tier_2",
            ],
            MaxCount = ScaleGroupCap(tightEconomy ? 2 : 3)
        });
        sidLimits.Add(new ContentSidLimit
        {
            IncludeLists = ["basic_content_list_building_guarded_resource_banks_tier_1"],
            MaxCount = ScaleGroupCap(tightEconomy ? 2 : 3)
        });
        sidLimits.Add(new ContentSidLimit
        {
            IncludeLists =
            [
                "basic_content_list_building_guarded_resource_banks_tier_2",
                "basic_content_list_building_guarded_resource_banks_tier_2_no_biome_restriction",
            ],
            MaxCount = ScaleGroupCap(tightEconomy ? 2 : 3)
        });
        sidLimits.Add(new ContentSidLimit
        {
            IncludeLists = ["basic_content_list_building_guarded_resource_banks_tier_3"],
            MaxCount = ScaleGroupCap(tightEconomy ? 1 : 2)
        });
        sidLimits.Add(new ContentSidLimit
        {
            IncludeLists =
            [
                "basic_content_list_building_guarded_units_banks",
                "basic_content_list_building_guarded_units_banks_no_biome_restriction",
                "basic_content_list_building_guarded_units_banks_only_biome_restriction",
            ],
            MaxCount = ScaleGroupCap(tightEconomy ? 2 : 4)
        });
        sidLimits.Add(new ContentSidLimit
        {
            IncludeLists = ["basic_content_list_basic_storage"],
            MaxCount = ScaleGroupCap(tightEconomy ? 2 : 3)
        });

        // If mandatory content contains a SID more times than the default limit,
        // lift that limit so the generated template can legally place all configured items.
        TrimContentCountLimits(settings.ZoneContent.PlayerZoneMandatoryContent, sidLimits);
        TrimContentCountLimits(settings.ZoneContent.LowNeutralMandatoryContent, sidLimits);
        TrimContentCountLimits(settings.ZoneContent.MediumNeutralMandatoryContent, sidLimits);
        TrimContentCountLimits(settings.ZoneContent.HighNeutralMandatoryContent, sidLimits);
        TrimContentCountLimits(settings.ZoneContent.HubZoneMandatoryContent, sidLimits);

        var limits = new List<ContentCountLimit>();

        // Each entry gets its own copy of the limits — sharing one list instance
        // would make a later mutation of one entry silently affect all of them.
        List<ContentSidLimit> CloneSidLimits() =>
            sidLimits.Select(l => new ContentSidLimit
            {
                Sid = l.Sid,
                IncludeLists = l.IncludeLists?.ToList(),
                MaxCount = l.MaxCount
            }).ToList();

        limits.Add(new ContentCountLimit { Name = "content_limits_side", Limits = CloneSidLimits() });
        limits.Add(new ContentCountLimit { Name = "content_limits_side_0_0", PlayerMin = 0, PlayerMax = 0, Limits = CloneSidLimits() });

        for (int a = 1; a <= 5; a++)
            for (int b = a + 1; b <= 6; b++)
                limits.Add(new ContentCountLimit { Name = $"content_limits_side_{a}_{b}", PlayerMin = a, PlayerMax = b, Limits = CloneSidLimits() });

        return limits;
    }
}
}
