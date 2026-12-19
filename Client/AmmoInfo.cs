using System.Collections;
using System.Linq;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace Hawks.DeltaAmmo.Client
{
    internal static class AmmoInfo
    {
        private enum Effect
        {
            LightBleed,
            HeavyBleed,
            Hearing,
            Slow,
            Flinch,
        }

        private static string Text(string en, string ch, string jp)
        {
            switch (LocalizationManager.Instance.Culture)
            {
                case "ch":
                case "zh":
                case "zh-cn":
                    return ch;
                case "jp":
                case "ja":
                    return jp;
                default:
                    return en;
            }
        }

        internal static IEnumerator Register(ManualLogSource log)
        {
            yield return new WaitUntil(() =>
                Singleton<ItemFactory>.Instantiated
                && Singleton<ItemFactory>.Instance.ItemTemplates?.Count > 0
            );
            var templates = Singleton<ItemFactory>.Instance.ItemTemplates;
            foreach (string id in new[] { Rules.Ttv, Rules.Bcp, Rules.VSub, Rules.Dvc })
            {
                if (!templates.TryGetValue(id, out var item) || !(item is AmmoTemplate ammo))
                    continue;
                if (id == Rules.Ttv)
                    TtvMode.Ammo = ammo;
                Add(ammo, id);
                log.LogInfo("Registered EFT ammo qualities for " + id);
            }
        }

        internal static void Add(AmmoTemplate ammo, string id)
        {
            var attributes = ammo.GetCachedReadonlyQualities();
            void Row(Effect key, float number, System.Func<string> label, System.Func<string> value)
            {
                if (attributes.Any(a => Equals(a.Id, key)))
                    return;
                ammo.SafelyAddQualityToList(
                    new ItemAttribute(key)
                    {
                        Name = key.ToString(),
                        DisplayNameFunc = label,
                        Base = () =>
                            key == Effect.HeavyBleed && TtvMode.Explosive ? TtvMode.Damage : number,
                        DisplayType = () => EItemAttributeDisplayType.Compact,
                        // FullStringValue is a row-wide tooltip. Keep its empty EFT default.
                        StringValue = value,
                    }
                );
            }
            switch (id)
            {
                case Rules.Ttv:
                    Row(
                        Effect.LightBleed,
                        4,
                        () =>
                            TtvMode.Explosive
                                ? Text("Explosive hits", "命中引爆", "命中時に爆発")
                                : Text(
                                    "Light bleed on hit",
                                    "命中部位轻微出血",
                                    "命中部位の軽度出血"
                                ),
                        () => Text("4 hits / 3 s", "3 秒内 4 发", "3秒以内に4発")
                    );
                    Row(
                        Effect.HeavyBleed,
                        8,
                        () =>
                            TtvMode.Explosive
                                ? Text(
                                    "Blast damage / radius",
                                    "爆炸伤害 / 半径",
                                    "爆発ダメージ / 半径"
                                )
                                : Text(
                                    "Heavy bleed on hit",
                                    "命中部位大出血",
                                    "命中部位の重度出血"
                                ),
                        () =>
                            TtvMode.Explosive
                                ? $"{TtvMode.Damage:0.##} / 2 m"
                                : Text("8 hits / 6 s", "6 秒内 8 发", "6秒以内に8発")
                    );
                    break;
                case Rules.Bcp:
                case Rules.VSub:
                    bool chest = id == Rules.Bcp;
                    float seconds = Rules.Hearing(id, true, false);
                    Row(
                        Effect.Hearing,
                        seconds,
                        () =>
                            chest
                                ? Text(
                                    "Tinnitus (head/chest)",
                                    "耳鸣（头部或胸部）",
                                    "耳鳴り（頭・胸）"
                                )
                                : Text("Tinnitus (head)", "耳鸣（头部）", "耳鳴り（頭）"),
                        () => seconds + Text(" s", " 秒", "秒")
                    );
                    break;
                case Rules.Dvc:
                    Row(
                        Effect.Slow,
                        Rules.SpeedCap,
                        () => Text("Movement cap", "命中后移速上限", "命中後の移動速度上限"),
                        () =>
                            $"{Rules.SpeedCap * 100:0}% / {Rules.SlowSeconds:0.0}"
                            + Text(" s", " 秒", "秒")
                    );
                    Row(
                        Effect.Flinch,
                        1,
                        () => Text("Aim disruption", "瞄准扰动", "照準の揺れ"),
                        () => Text("On player hit", "命中玩家时", "プレイヤー命中時")
                    );
                    break;
            }
        }
    }
}
