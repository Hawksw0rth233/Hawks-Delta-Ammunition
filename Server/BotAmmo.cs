using System.Collections;
using System.Text.Json;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Tables;
using Pool = System.Collections.Generic.Dictionary<
    string,
    System.Collections.Generic.Dictionary<SPTarkov.Server.Core.Models.Common.MongoId, double>
>;

namespace Hawks.DeltaAmmo;

[Injectable(TypePriority = OnLoadOrder.PostLoad + 500)]
public sealed class BotAmmo(
    BotTable bots,
    TemplateTable templates,
    ModHelper paths,
    IServiceProvider services
) : IOnLoad
{
    internal record Weights(int MinimumTier, double Pmc, double Boss, double Scav);

    internal record Settings(bool? Enabled, Dictionary<string, Weights> Rounds);

    internal static bool LocalSwitch(IEnumerable<string> lines)
    {
        bool ai = false;
        foreach (var line in lines.Select(s => s.Trim()))
        {
            if (line.StartsWith('['))
                ai = line == "[AI]";
            if (!ai)
                continue;
            var pair = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair.Length == 2 && pair[0] == "Use Delta ammunition")
                return bool.TryParse(pair[1], out bool enabled) && enabled;
        }
        return false;
    }

    internal static Settings Read(string file) =>
        JsonSerializer.Deserialize<Settings>(File.ReadAllText(file), JsonSerializerOptions.Web)
        ?? throw new InvalidDataException("Empty bot ammunition settings.");

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            var directory = paths.GetAbsolutePathToModFolder(typeof(BotAmmo).Assembly);
            var settings = Read(Path.Combine(directory, "bot-ammo.json"));
            // Dedicated servers can override the local F12 preference without installing BepInEx.
            var configDir = Path.GetFullPath(Path.Combine(directory, "../../../../BepInEx/config"));
            var cfg = Path.Combine(configDir, "team.aminus.delta-ammo.cfg");
            // The server can start before the updated client imports the previous F12 settings.
            if (!File.Exists(cfg))
                cfg = Path.Combine(configDir, "team.aminus.delta-ammo.effects.cfg");
            if (!(settings.Enabled ?? (File.Exists(cfg) && LocalSwitch(File.ReadLines(cfg)))))
                return Task.CompletedTask;

            int added = 0;
            foreach (var (name, bot) in bots.Types)
            {
                var role = name.ToLowerInvariant() switch
                {
                    "pmcusec" or "pmcbear" or "usec" or "bear" => "Pmc",
                    "assault" or "cursedassault" => "Scav",
                    "pmcbot" or "exusec" => "Boss",
                    var s when s.StartsWith("boss") || s.StartsWith("follower") => "Boss",
                    _ => null,
                };
                if (role != null && bot?.BotInventory?.Ammo is Pool pool)
                    added += Add(pool, role, 7, settings, templates);
            }
            Console.WriteLine($"[Hawks Delta] Added {added} bot ammunition weights.");
            var loader = AppDomain
                .CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("ProgressiveBotSystem.Helpers.DataLoader"))
                .FirstOrDefault(t => t != null);
            if (loader != null)
            {
                var instance = services.GetService(loader);
                var live = loader.GetProperty("AllTierDataDirty")?.GetValue(instance);
                var count = AddTiers(live, settings, templates);
                Console.WriteLine($"[Hawks Delta] Added {count} APBS tier weights.");
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[Hawks Delta] Bot ammunition configuration: {ex.Message}");
        }
        return Task.CompletedTask;
    }

    internal static int AddTiers(object? live, Settings settings, TemplateTable templates)
    {
        // APBS owns the original tables. Only extend its working copy for this server session.
        if (live?.GetType().GetProperty("Tiers")?.GetValue(live) is not IDictionary tiers)
            throw new InvalidDataException("APBS runtime tiers are unavailable.");
        int added = 0;
        foreach (DictionaryEntry entry in tiers)
        {
            var ammo = entry.Value?.GetType().GetProperty("AmmoData")?.GetValue(entry.Value);
            foreach (var role in new[] { "Pmc", "Boss", "Scav" })
                if (ammo?.GetType().GetProperty(role + "Ammo")?.GetValue(ammo) is Pool pool)
                    added += Add(pool, role, (int)entry.Key, settings, templates);
        }
        return added;
    }

    internal static int Add(
        Pool pool,
        string role,
        int tier,
        Settings settings,
        TemplateTable templates
    )
    {
        int added = 0;
        foreach (var round in Catalog.Rounds)
        {
            if (
                !settings.Rounds.TryGetValue(round.Short, out var rule)
                || tier < rule.MinimumTier
                || !templates.Items.TryGetValue(round.Id, out var item)
                || item.Properties?.Caliber is not string caliber
            )
                continue;
            double ratio = role switch
            {
                "Pmc" => rule.Pmc,
                "Boss" => rule.Boss,
                "Scav" => rule.Scav,
                _ => 0,
            };
            if (ratio <= 0 || ratio > 1)
                continue;
            if (!pool.TryGetValue(caliber, out var ammo))
            {
                // APBS ships without a 5.8x42 pool. Keep standard DVC12 available alongside +P.
                if (round.Donor != Catalog.Dvc || !templates.Items.ContainsKey(round.Donor))
                    continue;
                pool[caliber] = ammo = new() { [round.Donor] = 100 };
            }
            // Respect empty pools and the relative weights in custom presets.
            if (ammo.Count == 0)
                continue;
            var baseline = ammo.GetValueOrDefault(round.Donor);
            if (baseline <= 0)
                baseline = ammo.Where(pair => !Catalog.Rounds.Any(r => r.Id == pair.Key.ToString()))
                    .Select(pair => pair.Value)
                    .DefaultIfEmpty()
                    .Max();
            if (baseline > 0 && ammo.TryAdd(round.Id, baseline * ratio))
                added++;
        }
        return added;
    }
}
