using System.Text.Json.Serialization;

namespace FindYourSim.Models;

public sealed class RegionPack
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("nativeName")]
    public string NativeName { get; set; } = "";

    [JsonPropertyName("continent")]
    public string Continent { get; set; } = "Europa";

    [JsonPropertyName("currencySymbol")]
    public string CurrencySymbol { get; set; } = "€";

    [JsonPropertyName("currencyCode")]
    public string CurrencyCode { get; set; } = "EUR";

    [JsonPropertyName("regulator")]
    public string Regulator { get; set; } = "";

    [JsonPropertyName("coverageMapName")]
    public string CoverageMapName { get; set; } = "";

    [JsonPropertyName("coverageMapUrl")]
    public string CoverageMapUrl { get; set; } = "";

    [JsonPropertyName("coverageNote")]
    public string CoverageNote { get; set; } = "";

    [JsonPropertyName("travelTargetLabel")]
    public string TravelTargetLabel { get; set; } = "Reise-eSIM (USA / Global)";

    [JsonPropertyName("lastCatalogAudit")]
    public string LastCatalogAudit { get; set; } = "2026-12-01";

    [JsonPropertyName("networks")]
    public List<NetworkInfo> Networks { get; set; } = new();

    [JsonPropertyName("liveFeeds")]
    public List<LiveFeedSource> LiveFeeds { get; set; } = new();

    [JsonPropertyName("providers")]
    public List<ProviderInfo> Providers { get; set; } = new();

    [JsonPropertyName("plans")]
    public List<TariffPlan> Plans { get; set; } = new();
}

public sealed class NetworkInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("shortName")]
    public string ShortName { get; set; } = "";

    [JsonPropertyName("color")]
    public string Color { get; set; } = "#38BDF8";

    [JsonPropertyName("qualityScore")]
    public int QualityScore { get; set; } = 85;

    [JsonPropertyName("priorityInfo")]
    public string PriorityInfo { get; set; } = "";

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";
}

public sealed class LiveFeedSource
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("url")]
    public string Url { get; set; } = "";

    [JsonPropertyName("siteUrl")]
    public string SiteUrl { get; set; } = "";
}

public sealed class ProviderInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("corporateOwner")]
    public string CorporateOwner { get; set; } = "";

    [JsonPropertyName("providerType")]
    public string ProviderType { get; set; } = "";

    [JsonPropertyName("networkId")]
    public string NetworkId { get; set; } = "";

    [JsonPropertyName("networkName")]
    public string NetworkName { get; set; } = "";

    [JsonPropertyName("officialUrl")]
    public string OfficialUrl { get; set; } = "";

    [JsonPropertyName("checkUrl")]
    public string CheckUrl { get; set; } = "";

    [JsonPropertyName("legitimacyNote")]
    public string LegitimacyNote { get; set; } = "";

    [JsonPropertyName("verifiedLegit")]
    public bool VerifiedLegit { get; set; } = true;

    // Runtime Live Deep-Search telemetry
    [JsonPropertyName("liveStatus")]
    public string LiveStatus { get; set; } = "pending";

    [JsonPropertyName("liveHttpCode")]
    public int? LiveHttpCode { get; set; }

    [JsonPropertyName("liveLatencyMs")]
    public int? LiveLatencyMs { get; set; }

    [JsonPropertyName("livePageTitle")]
    public string? LivePageTitle { get; set; }

    [JsonPropertyName("liveDetectedPrices")]
    public List<string> LiveDetectedPrices { get; set; } = new();

    [JsonPropertyName("liveDetectedGb")]
    public List<string> LiveDetectedGb { get; set; } = new();

    [JsonPropertyName("liveCheckedAt")]
    public string? LiveCheckedAt { get; set; }

    [JsonPropertyName("liveNote")]
    public string? LiveNote { get; set; }
}

public sealed class TariffPlan
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("regionCode")]
    public string RegionCode { get; set; } = "";

    [JsonPropertyName("providerId")]
    public string ProviderId { get; set; } = "";

    [JsonPropertyName("providerName")]
    public string ProviderName { get; set; } = "";

    [JsonPropertyName("providerOwner")]
    public string ProviderOwner { get; set; } = "";

    [JsonPropertyName("category")]
    public string Category { get; set; } = "sim_only"; // sim_only, sim_phone, prepaid, travel_esim

    [JsonPropertyName("planName")]
    public string PlanName { get; set; } = "";

    [JsonPropertyName("networkId")]
    public string NetworkId { get; set; } = "";

    [JsonPropertyName("networkName")]
    public string NetworkName { get; set; } = "";

    [JsonPropertyName("networkQuality")]
    public int NetworkQuality { get; set; } = 85;

    [JsonPropertyName("networkPriority")]
    public string NetworkPriority { get; set; } = "Standard"; // e.g., "Original-Netz / QCI 6", "MVNO Standard / QCI 8-9", "5G + Vodafone Roaming"

    [JsonPropertyName("roamingInfo")]
    public string RoamingInfo { get; set; } = "EU-Roaming inkl.";

    [JsonPropertyName("monthlyPrice")]
    public decimal MonthlyPrice { get; set; }

    [JsonPropertyName("billingCycleLabel")]
    public string BillingCycleLabel { get; set; } = "Monatlich";

    [JsonPropertyName("billingCycleDays")]
    public int BillingCycleDays { get; set; } = 30;

    [JsonPropertyName("rawCyclePrice")]
    public decimal? RawCyclePrice { get; set; }

    [JsonPropertyName("dataGb")]
    public double DataGb { get; set; }

    [JsonPropertyName("dataLabel")]
    public string DataLabel { get; set; } = "";

    [JsonPropertyName("isUnlimited")]
    public bool IsUnlimited { get; set; }

    [JsonPropertyName("maxSpeedMbps")]
    public int MaxSpeedMbps { get; set; } = 50;

    [JsonPropertyName("has5G")]
    public bool Has5G { get; set; } = true;

    [JsonPropertyName("hasPhysicalSim")]
    public bool HasPhysicalSim { get; set; } = true;

    [JsonPropertyName("hasESim")]
    public bool HasESim { get; set; } = true;

    [JsonPropertyName("hasAllnetFlat")]
    public bool HasAllnetFlat { get; set; } = true;

    [JsonPropertyName("taxesIncluded")]
    public bool TaxesIncluded { get; set; } = true;

    [JsonPropertyName("contractMonths")]
    public int ContractMonths { get; set; }

    [JsonPropertyName("contractLabel")]
    public string ContractLabel { get; set; } = "";

    [JsonPropertyName("setupFee")]
    public decimal SetupFee { get; set; }

    [JsonPropertyName("cashbackBonus")]
    public decimal CashbackBonus { get; set; }

    // Smartphone bundle fields
    [JsonPropertyName("phoneModel")]
    public string? PhoneModel { get; set; }

    [JsonPropertyName("phoneBrand")]
    public string? PhoneBrand { get; set; }

    [JsonPropertyName("phoneRetailValue")]
    public decimal PhoneRetailValue { get; set; }

    [JsonPropertyName("upfrontDevicePrice")]
    public decimal UpfrontDevicePrice { get; set; }

    [JsonPropertyName("bundleTermMonths")]
    public int BundleTermMonths { get; set; } = 24;

    [JsonPropertyName("bundlePromoNote")]
    public string? BundlePromoNote { get; set; }

    // Travel eSIM destination label
    [JsonPropertyName("travelDestination")]
    public string? TravelDestination { get; set; }

    [JsonPropertyName("officialUrl")]
    public string OfficialUrl { get; set; } = "";

    [JsonPropertyName("highlights")]
    public List<string> Highlights { get; set; } = new();

    [JsonPropertyName("caveats")]
    public List<string> Caveats { get; set; } = new();

    [JsonPropertyName("verifiedDate")]
    public string VerifiedDate { get; set; } = "2026-12-01";

    // Computed Economics & Score
    [JsonPropertyName("effectiveMonthlyCost")]
    public decimal EffectiveMonthlyCost { get; set; }

    [JsonPropertyName("totalTermCost")]
    public decimal TotalTermCost { get; set; }

    [JsonPropertyName("pricePerGb")]
    public decimal PricePerGb { get; set; }

    [JsonPropertyName("score")]
    public double Score { get; set; }

    [JsonPropertyName("scorePrice")]
    public double ScorePrice { get; set; }

    [JsonPropertyName("scoreData")]
    public double ScoreData { get; set; }

    [JsonPropertyName("scoreNetwork")]
    public double ScoreNetwork { get; set; }

    [JsonPropertyName("scoreFlex")]
    public double ScoreFlex { get; set; }

    [JsonPropertyName("isStarWinner")]
    public bool IsStarWinner { get; set; }

    [JsonPropertyName("winnerReason")]
    public string? WinnerReason { get; set; }

    // Live Scan Runtime Fields
    [JsonPropertyName("liveStatus")]
    public string LiveStatus { get; set; } = "pending";

    [JsonPropertyName("liveHttpCode")]
    public int? LiveHttpCode { get; set; }

    [JsonPropertyName("liveLatencyMs")]
    public int? LiveLatencyMs { get; set; }

    [JsonPropertyName("liveSnippet")]
    public string? LiveSnippet { get; set; }

    [JsonPropertyName("liveCheckedAt")]
    public string? LiveCheckedAt { get; set; }
}

public sealed class LiveFeedItem
{
    [JsonPropertyName("source")]
    public string Source { get; set; } = "";

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";

    [JsonPropertyName("link")]
    public string Link { get; set; } = "";

    [JsonPropertyName("published")]
    public string Published { get; set; } = "";

    [JsonPropertyName("summary")]
    public string Summary { get; set; } = "";

    [JsonPropertyName("regionCode")]
    public string RegionCode { get; set; } = "";
}

// Persistent local user state (%AppData%\FindYourSim\user_state.json)
public sealed class UserAppState
{
    [JsonPropertyName("theme")]
    public string Theme { get; set; } = "gold"; // gold, carbon, emerald

    [JsonPropertyName("language")]
    public string Language { get; set; } = "de"; // de, en

    [JsonPropertyName("favorites")]
    public List<string> Favorites { get; set; } = new();

    [JsonPropertyName("currentMonthlySpendByRegion")]
    public Dictionary<string, decimal> CurrentMonthlySpendByRegion { get; set; } = new();

    [JsonPropertyName("scoreProfile")]
    public string ScoreProfile { get; set; } = "balanced"; // balanced, budget, network, data, travel, custom

    [JsonPropertyName("customWeights")]
    public ScoreWeights CustomWeights { get; set; } = new();

    [JsonPropertyName("dealAlert")]
    public DealAlertRule DealAlert { get; set; } = new();

    [JsonPropertyName("contracts")]
    public List<TrackedContract> Contracts { get; set; } = new();
}

public sealed class ScoreWeights
{
    [JsonPropertyName("price")]
    public int Price { get; set; } = 40;

    [JsonPropertyName("data")]
    public int Data { get; set; } = 24;

    [JsonPropertyName("network")]
    public int Network { get; set; } = 20;

    [JsonPropertyName("flex")]
    public int Flex { get; set; } = 16;
}

public sealed class DealAlertRule
{
    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = false;

    [JsonPropertyName("maxPrice")]
    public decimal MaxPrice { get; set; } = 12.00m;

    [JsonPropertyName("minGb")]
    public int MinGb { get; set; } = 25;

    [JsonPropertyName("networkId")]
    public string NetworkId { get; set; } = "all";
}

public sealed class TrackedContract
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("regionCode")]
    public string RegionCode { get; set; } = "DE";

    [JsonPropertyName("providerName")]
    public string ProviderName { get; set; } = "";

    [JsonPropertyName("planName")]
    public string PlanName { get; set; } = "";

    [JsonPropertyName("monthlyPrice")]
    public decimal MonthlyPrice { get; set; }

    [JsonPropertyName("startDate")]
    public string StartDate { get; set; } = ""; // yyyy-MM-dd

    [JsonPropertyName("termMonths")]
    public int TermMonths { get; set; } = 24;

    [JsonPropertyName("noticeDays")]
    public int NoticeDays { get; set; } = 30;

    [JsonPropertyName("customerRef")]
    public string CustomerRef { get; set; } = "";
}

public sealed class ScanHistoryEntry
{
    [JsonPropertyName("timestamp")]
    public string Timestamp { get; set; } = "";

    [JsonPropertyName("regionCode")]
    public string RegionCode { get; set; } = "";

    [JsonPropertyName("regionName")]
    public string RegionName { get; set; } = "";

    [JsonPropertyName("totalProviders")]
    public int TotalProviders { get; set; }

    [JsonPropertyName("onlineProviders")]
    public int OnlineProviders { get; set; }

    [JsonPropertyName("verifiedSignals")]
    public int VerifiedSignals { get; set; }

    [JsonPropertyName("wafProviders")]
    public int WafProviders { get; set; }

    [JsonPropertyName("elapsedSec")]
    public double ElapsedSec { get; set; }

    [JsonPropertyName("winnerSimOnly")]
    public string WinnerSimOnly { get; set; } = "";

    [JsonPropertyName("winnerSimPhone")]
    public string WinnerSimPhone { get; set; } = "";

    [JsonPropertyName("winnerPrepaid")]
    public string WinnerPrepaid { get; set; } = "";

    [JsonPropertyName("winnerTravel")]
    public string WinnerTravel { get; set; } = "";

    [JsonPropertyName("providerPrices")]
    public Dictionary<string, List<string>> ProviderPrices { get; set; } = new();
}
