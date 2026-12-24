using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace Hawks.DeltaAmmo;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 20)]
public sealed class Catalog(
    CustomItemService custom,
    TemplateTable templates,
    TradersTable traders,
    SPTarkov.Server.Core.Helpers.Items.ItemHelper itemHelper
) : IOnLoad
{
    internal const string Peacekeeper = "5935c25fb3acc3127c3d8cd9";
    const string Usd = "5696686a4bdc2da3298b456a";
    const string Blackout = "64b8725c4b75259c590fa899";
    const string Nato = "54527ac44bdc2d36668b4567";
    internal const string Dvc = "6a42662fcb506840dd053827";

    internal record Round(
        string Source,
        string Donor,
        string Mesh,
        string Name,
        string Short,
        int Damage,
        int Pen,
        int Armor,
        int Velocity,
        int Recoil,
        string Color,
        int Price,
        int Level,
        int Flea,
        string En,
        string Ch,
        string Jp
    )
    {
        public bool FleaAllowed => Level <= 3;
        public int BoxLimit =>
            Level switch
            {
                2 => 3,
                3 => 2,
                _ => 1,
            };
        public string Id => "df00000000000" + Source;
        public string Box => "df20000000000" + Source;
        public string BoxOffer => "df30000000000" + Source;
        public string Slot => "df40000000000" + Source;
        public string BoxMesh =>
            Mesh switch
            {
                "300cbj_1173" => "bullets_300ammo_1224",
                "300437_1346" or "300437_1437" => "bullets_ammobox_1439",
                "556x45_1462" => "props_ammo_765",
                "9x19_1511" or "9x19_1537" => "props_ammobox_9x19_1343",
                "58x42_1515" => "props_ammobox_58x42_1340",
                _ => throw new InvalidOperationException(Mesh),
            };
        public string Offer => "df10000000000" + Source;
    }

    // Source tiers are mapped to EFT penetration bands. Damage and armor multipliers
    // use CBJ, M855A1 and DVC12 as the respective caliber baselines.
    internal static readonly Round[] Rounds =
    [
        new(
            Source: "37280500003",
            Donor: Blackout,
            Mesh: "300cbj_1173",
            Name: ".300 Blackout TTV",
            Short: "TTV",
            Damage: 55,
            Pen: 51,
            Armor: 57,
            Velocity: 725,
            Recoil: 5,
            Color: "yellow",
            Price: 12,
            Level: 4,
            Flea: 1900,
            En: "A high-penetration .300 Blackout round. Four hits on one target within 3 seconds trigger the active TTV effect. See the ammunition attributes for the current mode.",
            Ch: "高穿透力的 .300 Blackout 特种弹。3 秒内命中同一目标 4 发即可触发 TTV 效果。当前模式见散装弹药属性。",
            Jp: "貫通力の高い.300 Blackout弾。同じ標的に3秒以内に4発命中するとTTV効果が発動する。現在の効果は弾薬の性能欄を参照。"
        ),
        new(
            Source: "37280400002",
            Donor: Blackout,
            Mesh: "300437_1346",
            Name: ".300 Blackout BCP SUB",
            Short: "BCP SUB",
            Damage: 61,
            Pen: 41,
            Armor: 57,
            Velocity: 320,
            Recoil: -5,
            Color: "violet",
            Price: 6,
            Level: 3,
            Flea: 950,
            En: "A heavy subsonic .300 Blackout load. The BCP projectile offers better penetration than the V SUB at the same muzzle velocity. Allow for considerable drop at range. Hits to the head or chest temporarily impair hearing.",
            Ch: "采用重弹头的 .300 Blackout 亚音速弹。BCP 弹头在与 V SUB 相同的初速下具有更强的穿透力。远距离射击时弹道下坠明显。命中头部或胸部时会引起耳鸣，短时间内难以听清周围的动静。",
            Jp: "重量弾頭を用いた.300 Blackout亜音速弾。V SUBと同じ初速ながら、BCP弾頭はより高い貫通力を持つ。遠距離では弾の落下が大きい。頭部または胸部に命中すると耳鳴りが生じ、一時的に周囲の音が聞き取りにくくなる。"
        ),
        new(
            Source: "37280300002",
            Donor: Blackout,
            Mesh: "300437_1437",
            Name: ".300 Blackout V SUB",
            Short: "V SUB",
            Damage: 61,
            Pen: 31,
            Armor: 57,
            Velocity: 320,
            Recoil: -5,
            Color: "blue",
            Price: 3,
            Level: 2,
            Flea: 475,
            En: "An economical .300 Blackout load with a heavy projectile that travels below the speed of sound. Best suited to short engagements against lightly armored targets. Headshots cause temporary ringing in the ears.",
            Ch: "一款较为廉价的 .300 Blackout 重弹头亚音速弹。弹头飞行时不会产生超音速激波，适合在近距离对付轻装目标。命中头部时会引起短暂耳鸣。",
            Jp: "重い弾頭を音速以下で発射する安価な.300 Blackout弾。軽装の相手との近距離戦に向いている。頭部に命中すると一時的に耳鳴りが生じる。"
        ),
        new(
            Source: "37100400002",
            Donor: Nato,
            Mesh: "556x45_1462",
            Name: "5.56x45mm M855A1 APC+",
            Short: "APC+",
            Damage: 54,
            Pen: 44,
            Armor: 54,
            Velocity: 945,
            Recoil: 5,
            Color: "violet",
            Price: 8,
            Level: 4,
            Flea: 1250,
            En: "A 5.56x45mm M855A1 variant with a heavier frangible core. The core breaks up on impact, inflicting more damage on armor plates and exposed tissue alike.",
            Ch: "以 5.56x45 毫米 M855A1 为基础的改型弹。APC+ 换用了质量更大的易碎弹芯，命中时弹芯破裂，既能加剧插板损耗，也能对无防护部位造成更大伤害。",
            Jp: "5.56x45mm M855A1の改良型。重量を増した破砕性の弾芯が着弾時に砕け、装甲板にも防具に覆われていない部位にも大きな損傷を与える。"
        ),
        new(
            Source: "37130500002",
            Donor: Dvc,
            Mesh: "58x42_1515",
            Name: "5.8x42mm DVC12 +P",
            Short: "DVC12 +P",
            Damage: 46,
            Pen: 50,
            Armor: 55,
            Velocity: 872,
            Recoil: -12,
            Color: "yellow",
            Price: 13,
            Level: 4,
            Flea: 2050,
            En: "An overpressure 5.8x42mm DVC12 cartridge. A revised propellant blend softens the kick, making it easier to keep successive shots on target. Hits briefly slow the target and disrupt their aim.",
            Ch: "5.8x42 毫米 DVC12 的超压装药型。改良的发射药配方减轻了射击时的后坐冲击，连续射击时更容易将准星保持在目标上。命中时会使目标短暂减速，并扰乱其瞄准。",
            Jp: "5.8x42mm DVC12の高圧仕様。改良された発射薬により反動が抑えられ、連射時にも照準を維持しやすい。命中した相手の移動速度を一時的に低下させ、照準を乱す。"
        ),
        new(
            Source: "37200000002",
            Donor: "56d59d3ad2720bdb418b4577",
            Mesh: "9x19_1511",
            Name: "9x19mm CT",
            Short: "CT",
            Damage: 54,
            Pen: 0,
            Armor: 33,
            Velocity: 457,
            Recoil: 0,
            Color: "violet",
            Price: 5,
            Level: 3,
            Flea: 790,
            En: "A 9x19mm cartridge designed for unarmored targets. Direct hits to arms and legs deal 1.75 times normal damage. Damage transferred from another body part receives no extra multiplier.",
            Ch: "9×19 毫米四肢特化弹，几乎没有穿透能力。直接命中手臂或腿部时造成 1.75 倍伤害，其他部位转移来的伤害不再加成。",
            Jp: "四肢への命中に特化した9×19mm弾。腕と脚への直撃ダメージが1.75倍になる。ほかの部位からの余剰ダメージには適用されない。"
        ),
        new(
            Source: "37200500002",
            Donor: "5efb0da7a29a85116f6ea05f",
            Mesh: "9x19_1537",
            Name: "9x19mm 7N30",
            Short: "7N30",
            Damage: 40,
            Pen: 50,
            Armor: 47,
            Velocity: 560,
            Recoil: 15,
            Color: "yellow",
            Price: 8,
            Level: 4,
            Flea: 1260,
            En: "A high-penetration 9x19mm cartridge. Inexpensive propellant keeps the cost down at the expense of heavier recoil.",
            Ch: "9×19 毫米高穿透弹。采用廉价发射药降低成本，代价是射击后坐力更大。",
            Jp: "貫通力の高い9×19mm弾。安価な発射薬で製造費を抑えた代わりに反動が大きくなった。"
        ),
    ];

    internal const int BoxSize = 50;
    internal const string BoxBase = "657023a9126cc4a57d0e17a6";

    private void RegisterBox(Round r, TraderAssort shop, int usdRate)
    {
        const int n = BoxSize;
        var price = n * r.Price;
        LocaleDetails Text(string title, string description) =>
            new()
            {
                Name = title,
                ShortName = r.Short,
                Description = description,
            };
        var result = custom.CreateItemFromClone(
            new NewItemFromCloneDetails
            {
                ItemTplToClone = BoxBase,
                NewId = r.Box,
                NewItemName = "hawks_df_box_" + r.Source,
                ParentId = templates.Items[BoxBase].Parent,
                HandbookParentId = templates.Handbook.Items.First(t => t.Id == BoxBase).ParentId,
                HandbookPriceRoubles = price * usdRate,
                FleaPriceRoubles = n * r.Flea,
                AddToHandbook = true,
                AddToFleaPriceDb = true,
                Locales = new()
                {
                    ["en"] = Text(
                        $"{r.Name} ammo pack",
                        $"A factory pack of {n} rounds of {r.Name}. {r.En}"
                    ),
                    ["ch"] = Text(
                        $"{r.Name} 盒装弹药",
                        $"一盒原厂包装的 {r.Name} 弹药，内装 {n} 发。{r.Ch}"
                    ),
                    ["jp"] = Text($"{r.Name} 弾薬パック", $"{r.Name}を{n}発収めた弾薬箱。{r.Jp}"),
                },
            }
        );
        if (!result.Success)
            throw new InvalidDataException(string.Join(", ", result.Errors));
        var template = templates.Items[r.Box];
        var p = template.Properties!;
        p.CanSellOnRagfair = r.FleaAllowed;
        p.Prefab = p.Prefab! with { Path = $"hawks_df_{r.BoxMesh}.bundle" };
        p.BackgroundColor = r.Color;
        var slot = p.StackSlots!.Single();
        slot.Id = r.Slot;
        slot.Parent = r.Box;
        slot.MaxCount = n;
        slot.Properties!.Filters!.Single().Filter = [r.Id];
        var offer = new List<Item>
        {
            new()
            {
                Id = r.BoxOffer,
                Template = r.Box,
                ParentId = "hideout",
                SlotId = "hideout",
                Upd = new()
                {
                    UnlimitedCount = false,
                    StackObjectsCount = r.BoxLimit,
                    BuyRestrictionCurrent = 0,
                    BuyRestrictionMax = r.BoxLimit,
                },
            },
        };
        itemHelper.AddCartridgesToAmmoBox(offer, template);
        if (
            offer.Count != 2
            || offer[1].Template != r.Id
            || offer[1].Upd?.StackObjectsCount != n
            || offer[1].ParentId != r.BoxOffer
            || offer[1].SlotId != "cartridges"
        )
            throw new InvalidDataException($"Invalid carton contents: {r.Name}");
        foreach (var item in offer)
            shop.Items.Add(item);
        shop.BarterScheme[r.BoxOffer] =
        [
            [new() { Template = Usd, Count = price }],
        ];
        shop.LoyalLevelItems[r.BoxOffer] = r.Level;
        Console.WriteLine(
            $"[Hawks Delta] Box {r.Box}: {n} x {r.Id} ({r.Short}) LL{r.Level} USD {r.Price} flea {templates.Prices[r.Id]}/{templates.Prices[r.Box]} enabled {templates.Items[r.Id].Properties!.CanSellOnRagfair}/{p.CanSellOnRagfair}"
        );
    }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var shop = traders.GetTrader(Peacekeeper)!.Assort;
        var usdRate = 136;
        foreach (var sale in shop.Items.Where(x => x.Template == Usd && x.SlotId == "hideout"))
        {
            if (!shop.BarterScheme.TryGetValue(sale.Id, out var scheme))
                continue;
            var cost = scheme.FirstOrDefault()?.FirstOrDefault();
            if (cost?.Template == "5449016a4bdc2d6f028b456f" && cost.Count > 0)
            {
                usdRate = (int)Math.Round((double)cost.Count);
                break;
            }
        }
        foreach (var r in Rounds)
        {
            if (r.Donor == Dvc && !templates.Items.ContainsKey(Dvc))
            {
                Console.WriteLine("[Hawks Delta] No DVC12 template, skipping 5.8x42.");
                continue;
            }
            var category = templates.Handbook.Items.First(t => t.Id == r.Donor).ParentId;
            LocaleDetails Text(string description) =>
                new()
                {
                    Name = r.Name,
                    ShortName = r.Short,
                    Description = description,
                };
            var result = custom.CreateItemFromClone(
                new NewItemFromCloneDetails
                {
                    ItemTplToClone = r.Donor,
                    NewId = r.Id,
                    NewItemName = "hawks_df_" + r.Source,
                    ParentId = templates.Items[r.Donor].Parent,
                    HandbookParentId = category,
                    HandbookPriceRoubles = r.Price * usdRate,
                    FleaPriceRoubles = r.Flea,
                    AddToHandbook = true,
                    AddToFleaPriceDb = true,
                    Locales = new()
                    {
                        ["en"] = Text(r.En),
                        ["ch"] = Text(r.Ch),
                        ["jp"] = Text(r.Jp),
                    },
                }
            );
            if (!result.Success)
                throw new InvalidDataException(string.Join(", ", result.Errors));
            var p = templates.Items[r.Id].Properties!;
            p.CanSellOnRagfair = r.FleaAllowed;
            p.Prefab = p.Prefab! with { Path = $"hawks_df_bullets_{r.Mesh}.bundle" };
            p.Damage = r.Damage;
            p.PenetrationPower = r.Pen;
            p.ArmorDamage = r.Armor;
            p.InitialSpeed = r.Velocity;
            p.AmmoRec = r.Recoil;
            // Keep the donor cartridge weight, adjusting only for the heavier SUB projectile.
            var donor = templates.Items[r.Donor].Properties!;
            p.Weight = donor.Weight;
            p.StackMaxSize = 60;
            p.BackgroundColor = r.Color;
            if (r.Short is "BCP SUB" or "V SUB")
            {
                p.BulletMassGram = 12.96;
                p.Weight += (p.BulletMassGram - donor.BulletMassGram) / 1000d;
            }
            int chambers = 0,
                mags = 0;
            foreach (var item in templates.Items.Values)
            {
                foreach (var slot in item.Properties?.Chambers ?? [])
                foreach (var rule in slot.Properties?.Filters ?? [])
                    if (rule.Filter?.Contains(r.Donor) == true && !rule.Filter.Contains(r.Id))
                    {
                        rule.Filter.Add(r.Id);
                        chambers++;
                    }
                foreach (var slot in item.Properties?.Cartridges ?? [])
                foreach (var rule in slot.Properties?.Filters ?? [])
                    if (rule.Filter?.Contains(r.Donor) == true && !rule.Filter.Contains(r.Id))
                    {
                        rule.Filter.Add(r.Id);
                        mags++;
                    }
            }
            shop.Items.Add(
                new Item
                {
                    Id = r.Offer,
                    Template = r.Id,
                    ParentId = "hideout",
                    SlotId = "hideout",
                    Upd = new()
                    {
                        UnlimitedCount = false,
                        StackObjectsCount = r.BoxLimit * BoxSize,
                        BuyRestrictionCurrent = 0,
                        BuyRestrictionMax = r.BoxLimit * BoxSize,
                    },
                }
            );
            shop.BarterScheme[r.Offer] =
            [
                [new() { Template = Usd, Count = r.Price }],
            ];
            shop.LoyalLevelItems[r.Offer] = r.Level;
            RegisterBox(r, shop, usdRate);
            Console.WriteLine(
                $"[Hawks Delta] {r.Name} {p.Caliber}: {chambers} chambers, {mags} magazines"
            );
        }
        return Task.CompletedTask;
    }
}
