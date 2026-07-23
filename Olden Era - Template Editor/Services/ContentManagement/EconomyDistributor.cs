using System;
using System.Collections.Generic;
using System.Linq;
using Olden_Era___Template_Editor.Models;

namespace OldenEraTemplateEditor.Services.ContentManagement
{
/* Plans the map-wide mine distribution for the Sparse/Classic economy presets.
 *
 * Design goals (economy rebalance):
 *  - Start zones own wood+ore plus a small random selection of rare mines; no player
 *    starts with the full rare set.
 *  - The neutral tiers carry the rest of the rare economy: the outer (Low) zones
 *    collectively hold one each of three rare types, and the remaining type sits one
 *    tier up (Medium, else High) so pushing deeper is always worth a fight.
 *  - When a type's intended tier does not exist it falls back to the weakest available
 *    neutral tier (never a start zone) and is flagged for a map-wide guard boost.
 *  - Gold mines outside start zones are capped at playerCount-1 so they stay contested.
 *  - Medium/High zones additionally receive up to playerCount-1 extra random rares.
 * Abundant returns an empty plan: legacy behavior, all content comes from the defaults. */
public static class EconomyDistributor
{
    /// <summary>
    /// Map-wide guard value applied to every gold mine (via valueOverrides) under the
    /// Sparse/Classic presets. Calibrated against the generator's own guard scale: stronger
    /// than a High neutral city guard (16k) but comparable to a hold-city guard floor (20k).
    /// </summary>
    public const int GoldMineGuardValue = 25000;

    /// <summary>
    /// Guard value for rare mines that had to be demoted into a weaker tier than intended
    /// (no Medium/High zone exists). Applied map-wide per sid, so it also hardens any copy
    /// of that type sitting in a start zone — acceptable for the rare fallback case.
    /// </summary>
    public const int DemotedRareMineGuardValue = 18000;

    public static readonly string[] RareMineSids =
    [
        ContentIds.MineCrystals.Sid,
        ContentIds.MineMercury.Sid,
        ContentIds.MineGemstones.Sid,
        ContentIds.AlchemyLab.Sid,
    ];

    public sealed record MinePlan(
        IReadOnlyDictionary<string, List<string>> StartZoneRares,
        IReadOnlyDictionary<string, List<string>> NeutralZoneMines,
        IReadOnlyList<string> BoostedGuardSids)
    {
        public static readonly MinePlan Empty = new(
            new Dictionary<string, List<string>>(),
            new Dictionary<string, List<string>>(),
            []);
    }

    public static int StartZoneRareCount(EconomyPreset preset) =>
        preset == EconomyPreset.Sparse ? 1 : 2;

    public static MinePlan Plan(
        EconomyPreset preset,
        IReadOnlyList<string> playerLetters,
        IReadOnlyList<(string Letter, NeutralZoneQuality Quality)> neutralZones,
        Random rng)
    {
        if (preset == EconomyPreset.Abundant || playerLetters.Count == 0)
            return MinePlan.Empty;

        // ── Start zones: wood+ore come from the defaults; here we deal the random rares. ──
        var startZoneRares = playerLetters.ToDictionary(l => l, _ => new List<string>());
        int perZone = StartZoneRareCount(preset);
        int slots = perZone * playerLetters.Count;

        // First pass: deal one shuffled copy of each rare type round-robin, spreading the
        // types across players as evenly as possible.
        var firstDeck = Shuffled(RareMineSids, rng);
        for (int i = 0; i < firstDeck.Count && i < slots; i++)
            startZoneRares[playerLetters[i % playerLetters.Count]].Add(firstDeck[i]);

        // Remaining slots: uniform random among the types the zone does not have yet.
        foreach (var letter in playerLetters)
        {
            var zone = startZoneRares[letter];
            while (zone.Count < perZone)
            {
                var candidates = RareMineSids.Where(s => !zone.Contains(s)).ToList();
                zone.Add(candidates[rng.Next(candidates.Count)]);
            }
        }

        var neutralZoneMines = neutralZones.ToDictionary(z => z.Letter, _ => new List<string>());
        var boostedGuardSids = new List<string>();

        var lowZones    = TierLetters(neutralZones, NeutralZoneQuality.Low, rng);
        var mediumZones = TierLetters(neutralZones, NeutralZoneQuality.Medium, rng);
        var highZones   = TierLetters(neutralZones, NeutralZoneQuality.High, rng);

        // ── Neutral rare mines, tiered: three types in the outer Low zones, the remaining
        //    type one tier up. Fallbacks keep every type on the map whenever any neutral
        //    zone exists; a fall *down* the tier ladder flags the type for a guard boost. ──
        var shuffledTypes = Shuffled(RareMineSids, rng);
        var outerTypes = shuffledTypes.Take(3).ToList();
        string nextTierType = shuffledTypes[3];

        var outerTargets = lowZones.Count > 0 ? lowZones : mediumZones.Count > 0 ? mediumZones : highZones;
        for (int i = 0; i < outerTypes.Count && outerTargets.Count > 0; i++)
            neutralZoneMines[outerTargets[i % outerTargets.Count]].Add(outerTypes[i]);

        if (mediumZones.Count > 0)
        {
            neutralZoneMines[mediumZones[0]].Add(nextTierType);
        }
        else if (highZones.Count > 0)
        {
            neutralZoneMines[highZones[0]].Add(nextTierType);
        }
        else if (lowZones.Count > 0)
        {
            // Demoted below its intended tier — compensate with a hard map-wide guard.
            neutralZoneMines[lowZones[0]].Add(nextTierType);
            boostedGuardSids.Add(nextTierType);
        }

        // ── Gold: up to playerCount-1 mines, one per zone, preferring High > Medium > Low. ──
        var goldTargets = neutralZones
            .OrderByDescending(z => (int)z.Quality)
            .ThenBy(_ => rng.Next())
            .Take(Math.Max(0, playerLetters.Count - 1))
            .ToList();
        foreach (var zone in goldTargets)
            neutralZoneMines[zone.Letter].Add(ContentIds.MineGold.Sid);

        // ── Extra rares: up to playerCount-1 in total, one per Medium/High zone,
        //    avoiding a duplicate type inside the same zone. ──
        var extraTargets = Shuffled(mediumZones.Concat(highZones), rng)
            .Take(Math.Max(0, playerLetters.Count - 1));
        foreach (var letter in extraTargets)
        {
            var mines = neutralZoneMines[letter];
            var candidates = RareMineSids.Where(s => !mines.Contains(s)).ToList();
            if (candidates.Count > 0)
                mines.Add(candidates[rng.Next(candidates.Count)]);
        }

        return new MinePlan(startZoneRares, neutralZoneMines, boostedGuardSids);
    }

    private static List<string> TierLetters(
        IReadOnlyList<(string Letter, NeutralZoneQuality Quality)> zones,
        NeutralZoneQuality quality,
        Random rng) =>
        Shuffled(zones.Where(z => z.Quality == quality).Select(z => z.Letter), rng);

    private static List<T> Shuffled<T>(IEnumerable<T> source, Random rng) =>
        [.. source.OrderBy(_ => rng.Next())];
}
}
