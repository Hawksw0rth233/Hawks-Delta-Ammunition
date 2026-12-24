using System.Collections;
using System.Collections.Generic;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using UnityEngine;

namespace Hawks.DeltaAmmo.Client
{
    [HarmonyPatch(typeof(AmmoTemplate), nameof(AmmoTemplate.GetCachedReadonlyQualities))]
    internal static class AmmoInfo
    {
        private enum Effect
        {
            LightBleed,
            HeavyBleed,
            Hearing,
            Slow,
            Flinch,
            LimbDamage,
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
            foreach (string id in new[] { Rules.Ttv, Rules.Bcp, Rules.VSub, Rules.Dvc, Rules.Ct })
            {
                if (!templates.TryGetValue(id, out var item) || !(item is AmmoTemplate ammo))
                    continue;
                // Warm existing lists too, including items constructed before patch registration.
                ammo.GetCachedReadonlyQualities();
                log.LogInfo("Registered EFT ammo qualities for " + id);
            }
        }

        [HarmonyPostfix]
        private static void RestoreRows(AmmoTemplate __instance, List<ItemAttribute> __result)
        {
            if (__result == null)
                return;

            string id = __instance._id;
            if (
                id != Rules.Ttv
                && id != Rules.Bcp
                && id != Rules.VSub
                && id != Rules.Dvc
                && id != Rules.Ct
            )
                return;

            if (id == Rules.Ttv)
                TtvMode.Ammo = __instance;
            Add(__result, id);
        }

        // Ammo stores this exact list. Never re-enter the patched getter or replace the list.
        private static void Add(List<ItemAttribute> attributes, string id)
        {
            void Row(Effect key, float number, System.Func<string> label, System.Func<string> value)
            {
                foreach (var attribute in attributes)
                    if (attribute?.Id is Effect existing && existing == key)
                        return;
                attributes.Add(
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
                case Rules.Ct:
                    Row(
                        Effect.LimbDamage,
                        Rules.CtMultiplier,
                        () => Text("Direct limb damage", "四肢直击伤害", "四肢への直撃ダメージ"),
                        () => $"×{Rules.CtMultiplier:0.##}"
                    );
                    break;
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
