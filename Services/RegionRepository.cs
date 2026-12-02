using System.IO;
using System.Reflection;
using System.Text.Json;
using FindYourSim.Models;

namespace FindYourSim.Services;

/// <summary>
/// Auto-discovers ALL embedded global region packs (20 full countries + Global 200+ Travel eSIM)
/// plus any external custom region pack JSONs placed in %AppData%\FindYourSim\regions\.
/// </summary>
public sealed class RegionRepository
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly string[] PriorityOrder =
    {
        "DE", "US", "AT", "CH", "UK",
        "FR", "ES", "IT", "NL", "BE", "PL", "SE", "PT", "IE", "TR",
        "CA", "MX", "AU", "JP", "SG", "GLOBAL"
    };

    private readonly Dictionary<string, RegionPack> _regions = new(StringComparer.OrdinalIgnoreCase);

    public string ExternalRegionsFolder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "FindYourSim",
        "regions");

    public RegionRepository()
    {
        var asm = Assembly.GetExecutingAssembly();
        foreach (var resName in asm.GetManifestResourceNames())
        {
            if (resName.StartsWith("FindYourSim.Data.regions_", StringComparison.OrdinalIgnoreCase) &&
                resName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                LoadEmbeddedRegion(asm, resName);
            }
        }
        LoadExternalRegions();
    }

    public IReadOnlyList<RegionPack> GetAllRegions()
    {
        return _regions.Values
            .OrderBy(r =>
            {
                int idx = Array.IndexOf(PriorityOrder, r.Code.ToUpperInvariant());
                return idx >= 0 ? idx : 999;
            })
            .ThenBy(r => r.Name)
            .ToList();
    }

    public RegionPack? GetRegion(string code) =>
        _regions.TryGetValue(code, out var pack) ? pack : _regions.Values.FirstOrDefault();

    private void LoadEmbeddedRegion(Assembly asm, string resourceName)
    {
        using var stream = asm.GetManifestResourceStream(resourceName);
        if (stream == null) return;

        var pack = JsonSerializer.Deserialize<RegionPack>(stream, JsonOpts);
        if (pack == null || string.IsNullOrWhiteSpace(pack.Code)) return;

        HydrateAndScore(pack);
        _regions[pack.Code] = pack;
    }

    private void LoadExternalRegions()
    {
        try
        {
            if (!Directory.Exists(ExternalRegionsFolder)) return;
            foreach (var file in Directory.GetFiles(ExternalRegionsFolder, "*.json"))
            {
                try
                {
                    var pack = JsonSerializer.Deserialize<RegionPack>(File.ReadAllText(file), JsonOpts);
                    if (pack == null || string.IsNullOrWhiteSpace(pack.Code)) continue;
                    HydrateAndScore(pack);
                    _regions[pack.Code] = pack;
                }
                catch { }
            }
        }
        catch { }
    }

    private static void HydrateAndScore(RegionPack pack)
    {
        var providerMap = pack.Providers.ToDictionary(p => p.Id, StringComparer.OrdinalIgnoreCase);
        var netMap = pack.Networks.ToDictionary(n => n.Id, StringComparer.OrdinalIgnoreCase);

        foreach (var plan in pack.Plans)
        {
            plan.RegionCode = pack.Code;
            if (providerMap.TryGetValue(plan.ProviderId, out var prov))
            {
                if (string.IsNullOrWhiteSpace(plan.ProviderName)) plan.ProviderName = prov.Name;
                if (string.IsNullOrWhiteSpace(plan.ProviderOwner)) plan.ProviderOwner = prov.CorporateOwner;
                if (string.IsNullOrWhiteSpace(plan.OfficialUrl)) plan.OfficialUrl = prov.OfficialUrl;
            }
            if (netMap.TryGetValue(plan.NetworkId, out var net))
            {
                if (string.IsNullOrWhiteSpace(plan.NetworkName)) plan.NetworkName = net.Name;
                if (plan.NetworkQuality <= 0) plan.NetworkQuality = net.QualityScore;
                if (string.IsNullOrWhiteSpace(plan.NetworkPriority) || plan.NetworkPriority == "Standard")
                {
                    if (!string.IsNullOrWhiteSpace(net.PriorityInfo)) plan.NetworkPriority = net.PriorityInfo;
                }
            }
        }

        ScoringEngine.EvaluateRegion(pack);
    }
}
