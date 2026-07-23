using OldenEraTemplateEditor.Models;
namespace Olden_Era___Template_Editor.Models
{
    public class TournamentRules
    {
        public bool Enabled { get; set; } = false;
        public int FirstTournamentDay { get; set; } = 14;
        public int Interval { get; set; } = 7;
        public int PointsToWin { get; set; } = 2;
        public bool SaveArmy { get; set; } = true;
    }
    public class GladiatorArenaRules
    {
        public bool Enabled { get; set; } = false;
        public int DaysDelayStart { get; set; } = 30;
        public int CountDay { get; set; } = 3;
    }

    public class GameEndConditions
    {
        public string VictoryCondition { get; set; } = "win_condition_1";
        public bool LostStartCity { get; set; } = false;
        public int LostStartCityDay { get; set; } = 3;
        public bool LostStartHero { get; set; } = false;
        public bool CityHold { get; set; } = false;
        public int CityHoldDays { get; set; } = 6;
    }

    public class HeroSettings
    {
        public int HeroCountMin { get; set; } = 4;
        public int HeroCountMax { get; set; } = 8;
        public int HeroCountIncrement { get; set; } = 1;
    }

    public class AdvancedSettings
    {
        public bool Enabled { get; set; } = false;
        public int NeutralLowNoCastleCount { get; set; } = 0;
        public int NeutralLowCastleCount { get; set; } = 0;
        public int NeutralMediumNoCastleCount { get; set; } = 0;
        public int NeutralMediumCastleCount { get; set; } = 0;
        public int NeutralHighNoCastleCount { get; set; } = 0;
        public int NeutralHighCastleCount { get; set; } = 0;
        public double PlayerZoneSize { get; set; } = 1.0;
        public double NeutralZoneSize { get; set; } = 1.0;
        public double GuardRandomization { get; set; } = 0.05;
    }
    public class ZoneConfiguration
    {
        public int NeutralZoneCount { get; set; } = 0;
        public int PlayerZoneCastles { get; set; } = 1;
        public int NeutralZoneCastles { get; set; } = 1;
        public bool SpawnAbandonedOutposts { get; set; } = false;
        public int ResourceDensityPercent { get; set; } = 100;
        public int StructureDensityPercent { get; set; } = 100;
        public int NeutralStackStrengthPercent { get; set; } = 100;
        public int BorderGuardStrengthPercent { get; set; } = 100;
        public double HubZoneSize { get; set; } = 1.0;
        public int HubZoneCastles { get; set; } = 0;
        public AdvancedSettings Advanced { get; set; } = new AdvancedSettings();
    }

    public class ZoneContent
    {
        public List<ContentItem> PlayerZoneMandatoryContent { get; set; } = new List<ContentItem>();
        public List<ContentItem> LowNeutralMandatoryContent { get; set; } = new List<ContentItem>();
        public List<ContentItem> MediumNeutralMandatoryContent { get; set; } = new List<ContentItem>();
        public List<ContentItem> HighNeutralMandatoryContent { get; set; } = new List<ContentItem>();
        public List<ContentItem> HubZoneMandatoryContent { get; set; } = new List<ContentItem>();
    }

    public class GeneratorSettings
    {
        public string TemplateName { get; set; } = "Custom Template";
        public string GameMode { get; set; } = "Classic";
        public bool SingleHeroMode { get; set; } = false;
        public int PlayerCount { get; set; } = 2;
        public int MapSize { get; set; } = 160;
        public HeroSettings HeroSettings { get; set; } = new HeroSettings();
        
        public bool NoDirectPlayerConnections { get; set; } = false;
        public bool RandomPortals { get; set; } = false;
        public int MaxPortalConnections { get; set; } = 32;
        public bool SpawnRemoteFootholds { get; set; } = true;
        public bool GenerateRoads { get; set; } = true;
        public bool MatchPlayerCastleFactions { get; set; } = false;
        public bool PlayerStartsWithCastles { get; set; } = false;
        public int MinNeutralZonesBetweenPlayers { get; set; } = 0;
        public MapTopology Topology { get; set; } = MapTopology.Balanced;
        public ZoneConfiguration ZoneCfg { get; set; } = new ZoneConfiguration();
        public int FactionLawsExpPercent { get; set; } = 100;
        public int AstrologyExpPercent { get; set; } = 100;
        public string BannedItems { get; set; } = "";
        public string BannedMagics { get; set; } = "";
        public string ValueOverridesText { get; set; } = "";
        // Abundant preserves the pre-preset behavior, so settings built without the UI
        // (tests, older callers) generate exactly what they did before this option existed.
        public EconomyPreset Economy { get; set; } = EconomyPreset.Abundant;
        public System.Collections.Generic.List<OldenEraTemplateEditor.Models.BonusEntry> Bonuses { get; set; } = new List<OldenEraTemplateEditor.Models.BonusEntry>();
        public ZoneContent ZoneContent { get; set; } = new ZoneContent();
        public GameEndConditions GameEndConditions { get; set; } = new GameEndConditions();
        public GladiatorArenaRules GladiatorArenaRules { get; set; } = new GladiatorArenaRules();
        public TournamentRules TournamentRules { get; set; } = new TournamentRules();
    }

    public enum NeutralZoneQuality
    {
        Low,
        Medium,
        High
    }

    /// <summary>
    /// Controls how generous the map economy is.
    /// Abundant reproduces the legacy behavior: every zone tier carries a full mine set
    /// and every building category repeats in every tier.
    /// Classic/Sparse make rare mines and gold contested: start zones get wood+ore plus a
    /// couple of random rares, gold is capped map-wide and heavily guarded, and each zone
    /// tier keeps a distinct building identity instead of duplicating the previous tier.
    /// </summary>
    public enum EconomyPreset
    {
        Sparse,
        Classic,
        Abundant
    }
}
