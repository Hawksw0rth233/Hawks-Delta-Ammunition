using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace Hawks.DeltaAmmo;

internal sealed class BoxLoot
{
    internal record Link(MongoId Reference, MongoId Box, float Share);

    // At default weight each vanilla carton keeps at least 75% of its weight. Only its own
    // same-caliber alternatives split the rest, adjusted for value and pack size.
    internal static readonly Link[] Links =
    [
        new("648985c074a806211e4fb682", "df2000000000037280500003", 0.1171f), // AP -> TTV
        new("648985c074a806211e4fb682", "df2000000000037280500001", 0.1329f), // AP -> TAC-TX
        new("657023a9126cc4a57d0e17a6", "df2000000000037280400002", 0.12737f), // CBJ -> BCP SUB
        new("657023a9126cc4a57d0e17a6", "df2000000000037280400003", 0.12263f), // CBJ -> TIV
        new("657023bebfc87b3a34093207", "df2000000000037280300002", 0.18043f), // BCP FMJ -> V SUB
        new("657024e3c5d7d4cb4d07856a", "df2000000000037100400002", 0.23275f), // M855A1 -> APC+
        new("6a9961ddbdde1672b805514a", "df2000000000037130500002", 0.16287f), // DVC12 -> DVC12 +P
        new("5c1127bdd174af44217ab8b9", "df2000000000037200000002", 0.13184f), // RIP -> CT
        new("648987d673c462723909a151", "df2000000000037200500002", 0.11131f), // PBP -> 7N30
        new("64acea2c03378853630da53e", "df2000000000037110100001", 0.1081f), // HP -> LP
        new("6a9961d053d704c9d005660e", "df2000000000037130200001", 0.09287f), // DBX95 -> DBP87
        new("6a9961d053d704c9d005660e", "df2000000000037130300001", 0.09287f), // DBX95 -> DVP88
        new("6a9961d053d704c9d005660e", "df2000000000037130000001", 0.06426f), // DBX95 -> DBR30
        new("6a99617d17c4dda0010df334", "df2000000000037130400001", 0.16253f), // DBP191 -> DBP10
        new("6a99617d17c4dda0010df334", "df2000000000037130400002", 0.08747f), // DBP191 -> DBP10 +P
        new("657025dfcfc010a0f5006a3b", "df2000000000037140300002", 0.14131f), // SPP -> PAB-7
        new("67600a42b32eb5d23e0eb459", "df2000000000037150300002", 0.247f), // FMJ -> PLY-I
        new("67600a516f01341c9106ab4c", "df2000000000037150400002", 0.11522f), // Hybrid -> PLY-II
        new("67600a516f01341c9106ab4c", "df2000000000037150500002", 0.09135f), // Hybrid -> PLY-III
        new("67600a516f01341c9106ab4c", "df2000000000037150600001", 0.04343f), // Hybrid -> AP 6.8
        new("648983d6b5a2df1c815a04ec", "df2000000000037160400002", 0.20105f), // PS12B -> PD12
        new("65702414c5d7d4cb4d078555", "df2000000000037190000002", 0.21755f), // RIP -> CT .45
        new("6570240ecfc010a0f50069f2", "df2000000000037190200001", 0.25f), // FMJ -> JHP
        new("657023e31419851aef03e6ee", "df2000000000037220000001", 0.16569f), // HP -> #9
        new("67600a0e84e242067d0dc4cd", "df2000000000037230200001", 0.20278f), // Hawk JSP -> HP
        new("657024581419851aef03e700", "df2000000000037250200002", 0.10757f), // Poleva-6u -> GT
        new("6570243bbfc87b3a3409321f", "df2000000000037250400003", 0.12767f), // Magnum -> Dragon
        new("57372bd3245977670b7cd243", "df2000000000037120500002", 0.11611f), // BS -> BS +P
        new("57372bd3245977670b7cd243", "df2000000000037120500003", 0.13389f), // BS -> BS ST+
        new("6489870774a806211e4fb685", "df2000000000037260600001", 0.09074f), // AP SX -> Ultra SX
        new("6489870774a806211e4fb685", "df2000000000037260500002", 0.15926f), // AP SX -> AP ST
        new("676009ed8f1fee08740f9479", "df2000000000037230500001", 0.11028f), // FMJ -> AP .50
        new("64898838d5b4df6140000a20", "df2000000000037250500002", 0.09038f), // AP-20 -> APZ
        new("64898838d5b4df6140000a20", "df2000000000037250400004", 0.15962f), // AP-20 -> APX
        new("64898602f09d032aa9399d56", "df2000000000037120400002", 0.07836f), // 7N40 -> BT +P
        new("64898602f09d032aa9399d56", "df2000000000037120400003", 0.0886f), // 7N40 -> BT ST
        new("64898602f09d032aa9399d56", "df2000000000037120400004", 0.08304f), // 7N40 -> SPALL
        new("64acea16c4eda9354b0226b0", "df2000000000037110500002", 0.10472f), // BP -> SUB T5
        new("64ace9f9c4eda9354b0226aa", "df2000000000037110400002", 0.12831f), // PP -> SUB T4
        new("68e915cf55ba5bd1c6083a32", "df2000000000037300600001", 0.13781f), // M33 -> M10 RAZOR
        new("68e915cf55ba5bd1c6083a32", "df2000000000037300600002", 0.11219f), // M33 -> M3 K-0
        new("5447ac644bdc2d6c208b4567", "df2000000000037100300002", 0.20003f), // M855 -> M855 APC
        new("65702474bfc87b3a34093226", "df2000000000037250400005", 0.20954f), // Flechette -> DART
        new("657024c81419851aef03e712", "df2000000000037260000002", 0.0844f), // Action SX -> CT 4.6
        new("657024cecfc010a0f5006a0a", "df2000000000037260400002", 0.22916f), // FMJ SX -> FMJ ST
        new("657025161419851aef03e718", "df2000000000037210300002", 0.23002f), // L191 -> HT
        new("648986bbc827d4637f01791e", "df2000000000037210400002", 0.17908f), // SS190 -> HT+
        new("6769b8e3c1a1466c850658a8", "df2000000000037170500002", 0.19035f), // M80A1 -> LS
        new("657024ecc5d7d4cb4d07856d", "df2000000000037100400003", 0.18051f), // M856A1 -> CINDER
    ];

    internal static bool Enabled(IEnumerable<string> lines)
    {
        bool section = false;
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.StartsWith('[')) section = line == "[Loot]";
            if (!section) continue;
            var pair = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair.Length == 2 && pair[0] == "Spawn Delta ammo boxes" &&
                bool.TryParse(pair[1], out bool enabled)) return enabled;
        }
        return true;
    }

    internal static void Register(LocationTable locations, TemplateTable templates)
    {
        var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(typeof(Catalog).Assembly.Location)!,
            "../../../../BepInEx/config/team.aminus.delta-ammo.cfg"));
        var lines = File.Exists(path) ? File.ReadAllLines(path) : Array.Empty<string>();
        int percent = 100;
        bool lootSection = false;
        foreach (var raw in lines)
        {
            var line = raw.Trim();
            if (line.StartsWith('[')) lootSection = line == "[Loot]";
            if (!lootSection) continue;
            var pair = line.Split('=', 2, StringSplitOptions.TrimEntries);
            if (pair.Length == 2 && pair[0] == "Ammo box weight percent" && int.TryParse(pair[1], out var value))
                percent = Math.Clamp(value, 0, 300);
        }
        if (!Enabled(lines) || percent == 0)
        {
            Console.WriteLine("[Hawks Delta] Map ammo boxes disabled.");
            return;
        }
        var loot = new BoxLoot(Links.Where(x => templates.Items.ContainsKey(x.Box)
            && templates.Items.ContainsKey(x.Reference))
            .Select(x => x with { Share = x.Share * (percent / 100f) }));
        foreach (var location in locations.GetDictionary().Values.Distinct<Location>(ReferenceEqualityComparer.Instance))
        {
            location.LooseLoot?.AddTransformer(loot.Loose);
            location.StaticLoot?.AddTransformer(loot.Containers);
        }
        Console.WriteLine($"[Hawks Delta] {loot.boxes.Count} map ammo boxes enabled.");
    }

    private readonly Dictionary<MongoId, Link[]> byReference;
    private readonly HashSet<MongoId> boxes;
    internal BoxLoot(IEnumerable<Link> matches)
    {
        byReference = matches.GroupBy(x => x.Reference).ToDictionary(g => g.Key, g => g.ToArray());
        boxes = byReference.Values.SelectMany(x => x).Select(x => x.Box).ToHashSet();
    }

    internal Dictionary<MongoId, StaticLootDetails>? Containers(Dictionary<MongoId, StaticLootDetails>? loot)
    {
        if (loot == null) return null;
        foreach (var pool in loot.Values)
        {
            if (pool.ItemDistribution == null || pool.ItemDistribution.Any(x => boxes.Contains(x.Tpl))) continue;
            var rows = new List<ItemDistribution>();
            foreach (var row in pool.ItemDistribution)
            {
                if (row.RelativeProbability is not > 0 || !byReference.TryGetValue(row.Tpl, out var group))
                {
                    rows.Add(row);
                    continue;
                }
                var remaining = row.RelativeProbability.Value;
                foreach (var link in group)
                {
                    var weight = row.RelativeProbability.Value * link.Share;
                    remaining -= weight;
                    rows.Add(row with { Tpl = link.Box, RelativeProbability = weight });
                }
                rows.Add(row with { RelativeProbability = remaining });
            }
            pool.ItemDistribution = rows;
        }
        return loot;
    }

    internal LooseLoot? Loose(LooseLoot? loot)
    {
        if (loot?.Spawnpoints == null) return loot;
        foreach (var point in loot.Spawnpoints)
        {
            var items = point.Template?.Items;
            if (items == null || point.ItemDistribution == null ||
                !items.Any(x => byReference.ContainsKey(x.Template)) || items.Any(x => boxes.Contains(x.Template))) continue;
            var roots = items.Where(x => x.ComposedKey != null && string.IsNullOrEmpty(x.ParentId)
                && byReference.ContainsKey(x.Template)).ToLookup(x => x.ComposedKey);
            var pool = items.ToList();
            var rows = new List<LooseLootItemDistribution>();
            foreach (var row in point.ItemDistribution)
            {
                var original = row.ComposedKey?.Key == null ? null : roots[row.ComposedKey.Key].FirstOrDefault();
                if (original == null || row.RelativeProbability is not > 0)
                {
                    rows.Add(row);
                    continue;
                }
                var remaining = row.RelativeProbability.Value;
                foreach (var link in byReference[original.Template])
                {
                    // LocationLootGenerator fills AMMO_BOX from the new template's StackSlots.
                    var id = new MongoId();
                    var key = id.ToString();
                    pool.Add(original with
                    {
                        Id = id,
                        Template = link.Box,
                        ComposedKey = key,
                        Upd = new() { StackObjectsCount = 1 }
                    });
                    var weight = row.RelativeProbability.Value * link.Share;
                    remaining -= weight;
                    rows.Add(row with { ComposedKey = row.ComposedKey! with { Key = key }, RelativeProbability = weight });
                }
                rows.Add(row with { RelativeProbability = remaining });
            }
            point.Template!.Items = pool;
            point.ItemDistribution = rows;
        }
        return loot;
    }
}
