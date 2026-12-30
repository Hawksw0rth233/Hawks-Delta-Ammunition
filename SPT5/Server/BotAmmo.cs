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
                return !bool.TryParse(pair[1], out bool enabled) || enabled;
        }
        return true;
    }

    internal static Settings Read(string file) =>
        JsonSerializer.Deserialize<Settings>(File.ReadAllText(file), JsonSerializerOptions.Web)
        ?? throw new InvalidDataException("Empty bot ammunition settings.");

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Some weapon mods register after Peacekeeper. Resolve their filters even with AI off.
            foreach (var round in Catalog.Rounds)
                if (round.Carton != null && templates.Items.ContainsKey(round.Id))
                    Catalog.LinkSlots(templates, round);

            var directory = paths.GetAbsolutePathToModFolder(typeof(BotAmmo).Assembly);
            var settings = Read(Path.Combine(directory, "bot-ammo.json"));
            // Dedicated servers can override the local F12 preference without installing BepInEx.
            var configDir = Path.GetFullPath(Path.Combine(directory, "../../../../BepInEx/config"));
            var cfg = Path.Combine(configDir, "team.aminus.delta-ammo.cfg");
            // The server can start before the updated client imports the previous F12 settings.
            if (!File.Exists(cfg))
                cfg = Path.Combine(configDir, "team.aminus.delta-ammo.effects.cfg");
            if (!(settings.Enabled ?? (!File.Exists(cfg) || LocalSwitch(File.ReadLines(cfg)))))
                return Task.CompletedTask;

            int added = 0;
            foreach (var (name, bot) in bots.Types)
            {
                var role = RoleFor(name);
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

    internal static string? RoleFor(string name) => name.ToLowerInvariant() switch
    {
        "pmcusec" or "pmcbear" or "usec" or "bear" => "Pmc",
        "assault" or "assaultgroup" or "cursedassault" or "marksman" or "crazyassault"
            or "crazyassaultevent" or "infectedassault" => "Scav",
        // Leave scripted non-combatants, tutorials and vehicle weapons alone.
        "civilian" or "gifter" or "assaulttutorial" or "shooterbtr"
            or "infectedcivil" or "infectedlaborant" or "infectedscreamer" => null,
        "exusec" or "exusecfree" or "blackdivision" or "arenafighterevent"
            or "peacemaker" or "sentry" or "skier" or "vsrf" or "vsrfsniper"
            or "tagillahelperagro" or "ravangezryachiyevent" or "infectedpmc"
            or "infectedtagilla" or "spiritspring" or "spiritwinter" => "Boss",
        var s when s.StartsWith("boss") || s.StartsWith("follower")
            || s.StartsWith("pmcbot") || s.StartsWith("sectant") => "Boss",
        _ => null,
    };

    internal static int Add(
        Pool pool,
        string role,
        int tier,
        Settings settings,
        TemplateTable templates
    )
    {
        // The same allocation runs on native inventories and optional APBS working pools.
        double share = role switch { "Pmc" => .18, "Boss" => .23, "Scav" => .12, _ => 0 };
        if (share == 0) return 0;
        var candidates = new Dictionary<string, Dictionary<MongoId, double>>();
        var ids = Catalog.Rounds.Select(r => (MongoId)r.Id).ToHashSet();
        foreach (var round in Catalog.Rounds)
        {
            if (!settings.Rounds.TryGetValue(round.Short, out var rule)
                || tier < rule.MinimumTier || !templates.Items.TryGetValue(round.Id, out var item)
                || item.Properties?.Caliber is not string caliber)
                continue;
            var weight = role switch { "Pmc" => rule.Pmc, "Boss" => rule.Boss, _ => rule.Scav };
            if (!(weight > 0 && weight <= 1)) continue;
            if (!pool.TryGetValue(caliber, out var ammo))
            {
                if (round.Donor != Catalog.Dvc || !templates.Items.ContainsKey(round.Donor)) continue;
                pool[caliber] = ammo = new() { [round.Donor] = 100 };
            }
            double score = 0, total = 0, comparable = 0;
            foreach (var (id, value) in ammo)
            {
                if (ids.Contains(id) || value <= 0 || !templates.Items.TryGetValue(id, out var original)
                    || original.Properties?.PenetrationPower is not { } pen) continue;
                total += value;
                if (pen + 3 >= round.Pen) comparable += value;
                double gap = Math.Abs((double)pen - round.Pen) / 10
                    + Math.Abs((double)(original.Properties.Damage ?? 0) - round.Damage) / 40;
                score += value / (1 + gap * gap);
            }
            if (total <= 0 || comparable <= 0) continue;
            if (!candidates.TryGetValue(caliber, out var choices))
                candidates[caliber] = choices = new();
            choices[round.Id] = weight * score / total * Math.Min(1, 4 * comparable / total);
        }

        int added = 0;
        foreach (var (caliber, choices) in candidates)
        {
            var ammo = pool[caliber];
            double original = ammo.Where(p => !ids.Contains(p.Key) && p.Value > 0).Sum(p => p.Value);
            double sum = choices.Values.Sum();
            // Sparse or poor matches get less. Do not multiply the budget by the number of variants.
            double fraction = share * Math.Min(1, sum / (role == "Scav" ? .02 : .12));
            double budget = original * fraction / (1 - fraction);
            if (sum <= 0 || !double.IsFinite(budget) || budget <= 0) continue;
            foreach (var (id, score) in choices)
                if (score > 0 && ammo.TryAdd(id, budget * score / sum)) added++;
        }
        return added;
    }
}
