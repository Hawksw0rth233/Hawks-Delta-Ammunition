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
    LocationTable locations,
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
        string Jp,
        string? Carton = null, int Pack = 50, int Pellets = 1
    )
    {
        public bool FleaAllowed => Pen < 40;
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
            Carton ?? Mesh switch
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
            Price: 17,
            Level: 4,
            Flea: 2988,
            En: "The projectile contains a small explosive charge that detonates on successive hits.",
            Ch: "弹头内置微型炸药，连续命中便会被引爆",
            Jp: "弾頭に小型の炸薬を内蔵し、連続して命中すると爆発する。"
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
            Price: 14,
            Level: 3,
            Flea: 2674,
            En: "This round uses a heavy projectile with good stopping power and a pronounced cavitation effect. Hits can cause significant impairment, including tinnitus and hearing loss.",
            Ch: "这种子弹使用重弹头，拥有良好的停止作用和空腔效应，被命中后会有明显的身体失能，如耳鸣、听力丧失",
            Jp: "重い弾頭を使用し、高い阻止力と優れた空洞形成効果を持つ。被弾すると耳鳴りや聴力の低下など、身体機能に顕著な障害が生じる。"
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
            Price: 4,
            Level: 2,
            Flea: 764,
            En: "This round uses a heavy projectile with good stopping power and a pronounced cavitation effect. Hits can cause significant impairment, including tinnitus and hearing loss.",
            Ch: "这种子弹使用重弹头，拥有良好的停止作用和空腔效应，被命中后会有明显的身体失能，如耳鸣、听力丧失",
            Jp: "重い弾頭を使用し、高い阻止力と優れた空洞形成効果を持つ。被弾すると耳鳴りや聴力の低下など、身体機能に顕著な障害が生じる。"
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
            Price: 10,
            Level: 4,
            Flea: 1758,
            En: "This variant has a heavier frangible core that causes greater damage to both ballistic protection and unarmored areas.",
            Ch: "此型号弹药的战斗部内包含了更大质量的易碎弹芯，不仅对防弹材料的破坏力更强，对无甲部位也有更强杀伤力",
            Jp: "この弾薬は弾頭内部により重い破砕性の弾芯を備え、防弾材に大きな損傷を与えるほか、装甲に覆われていない部位への殺傷力も高い。"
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
            Flea: 2285,
            En: "This overpressure round uses higher-quality propellant to reduce recoil and greatly slows targets on impact.",
            Ch: "超压弹药使用了更优质的火药，能有效降低武器射击的后座力，同时大幅降低被命中目标的移速",
            Jp: "高品質の発射薬を使用した高圧弾。射撃時の反動を効果的に抑え、命中した相手の移動速度を大幅に低下させる。"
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
            Price: 4,
            Level: 3,
            Flea: 764,
            En: "A round designed specifically for hits to the limbs at the expense of penetration.",
            Ch: "牺牲穿透性能，针对人体四肢特化的弹药",
            Jp: "貫通力を犠牲にし、四肢への攻撃に特化した弾薬。"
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
            Price: 14,
            Level: 4,
            Flea: 2850,
            En: "The lower-grade propellant makes this round cost-effective but increases recoil.",
            Ch: "发射药质量偏低，性价比虽高但会增大后坐力",
            Jp: "発射薬の品質が低く、費用対効果は高いものの反動が大きくなる。"
        ),
        new(
            Source: "37110100001",
            Donor: "59e4d3d286f774176a36250a",
            Mesh: "762x39_887",
            Name: "7.62x39mm LP",
            Short: "LP",
            Damage: 74,
            Pen: 14,
            Armor: 25,
            Velocity: 715,
            Recoil: -3,
            Color: "blue",
            Price: 1,
            Level: 2,
            Flea: 191,
            En: "An inexpensive rifle round with mild recoil. It deals considerable damage to unprotected areas but struggles to penetrate armor.",
            Ch: "价格低廉的步枪弹，射击时后坐力较小，对无防护部位有较强的杀伤力，但很难穿透护甲。",
            Jp: "反動の小さい安価な小銃弾。防具に覆われていない部位には高い殺傷力を発揮するが、アーマーの貫通は難しい。",
            Carton: "props_ammobox_762x39_1342",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37130200001",
            Donor: "6a07208057b2695f9d001e63",
            Mesh: "58x42_931",
            Name: "5.8x42mm DBP87",
            Short: "DBP87",
            Damage: 58,
            Pen: 22,
            Armor: 32,
            Velocity: 820,
            Recoil: -3,
            Color: "blue",
            Price: 1,
            Level: 2,
            Flea: 191,
            En: "An early 5.8mm ball round with mild recoil. It can penetrate light armor but struggles against thicker ballistic plates.",
            Ch: "早期的5.8毫米普通弹，射击时后坐力较小，能够穿透轻型护甲，面对较厚的防弹插板时穿透力不足。",
            Jp: "初期の5.8mm普通弾。反動が小さく、軽装の相手の防具は貫通できるが、厚い防弾プレートには貫通力が足りない。",
            Carton: "props_ammobox_58x42_1340",
            Pack: 30,
            Pellets: 1
        ),
        new(
            Source: "37130300001",
            Donor: "6a07208057b2695f9d001e63",
            Mesh: "58x42_877",
            Name: "5.8x42mm DVP88",
            Short: "DVP88",
            Damage: 55,
            Pen: 33,
            Armor: 39,
            Velocity: 850,
            Recoil: 0,
            Color: "violet",
            Price: 1,
            Level: 3,
            Flea: 191,
            En: "Compared with early 5.8mm ball ammunition, this round has a higher muzzle velocity, penetrates ballistic materials more readily and causes more damage to them.",
            Ch: "相比早期的5.8毫米普通弹，弹头初速有所提高，对防弹材料的穿透力和破坏力也更强。",
            Jp: "初期の5.8mm普通弾に比べて初速が高く、防弾材に対する貫通力と破壊力も向上している。",
            Carton: "props_ammobox_58x42_1340",
            Pack: 30,
            Pellets: 1
        ),
        new(
            Source: "37130400001",
            Donor: "6a07208057b2695f9d001e63",
            Mesh: "58x42_876",
            Name: "5.8x42mm DBP10",
            Short: "DBP10",
            Damage: 53,
            Pen: 40,
            Armor: 44,
            Velocity: 860,
            Recoil: 2,
            Color: "violet",
            Price: 4,
            Level: 3,
            Flea: 764,
            En: "A new generation of 5.8mm general-purpose ammunition that combines high velocity with improved penetration against armor plates. Recoil is slightly heavier.",
            Ch: "新一代5.8毫米通用弹，在保持较高弹速的同时增强了对防弹插板的穿透力，射击时后坐力略有增加。",
            Jp: "高い弾速を維持しつつ、防弾プレートに対する貫通力を高めた新世代の5.8mm汎用弾。射撃時の反動はやや大きくなった。",
            Carton: "props_ammobox_58x42_1340",
            Pack: 30,
            Pellets: 1
        ),
        new(
            Source: "37130400002",
            Donor: "6a07208057b2695f9d001e63",
            Mesh: "58x42_1514",
            Name: "5.8x42mm DBP10 +P",
            Short: "DBP10 +P",
            Damage: 53,
            Pen: 42,
            Armor: 44,
            Velocity: 870,
            Recoil: -10,
            Color: "yellow",
            Price: 5,
            Level: 4,
            Flea: 879,
            En: "This overpressure round uses higher-quality propellant to reduce recoil and greatly slows targets on impact.",
            Ch: "超压弹药使用了更优质的火药，能有效降低武器射击的后座力，同时大幅降低被命中目标的移速",
            Jp: "高品質の発射薬を使用した高圧弾。射撃時の反動を効果的に抑え、命中した相手の移動速度を大幅に低下させる。",
            Carton: "props_ammobox_58x42_1340",
            Pack: 30,
            Pellets: 1
        ),
        new(
            Source: "37140300002",
            Donor: "57a0dfb82459774d3078b56c",
            Mesh: "9x39_1457",
            Name: "9x39mm PAB-7",
            Short: "PAB-7",
            Damage: 60,
            Pen: 32,
            Armor: 39,
            Velocity: 290,
            Recoil: 0,
            Color: "violet",
            Price: 4,
            Level: 3,
            Flea: 764,
            En: "The projectile contains a deformable copper shock element. When successive rounds strike the same area, the tiny cavities left in the tissue by earlier impacts compound the effects of subsequent hits, causing additional damage.",
            Ch: "内置可形变铜质震荡结构，连续命中同一部位时，前序冲击在组织内形成的微小空腔会与后续弹体产生叠加效果造成额外伤害",
            Jp: "内部に変形可能な銅製の衝撃機構を備える。同じ部位に連続して命中すると、先の衝撃で組織内にできた微小な空洞と後続弾の作用が重なり、追加ダメージを与える。",
            Carton: "props_ammobox_9x39_1344",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37150300002",
            Donor: "6529302b8c26af6326029fb7",
            Mesh: "68x51_1500",
            Name: "6.8x51mm PLY-I",
            Short: "PLY-I",
            Damage: 80,
            Pen: 31,
            Armor: 44,
            Velocity: 899,
            Recoil: 0,
            Color: "violet",
            Price: 6,
            Level: 3,
            Flea: 1146,
            En: "A lightweight round with a polymer case. The reduced weight of each cartridge makes it easy to carry large quantities. Recoil decreases with each successive shot during sustained fire.",
            Ch: "聚合物弹壳轻量弹,单发重量更轻,大量携行无负担；连续射击时后坐力逐发递减",
            Jp: "ポリマー薬莢を採用した軽量弾。1発あたりの重量が軽く、大量に携行しても負担が少ない。連続射撃中は1発ごとに反動が小さくなる。",
            Carton: "props_ammobox_68x51_1341",
            Pack: 20,
            Pellets: 1
        ),
        new(
            Source: "37150400002",
            Donor: "6529302b8c26af6326029fb7",
            Mesh: "68x51_1501",
            Name: "6.8x51mm PLY-II",
            Short: "PLY-II",
            Damage: 75,
            Pen: 41,
            Armor: 48,
            Velocity: 905,
            Recoil: 0,
            Color: "yellow",
            Price: 12,
            Level: 4,
            Flea: 2109,
            En: "A lightweight round with a polymer case. The reduced weight of each cartridge makes it easy to carry large quantities. Recoil decreases with each successive shot during sustained fire.",
            Ch: "聚合物弹壳轻量弹,单发重量更轻,大量携行无负担；连续射击时后坐力逐发递减",
            Jp: "ポリマー薬莢を採用した軽量弾。1発あたりの重量が軽く、大量に携行しても負担が少ない。連続射撃中は1発ごとに反動が小さくなる。",
            Carton: "props_ammobox_68x51_1341",
            Pack: 20,
            Pellets: 1
        ),
        new(
            Source: "37150500002",
            Donor: "6529243824cbe3c74a05e5c1",
            Mesh: "68x51_1502",
            Name: "6.8x51mm PLY-III",
            Short: "PLY-III",
            Damage: 70,
            Pen: 50,
            Armor: 52,
            Velocity: 914,
            Recoil: 0,
            Color: "yellow",
            Price: 23,
            Level: 4,
            Flea: 4042,
            En: "A lightweight round with a polymer case. The reduced weight of each cartridge makes it easy to carry large quantities. Recoil decreases with each successive shot during sustained fire.",
            Ch: "聚合物弹壳轻量弹,单发重量更轻,大量携行无负担；连续射击时后坐力逐发递减",
            Jp: "ポリマー薬莢を採用した軽量弾。1発あたりの重量が軽く、大量に携行しても負担が少ない。連続射撃中は1発ごとに反動が小さくなる。",
            Carton: "props_ammobox_68x51_1341",
            Pack: 20,
            Pellets: 1
        ),
        new(
            Source: "37150600001",
            Donor: "6529243824cbe3c74a05e5c1",
            Mesh: "68x51_869",
            Name: "6.8x51mm AP",
            Short: "AP 6.8",
            Damage: 63,
            Pen: 61,
            Armor: 65,
            Velocity: 920,
            Recoil: 9,
            Color: "yellow",
            Price: 28,
            Level: 4,
            Flea: 4921,
            En: "A high-velocity armor-piercing round designed for heavily armored targets. It can penetrate even high-grade armor plates, though recoil is substantial.",
            Ch: "专门用于对付重装目标的高速穿甲弹，即使面对高等级防弹插板也有很强的穿透力，后坐力较大。",
            Jp: "重装の相手を想定した高速徹甲弾。高性能な防弾プレートに対しても優れた貫通力を発揮するが、反動は大きい。",
            Carton: "props_ammobox_68x51_1341",
            Pack: 20,
            Pellets: 1
        ),
        new(
            Source: "37160400002",
            Donor: "5cadf6ddae9215051e1c23b2",
            Mesh: "127x55_1107",
            Name: "12.7x55mm PD12 Duplex",
            Short: "PD12",
            Damage: 58,
            Pen: 40,
            Armor: 8,
            Velocity: 295,
            Recoil: 12,
            Color: "yellow",
            Price: 14,
            Level: 4,
            Flea: 2461,
            En: "A cartridge containing two projectiles. Even when it fails to penetrate Class 5 or higher armor, it can inflict considerable blunt trauma.",
            Ch: "包含两枚弹头的子弹，即使无法穿透五级以上护甲，也可以造成较多的钝伤。",
            Jp: "弾頭を2発収めた弾薬。クラス5以上のアーマーを貫通できなくても、大きな打撲ダメージを与えられる。",
            Carton: "props_ammobox_127x55_1337",
            Pack: 10,
            Pellets: 2
        ),
        new(
            Source: "37190000002",
            Donor: "5e81f423763d9f754677bf2e",
            Mesh: "45_acp_1513",
            Name: ".45 ACP CT",
            Short: "CT .45",
            Damage: 72,
            Pen: 0,
            Armor: 6,
            Velocity: 330,
            Recoil: -4,
            Color: "violet",
            Price: 4,
            Level: 3,
            Flea: 764,
            En: "A round designed specifically for hits to the limbs at the expense of penetration.",
            Ch: "牺牲穿透性能，针对人体四肢特化的弹药",
            Jp: "貫通力を犠牲にし、四肢への攻撃に特化した弾薬。",
            Carton: "props_ammo_817",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37190200001",
            Donor: "5e81f423763d9f754677bf2e",
            Mesh: "45_acp_854",
            Name: ".45 ACP JHP",
            Short: "JHP",
            Damage: 80,
            Pen: 22,
            Armor: 29,
            Velocity: 335,
            Recoil: 0,
            Color: "blue",
            Price: 1,
            Level: 2,
            Flea: 191,
            En: "A jacketed hollow point that expands on contact with soft tissue, widening the wound cavity and dealing considerable damage to unarmored areas.",
            Ch: "采用空尖设计的被甲弹，弹头命中软组织后向外扩张，扩大创腔，对无甲部位有较强的杀伤力。",
            Jp: "軟部組織に命中すると弾頭が外側に広がる被甲式ホローポイント弾。傷口を広げ、防具に覆われていない部位に大きな損傷を与える。",
            Carton: "props_ammo_817",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37220000001",
            Donor: "62330b3ed4dc74626d570b95",
            Mesh: "357_magnum_1108",
            Name: ".357 Magnum #9 Rat Shot",
            Short: "#9",
            Damage: 15,
            Pen: 0,
            Armor: 8,
            Velocity: 360,
            Recoil: -5,
            Color: "blue",
            Price: 2,
            Level: 2,
            Flea: 382,
            En: "A .357 shotshell that fires eight pellets, dealing heavy damage to unarmored areas of the enemy's body.",
            Ch: ".357口径霰弹，发射8枚弹丸，对敌人无护甲防护的部位造成大量伤害。",
            Jp: "8粒の散弾を発射する.357口径の散弾実包。敵の防具に覆われていない部位に大きなダメージを与える。",
            Carton: "props_ammobox_357_1336",
            Pack: 25,
            Pellets: 8
        ),
        new(
            Source: "37230200001",
            Donor: "66a0d1f88486c69fce00fdf6",
            Mesh: "50_ae_836",
            Name: ".50 AE HP",
            Short: "HP",
            Damage: 94,
            Pen: 21,
            Armor: 27,
            Velocity: 455,
            Recoil: 2,
            Color: "violet",
            Price: 2,
            Level: 3,
            Flea: 382,
            En: "A large-caliber hollow point. The cavity in the nose allows the projectile to expand rapidly on impact, giving it considerable stopping power but limited armor penetration.",
            Ch: "大口径空尖弹，弹头前端的空腔使其在命中后迅速扩张，具有很强的停止作用，但穿甲能力有限。",
            Jp: "大口径のホローポイント弾。先端の空洞により着弾時に弾頭が急速に広がるため、阻止力は非常に高いが、装甲貫通力は低い。",
            Carton: "props_ammo_813",
            Pack: 20,
            Pellets: 1
        ),
        new(
            Source: "37250200002",
            Donor: "5d6e68a8a4b9360b6c0d54e2",
            Mesh: "12gauge_825",
            Name: "12/70 GT slug",
            Short: "GT",
            Damage: 186,
            Pen: 22,
            Armor: 45,
            Velocity: 450,
            Recoil: 3,
            Color: "blue",
            Price: 2,
            Level: 2,
            Flea: 382,
            En: "A shotgun shell that concentrates its power in a single large projectile. It inflicts severe damage on unprotected targets but has limited armor penetration.",
            Ch: "单枚大口径弹头集中了整发霰弹的威力，命中无防护目标时能造成严重损伤，穿透护甲的能力较弱。",
            Jp: "一発の大口径弾頭に威力を集中させたスラッグ弾。無防備な相手に大きな損傷を与えるが、アーマーを貫通する力は弱い。",
            Carton: "props_ammo_735",
            Pack: 25,
            Pellets: 1
        ),
        new(
            Source: "37250400003",
            Donor: "5d6e6772a4b936088465b17c",
            Mesh: "12gauge_1212",
            Name: "12/70 Dragon's Breath",
            Short: "Dragon",
            Damage: 22,
            Pen: 0,
            Armor: 5,
            Velocity: 330,
            Recoil: 2,
            Color: "violet",
            Price: 5,
            Level: 3,
            Flea: 955,
            En: "A special incendiary shotgun shell with low penetration that can inflict sustained burn damage.",
            Ch: "霰弹枪的一种特殊燃烧弹，穿透较低，但可造成持续的燃烧伤害",
            Jp: "貫通力は低いものの、継続的な燃焼ダメージを与えられるショットガン用の特殊焼夷弾。",
            Carton: "props_ammo_735",
            Pack: 25,
            Pellets: 8
        ),
        new(
            Source: "37280500001",
            Donor: "5fd20ff893a8961fc660a954",
            Mesh: "300cbj_1173_alt",
            Name: ".300 Blackout TAC-TX",
            Short: "TAC-TX",
            Damage: 51,
            Pen: 50,
            Armor: 62,
            Velocity: 635,
            Recoil: 5,
            Color: "yellow",
            Price: 15,
            Level: 4,
            Flea: 2636,
            En: "A high-powered armor-piercing round with enhanced penetration.",
            Ch: "高威力穿甲弹，具有更强的穿甲能力",
            Jp: "装甲貫通力を高めた高威力の徹甲弾。",
            Carton: "bullets_300ammo_1224",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37120500002",
            Donor: "56dff026d2720bb8668b4567",
            Mesh: "545x39_1380",
            Name: "5.45x39mm BS +P",
            Short: "BS +P",
            Damage: 50,
            Pen: 55,
            Armor: 57,
            Velocity: 855,
            Recoil: 6,
            Color: "yellow",
            Price: 14,
            Level: 4,
            Flea: 2461,
            En: "An overpressure variant of the BS armor-piercing round with a higher muzzle velocity. Hits kick the target’s view sharply upward and briefly slow their movement.",
            Ch: "BS穿甲弹的超压型号，弹速更高，命中时会使目标的视角大幅上抬，并在短时间内降低其移动速度。",
            Jp: "初速を高めたBS徹甲弾の高圧仕様。被弾した相手の視点が大きく跳ね上がり、移動速度が一時的に低下する。",
            Carton: "props_ammobox_545x39_1338",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37130000001",
            Donor: "6a07208057b2695f9d001e63",
            Mesh: "58x42_1379",
            Name: "5.8x42mm DBR30",
            Short: "DBR30",
            Damage: 79,
            Pen: 0,
            Armor: 10,
            Velocity: 815,
            Recoil: -4,
            Color: "blue",
            Price: 2,
            Level: 2,
            Flea: 382,
            En: "A 5.8mm round designed for unprotected areas. It sacrifices much of its penetration to inflict greater damage on soft tissue.",
            Ch: "针对无防护部位特化的5.8毫米弹药，大幅牺牲了弹头的穿透力，换取更强的软组织杀伤效果。",
            Jp: "防具に覆われていない部位に特化した5.8mm弾。貫通力を大幅に犠牲にする代わりに、軟部組織により大きな損傷を与える。",
            Carton: "props_ammobox_58x42_1340",
            Pack: 30,
            Pellets: 1
        ),
        new(
            Source: "37260600001",
            Donor: "5ba26835d4351e0035628ff5",
            Mesh: "46x30_mp7_1381",
            Name: "4.6x30mm Ultra SX",
            Short: "Ultra SX",
            Damage: 31,
            Pen: 60,
            Armor: 49,
            Velocity: 710,
            Recoil: 7,
            Color: "yellow",
            Price: 12,
            Level: 4,
            Flea: 2109,
            En: "A small-caliber, high-velocity armor-piercing round. It excels at penetrating high-grade armor but deals relatively little damage to unarmored areas.",
            Ch: "小口径高速穿甲弹，弹头对高等级护甲有很强的穿透力，但命中无甲部位时造成的伤害较低。",
            Jp: "小口径の高速徹甲弾。高性能なアーマーに対して優れた貫通力を発揮するが、無防備な部位に命中した際のダメージは小さい。",
            Carton: "props_ammobox_46x30_1345",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37230500001",
            Donor: "668fe62ac62660a5d8071446",
            Mesh: "50_ae_1388",
            Name: ".50 AE AP",
            Short: "AP .50",
            Damage: 85,
            Pen: 50,
            Armor: 52,
            Velocity: 480,
            Recoil: 8,
            Color: "yellow",
            Price: 9,
            Level: 4,
            Flea: 1582,
            En: "A large-caliber armor-piercing pistol round. Its high muzzle velocity allows it to defeat a range of armor plates at the cost of increased recoil.",
            Ch: "大口径手枪穿甲弹，弹头具有较高的初速，能够击穿多种防弹插板，射击时的后坐力也随之增大。",
            Jp: "大口径拳銃用の徹甲弾。初速が高く、さまざまな防弾プレートを貫通できるが、その分射撃時の反動も大きい。",
            Carton: "props_ammo_813",
            Pack: 20,
            Pellets: 1
        ),
        new(
            Source: "37250500002",
            Donor: "5d6e68a8a4b9360b6c0d54e2",
            Mesh: "12gauge_1382",
            Name: "12/70 APZ slug",
            Short: "APZ",
            Damage: 142,
            Pen: 50,
            Armor: 69,
            Velocity: 525,
            Recoil: 16,
            Color: "yellow",
            Price: 16,
            Level: 4,
            Flea: 9540,
            En: "A shotgun slug with exceptional armor penetration. Even when it fails to punch through an armor plate, it can severely damage the plate. Recoil is heavy.",
            Ch: "穿甲能力极强的霰弹枪独头弹，即使未能击穿防弹插板，也能对其造成严重破坏，射击时后坐力很大。",
            Jp: "極めて高い貫通力を持つショットガン用スラッグ弾。防弾プレートを貫通できなくても、プレート自体に大きな損傷を与える。反動は非常に大きい。",
            Carton: "props_ammo_735",
            Pack: 25,
            Pellets: 1
        ),
        new(
            Source: "37120400002",
            Donor: "56dff061d2720bb5668b4567",
            Mesh: "545x39_1380",
            Name: "5.45x39mm BT +P",
            Short: "BT +P",
            Damage: 59,
            Pen: 41,
            Armor: 46,
            Velocity: 895,
            Recoil: 5,
            Color: "yellow",
            Price: 10,
            Level: 4,
            Flea: 1758,
            En: "This overpressure round has a denser propellant charge for improved penetration. Hits cause greater upward aim displacement and reduce movement speed.",
            Ch: "超压子弹增加了火药的装填密度，有更好的穿透力，命中目标时增大受击上抬并降低移速。",
            Jp: "発射薬の装填密度を高め、貫通力を向上させた高圧弾。命中時に相手の照準がより大きく跳ね上がり、移動速度も低下する。",
            Carton: "props_ammobox_545x39_1338",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37250400004",
            Donor: "5d6e68a8a4b9360b6c0d54e2",
            Mesh: "12gauge_1382",
            Name: "12/70 APX slug",
            Short: "APX",
            Damage: 169,
            Pen: 41,
            Armor: 62,
            Velocity: 510,
            Recoil: 10,
            Color: "yellow",
            Price: 12,
            Level: 4,
            Flea: 8427,
            En: "A shotgun slug that balances penetration and stopping power. It can defeat medium armor while retaining high damage against unarmored areas.",
            Ch: "兼顾穿透力与停止作用的霰弹枪独头弹，能够击穿中等级别的护甲，同时保留了对无甲部位的高杀伤力。",
            Jp: "貫通力と阻止力を両立したショットガン用スラッグ弾。中程度のアーマーを貫通でき、防具に覆われていない部位にも高い殺傷力を発揮する。",
            Carton: "props_ammo_735",
            Pack: 25,
            Pellets: 1
        ),
        new(
            Source: "37110500002",
            Donor: "59e4d24686f7741776641ac7",
            Mesh: "762x39_1438",
            Name: "7.62x39mm SUB (Tier 5)",
            Short: "SUB T5",
            Damage: 56,
            Pen: 50,
            Armor: 56,
            Velocity: 301,
            Recoil: -6,
            Color: "yellow",
            Price: 14,
            Level: 4,
            Flea: 2461,
            En: "This round uses a heavy projectile with good stopping power and a pronounced cavitation effect. Hits can cause significant impairment, including tinnitus and hearing loss.",
            Ch: "这种子弹使用重弹头，拥有良好的停止作用和空腔效应，被命中后会有明显的身体失能，如耳鸣、听力丧失",
            Jp: "重い弾頭を使用し、高い阻止力と優れた空洞形成効果を持つ。被弾すると耳鳴りや聴力の低下など、身体機能に顕著な障害が生じる。",
            Carton: "bullets_ammobox_1348",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37110400002",
            Donor: "59e4d24686f7741776641ac7",
            Mesh: "762x39_1347",
            Name: "7.62x39mm SUB (Tier 4)",
            Short: "SUB T4",
            Damage: 62,
            Pen: 42,
            Armor: 51,
            Velocity: 301,
            Recoil: -5,
            Color: "yellow",
            Price: 9,
            Level: 4,
            Flea: 1582,
            En: "This round uses a heavy projectile with good stopping power and a pronounced cavitation effect. Hits can cause significant impairment, including tinnitus and hearing loss.",
            Ch: "这种子弹使用重弹头，拥有良好的停止作用和空腔效应，被命中后会有明显的身体失能，如耳鸣、听力丧失",
            Jp: "重い弾頭を使用し、高い阻止力と優れた空洞形成効果を持つ。被弾すると耳鳴りや聴力の低下など、身体機能に顕著な障害が生じる。",
            Carton: "bullets_ammobox_1348",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37300600001",
            Donor: "67dc255ee3028a8b120efc48",
            Mesh: "127x99_1472",
            Name: ".50 BMG M10 RAZOR",
            Short: "M10 RAZOR",
            Damage: 140,
            Pen: 60,
            Armor: 85,
            Velocity: 875,
            Recoil: 5,
            Color: "yellow",
            Price: 33,
            Level: 4,
            Flea: 5800,
            En: "Designed to maximize terminal effects, the projectile combines a copper jacket with a lead core. This design sacrifices penetration for exceptional wounding potential, making it particularly suited to use against personnel and unprotected targets.",
            Ch: "设计理念源于对“终点效应”的极致追求。弹头采用铜质被甲和铅芯复合结构，这种设计牺牲了穿透力，但换来了无与伦比的致伤效果，特别适合用于反人员和反无防护目标作战",
            Jp: "終末効果を極限まで追求して設計された。弾頭は銅製の被甲と鉛芯を組み合わせた構造で、貫通力を犠牲にする代わりに比類のない損傷を与える。特に対人戦闘や無防護の目標に適している。",
            Carton: "bullets_ammobox_50_1352",
            Pack: 10,
            Pellets: 1
        ),
        new(
            Source: "37300600002",
            Donor: "67dc255ee3028a8b120efc48",
            Mesh: "127x99_1473",
            Name: ".50 BMG M3 K-0",
            Short: "M3 K-0",
            Damage: 133,
            Pen: 63,
            Armor: 90,
            Velocity: 887,
            Recoil: 8,
            Color: "yellow",
            Price: 35,
            Level: 4,
            Flea: 6152,
            En: "The projectile has a solid core of high-density tungsten alloy or depleted uranium. Its immense momentum at high velocity translates into a powerful impact that can throw the target off balance, slow their movements or even briefly knock them unconscious.",
            Ch: "核心采用高比重钨合金或贫铀制成的实心弹芯，在高速飞行时巨大的动量会转化为强烈的冲击力，从而导致目标身体失衡、动作迟缓甚至短暂昏迷",
            Jp: "高比重のタングステン合金または劣化ウラン製の中実弾芯を使用。高速飛翔時の大きな運動量が強烈な衝撃に変わり、相手はバランスを崩して動作が鈍くなり、一時的に意識を失うこともある。",
            Carton: "bullets_ammobox_50_1352",
            Pack: 10,
            Pellets: 1
        ),
        new(
            Source: "37120400003",
            Donor: "56dff061d2720bb5668b4567",
            Mesh: "545x39_1460",
            Name: "5.45x39mm BT ST",
            Short: "BT ST",
            Damage: 54,
            Pen: 40,
            Armor: 44,
            Velocity: 880,
            Recoil: 1,
            Color: "violet",
            Price: 8,
            Level: 3,
            Flea: 1528,
            En: "This BT variant uses a special projectile that deals more damage to areas protected by a helmet and delivers a stronger impact than a conventional projectile.",
            Ch: "在原有BT弹药的基础上增加了特殊弹头，对头盔保护部位的杀伤力更强，会比常规弹头造成更强的冲击力",
            Jp: "従来のBT弾に特殊な弾頭を採用したもの。ヘルメットで保護された部位への殺傷力が高く、通常の弾頭よりも強い衝撃を与える。",
            Carton: "props_ammobox_545x39_1338",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37120500003",
            Donor: "56dff026d2720bb8668b4567",
            Mesh: "545x39_1459",
            Name: "5.45x39mm BS ST+",
            Short: "BS ST+",
            Damage: 45,
            Pen: 54,
            Armor: 57,
            Velocity: 830,
            Recoil: 3,
            Color: "yellow",
            Price: 12,
            Level: 4,
            Flea: 2109,
            En: "This BS variant uses a specially reinforced projectile that improves performance against helmets, increases damage to the torso and delivers a more damaging impact.",
            Ch: "在BS弹药基础上加装特殊强化弹头，不仅针对头盔，在对躯干的伤害上也有所提升，对目标的冲击杀伤力也更强",
            Jp: "BS弾に特殊な強化弾頭を採用したもの。ヘルメットに対する効果に加え、胴体へのダメージも増加し、衝撃による殺傷力も高まっている。",
            Carton: "props_ammobox_545x39_1338",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37100300002",
            Donor: "54527a984bdc2d4e668b4567",
            Mesh: "556x45_1461",
            Name: "5.56x45mm M855 APC",
            Short: "M855 APC",
            Damage: 54,
            Pen: 31,
            Armor: 43,
            Velocity: 922,
            Recoil: 0,
            Color: "violet",
            Price: 3,
            Level: 3,
            Flea: 573,
            En: "A copper jacket surrounds a specially treated core that fragments more readily on contact with ballistic materials, increasing the damage it causes.",
            Ch: "此型号弹药采用覆铜来包裹战斗部内经过特殊处理的弹芯，在接触到防弹材料时更容易碎裂从而提高破坏力",
            Jp: "特殊な処理を施した弾芯を銅で覆った弾薬。防弾材に接触すると砕けやすく、より大きな損傷を与える。",
            Carton: "props_ammo_765",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37250400005",
            Donor: "5d6e6911a4b9361bd5780d52",
            Mesh: "12gauge_1382",
            Name: "12/70 DART",
            Short: "DART",
            Damage: 22,
            Pen: 31,
            Armor: 26,
            Velocity: 320,
            Recoil: 3,
            Color: "violet",
            Price: 5,
            Level: 3,
            Flea: 955,
            En: "The dart-shaped projectile causes additional bleeding when it hits an enemy and damages flesh.",
            Ch: "弹头形似飞镖，命中敌人并造成肉伤时会造成额外的流血效果",
            Jp: "ダーツのような形状の弾頭。敵に命中して肉体にダメージを与えると、追加の出血を引き起こす。",
            Carton: "props_ammo_735_ui",
            Pack: 25,
            Pellets: 8
        ),
        new(
            Source: "37260000002",
            Donor: "5ba2678ad4351e44f824b344",
            Mesh: "46x30_1486",
            Name: "4.6x30mm CT",
            Short: "CT 4.6",
            Damage: 43,
            Pen: 0,
            Armor: 6,
            Velocity: 620,
            Recoil: -3,
            Color: "violet",
            Price: 3,
            Level: 3,
            Flea: 573,
            En: "A round designed specifically for hits to the limbs at the expense of penetration.",
            Ch: "牺牲穿透性能，针对人体四肢特化的弹药",
            Jp: "貫通力を犠牲にし、四肢への攻撃に特化した弾薬。",
            Carton: "props_ammobox_46x30_1345",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37260400002",
            Donor: "5ba2678ad4351e44f824b344",
            Mesh: "46x30_1485",
            Name: "4.6x30mm FMJ ST",
            Short: "FMJ ST",
            Damage: 54,
            Pen: 40,
            Armor: 41,
            Velocity: 620,
            Recoil: 2,
            Color: "violet",
            Price: 6,
            Level: 3,
            Flea: 1146,
            En: "A special projectile replaces the standard one, delivering a stronger impact and greater damage to the head at the cost of reduced damage to the abdomen and limbs.",
            Ch: "在原装弹药的基础上改装了特殊弹头，会比常规弹药造成更强的冲击力，对头部的杀伤力更强，但会降低腹部与四肢伤害",
            Jp: "標準弾の弾頭を特殊なものに交換した弾薬。通常弾よりも衝撃が強く、頭部への殺傷力が高い一方、腹部と四肢へのダメージは低下する。",
            Carton: "props_ammobox_46x30_1345",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37260500002",
            Donor: "5ba26835d4351e0035628ff5",
            Mesh: "46x30_1485",
            Name: "4.6x30mm AP ST",
            Short: "AP ST",
            Damage: 44,
            Pen: 51,
            Armor: 46,
            Velocity: 680,
            Recoil: 4,
            Color: "yellow",
            Price: 9,
            Level: 4,
            Flea: 1582,
            En: "A special projectile replaces the standard one, delivering a stronger impact and greater damage to the head at the cost of reduced damage to the abdomen and limbs.",
            Ch: "在原装弹药的基础上改装了特殊弹头，会比常规弹药造成更强的冲击力，对头部的杀伤力更强，但会降低腹部与四肢伤害",
            Jp: "標準弾の弾頭を特殊なものに交換した弾薬。通常弾よりも衝撃が強く、頭部への殺傷力が高い一方、腹部と四肢へのダメージは低下する。",
            Carton: "props_ammobox_46x30_1345",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37210300002",
            Donor: "5cc80f38e4a949001152b560",
            Mesh: "57x28_1631",
            Name: "5.7x28mm HT",
            Short: "HT",
            Damage: 59,
            Pen: 31,
            Armor: 9,
            Velocity: 700,
            Recoil: 0,
            Color: "violet",
            Price: 4,
            Level: 3,
            Flea: 764,
            En: "A soft projectile with a dense metal base expands on impact, spreading the force over a larger area and causing severe blunt trauma.",
            Ch: "采用了软质弹头与高密度金属作为弹底结合的设计，使子弹在命中后弹体扩张从而形成更大的受力面积，利用冲击力造成严重的钝击伤害",
            Jp: "軟らかい弾頭と高密度金属製の弾底を組み合わせた構造。着弾時に弾体が広がって力のかかる面積が増し、衝撃によって深刻な打撲傷を負わせる。",
            Carton: "props_ammobox_57x28_1339",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37210400002",
            Donor: "5cc80f38e4a949001152b560",
            Mesh: "57x28_1632",
            Name: "5.7x28mm HT+",
            Short: "HT+",
            Damage: 56,
            Pen: 41,
            Armor: 10,
            Velocity: 715,
            Recoil: 4,
            Color: "yellow",
            Price: 8,
            Level: 4,
            Flea: 1406,
            En: "An increased charge gives this HT variant a much greater impact effect and improves its performance against advanced shock-absorbing armor.",
            Ch: "在HT弹药基础上提高了弹药装量，大幅提高冲击后效，在对抗高级抗震护甲时会有更好的效果",
            Jp: "HT弾の装薬量を増やし、着弾後の衝撃効果を大幅に高めたもの。衝撃吸収性に優れた高性能アーマーに対してより高い効果を発揮する。",
            Carton: "props_ammobox_57x28_1339",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37170500002",
            Donor: "58dd3ad986f77403051cba8f",
            Mesh: "762x51_1552",
            Name: "7.62x51mm LS",
            Short: "LS",
            Damage: 74,
            Pen: 50,
            Armor: 63,
            Velocity: 1148,
            Recoil: 6,
            Color: "yellow",
            Price: 21,
            Level: 4,
            Flea: 3691,
            En: "A new composite propellant gives the projectile a stronger push, significantly increasing its velocity and improving precision at long range.",
            Ch: "弹壳内填装新型复合火药，对弹头有更强大的推力，能够显著提高弹速，更有利于远距离精确射击",
            Jp: "薬莢に新型の複合発射薬を充填。弾頭を押し出す力が強まり、弾速が大幅に向上するため、遠距離での精密射撃に適している。",
            Carton: "props_ammo_782",
            Pack: 20,
            Pellets: 1
        ),
        new(
            Source: "37280400003",
            Donor: "64b8725c4b75259c590fa899",
            Mesh: "300437_1346_alt",
            Name: ".300 Blackout TIV",
            Short: "TIV",
            Damage: 55,
            Pen: 41,
            Armor: 49,
            Velocity: 640,
            Recoil: 3,
            Color: "yellow",
            Price: 15,
            Level: 4,
            Flea: 2636,
            En: "The projectile contains a small explosive charge that detonates on successive hits.",
            Ch: "弹头内置微型炸药，连续命中便会被引爆",
            Jp: "弾頭に小型の炸薬を内蔵し、連続して命中すると爆発する。",
            Carton: "bullets_ammobox_1439",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37120400004",
            Donor: "56dff061d2720bb5668b4567",
            Mesh: "545x39_1629",
            Name: "5.45x39mm SPALL",
            Short: "SPALL",
            Damage: 52,
            Pen: 41,
            Armor: 70,
            Velocity: 865,
            Recoil: 3,
            Color: "yellow",
            Price: 9,
            Level: 4,
            Flea: 1582,
            En: "The brittle core shatters inside the armor. Fragments lodge between the layers of fibers and clog repair kits, temporarily slowing repairs to helmets and body armor struck by the round.",
            Ch: "脆性弹芯在护甲内碎成碎屑并楔入纤维夹层，阻塞维修套件，被命中的头盔与护甲在一段时间内维修速度会变慢",
            Jp: "脆い弾芯がアーマー内部で砕け、破片が繊維層の間に食い込んで修理キットを詰まらせる。被弾したヘルメットやアーマーは一定時間、修理速度が低下する。",
            Carton: "props_ammobox_545x39_1338",
            Pack: 50,
            Pellets: 1
        ),
        new(
            Source: "37100400003",
            Donor: "54527a984bdc2d4e668b4567",
            Mesh: "556x45_889",
            Name: "5.56x45mm CINDER",
            Short: "CINDER",
            Damage: 49,
            Pen: 40,
            Armor: 43,
            Velocity: 900,
            Recoil: 3,
            Color: "yellow",
            Price: 9,
            Level: 4,
            Flea: 1582,
            En: "The zirconium-based incendiary compound ignites on impact. It sets the target ablaze, dealing continuous damage for several seconds.",
            Ch: "锆基发火剂在撞击时自燃。命中目标后附加灼烧效果，在数秒内造成持续伤害",
            Jp: "ジルコニウム系の発火剤が衝撃で自然発火する。命中した相手を燃焼状態にし、数秒間にわたって継続ダメージを与える。",
            Carton: "props_ammo_765",
            Pack: 50,
            Pellets: 1
        ),
    ];

    internal const string BoxBase = "657023a9126cc4a57d0e17a6";

    private void RegisterBox(Round r, TraderAssort shop, int usdRate)
    {
        int n = r.Pack;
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
                        r.En
                    ),
                    ["ch"] = Text(
                        $"{r.Name} 盒装弹药",
                        r.Ch
                    ),
                    ["jp"] = Text($"{r.Name} 弾薬パック", r.Jp),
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

    internal static (int, int) LinkSlots(TemplateTable templates, Round r)
    {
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
        return (chambers, mags);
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
            p.StackMaxSize = donor.StackMaxSize;
            p.BackgroundColor = r.Color;
            if (r.Pellets > 1)
            {
                p.AmmoType = "buckshot";
                p.ProjectileCount = r.Pellets;
                p.BuckshotBullets = r.Pellets;
            }
            if (r.Short.StartsWith("PLY-")) p.Weight *= .8;
            if (r.Short == "M10 RAZOR") p.HeavyBleedingDelta = .45;
            if (r.Short == "DART") p.LightBleedingDelta = .4;
            if (r.Short == "SPALL") p.Tracer = false;
            if (r.Short is "BCP SUB" or "V SUB")
            {
                p.BulletMassGram = 12.96;
                p.Weight += (12.96 - (donor.BulletMassGram ?? 12.96)) / 1000d;
            }
            var (chambers, mags) = LinkSlots(templates, r);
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
                        StackObjectsCount = r.BoxLimit * r.Pack,
                        BuyRestrictionCurrent = 0,
                        BuyRestrictionMax = r.BoxLimit * r.Pack,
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
        BoxLoot.Register(locations, templates);
        return Task.CompletedTask;
    }
}
