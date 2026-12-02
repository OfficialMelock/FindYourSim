using System.IO;
using System.Text.Json;
using FindYourSim.Models;

namespace FindYourSim.Services;

/// <summary>
/// Persists user favorites, current tariff spend, custom score weights,
/// tracked contracts (Vertragswächter), theme selection, and live Deep-Search scan history
/// under %AppData%\FindYourSim\.
/// </summary>
public sealed class UserStateStore
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public string AppDataFolder { get; }
    private readonly string _stateFile;
    private readonly string _historyFile;

    public UserAppState State { get; private set; }
    public List<ScanHistoryEntry> History { get; private set; }

    public UserStateStore()
    {
        AppDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "FindYourSim");
        Directory.CreateDirectory(AppDataFolder);

        _stateFile = Path.Combine(AppDataFolder, "user_state.json");
        _historyFile = Path.Combine(AppDataFolder, "history.json");

        State = LoadJson<UserAppState>(_stateFile) ?? new UserAppState();
        History = LoadJson<List<ScanHistoryEntry>>(_historyFile) ?? new List<ScanHistoryEntry>();
    }

    public void SaveState(UserAppState newState)
    {
        State = newState;
        SaveJson(_stateFile, State);
    }

    public List<string> RecordScanAndComputeDiff(ScanHistoryEntry entry)
    {
        var diffs = new List<string>();
        var prev = History.FirstOrDefault(h => string.Equals(h.RegionCode, entry.RegionCode, StringComparison.OrdinalIgnoreCase));

        if (prev != null)
        {
            foreach (var kv in entry.ProviderPrices)
            {
                if (prev.ProviderPrices.TryGetValue(kv.Key, out var oldPrices))
                {
                    var newlySeen = kv.Value.Except(oldPrices, StringComparer.OrdinalIgnoreCase).ToList();
                    if (newlySeen.Count > 0)
                    {
                        diffs.Add($"{kv.Key}: Neues Preis-Signal erkannt ({string.Join(", ", newlySeen.Take(2))})");
                    }
                }
            }
            if (entry.OnlineProviders != prev.OnlineProviders)
            {
                diffs.Add($"Erreichbarkeit: {prev.OnlineProviders} → {entry.OnlineProviders} Anbieter live online");
            }
        }

        History.Insert(0, entry);
        if (History.Count > 40) History = History.Take(40).ToList();
        SaveJson(_historyFile, History);
        return diffs;
    }

    private static T? LoadJson<T>(string path)
    {
        try
        {
            if (!File.Exists(path)) return default;
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonOpts);
        }
        catch
        {
            return default;
        }
    }

    private static void SaveJson<T>(string path, T obj)
    {
        try
        {
            File.WriteAllText(path, JsonSerializer.Serialize(obj, JsonOpts));
        }
        catch
        {
            // Ignore write errors gracefully
        }
    }
}
