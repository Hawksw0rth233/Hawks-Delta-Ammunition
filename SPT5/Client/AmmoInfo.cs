using System.Collections;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using Attributes = Il2CppSystem.Collections.Generic.List<EFT.InventoryLogic.ItemAttribute>;

namespace Hawks.DeltaAmmo.Client
{
    internal sealed class AmmoRowsPatch : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() =>
            typeof(AmmoTemplate).GetMethod(
                nameof(AmmoTemplate.GetCachedReadonlyQualities),
                System.Type.EmptyTypes
            );

        [PatchPostfix]
        private static void RestoreRows(AmmoTemplate __instance, Attributes __result)
        {
            if (__result == null)
                return;
            string id = __instance._id.ToString();
            if (id is not (Rules.Ttv or Rules.Bcp or Rules.VSub or Rules.Dvc or Rules.Ct))
                return;
            if (id == Rules.Ttv)
                TtvMode.Ammo = __instance;
            if (id == Rules.Ct && __instance.PenetrationPower == 0)
                AmmoInfo.EnsureZeroPenetration(__result);
            AmmoInfo.Add(__result, id);
        }
    }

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
            yield return new WaitUntil(
                (System.Func<bool>)(
                    () =>
                        Singleton<ItemFactory>.Instantiated
                        && Singleton<ItemFactory>.Instance.ItemTemplates?.Count > 0
                )
            );
            var templates = Singleton<ItemFactory>.Instance.ItemTemplates;
            foreach (string id in new[] { Rules.Ttv, Rules.Bcp, Rules.VSub, Rules.Dvc, Rules.Ct })
            {
                if (
                    !templates.TryGetValue(id, out var item)
                    || item?.TryCast<AmmoTemplate>() is not { } ammo
                )
                    continue;
                var rows = ammo.GetCachedReadonlyQualities();
                bool ready =
                    rows != null
                    && id switch
                    {
                        Rules.Ttv => HasRow(rows, Effect.LightBleed)
                            && HasRow(rows, Effect.HeavyBleed),
                        Rules.Ct => HasRow(rows, Effect.LimbDamage) && HasPenetration(rows),
                        Rules.Dvc => HasRow(rows, Effect.Slow) && HasRow(rows, Effect.Flinch),
                        _ => HasRow(rows, Effect.Hearing),
                    };
                if (ready)
                    log.LogInfo("Registered EFT ammo qualities for " + id);
                else
                    log.LogWarning("Missing EFT ammo qualities for " + id);
            }
        }

        // Compact rows resolve their icon from StaticIcons. Use a native key and
        // keep the effect name as the second part of the row identity.
        private static EItemAttributeId AttributeId(Effect key) =>
            key switch
            {
                Effect.LightBleed => EItemAttributeId.LightBleedingDelta,
                Effect.HeavyBleed => EItemAttributeId.HeavyBleedingDelta,
                Effect.Hearing => EItemAttributeId.Loudness,
                Effect.Slow => EItemAttributeId.ChangeMovementSpeed,
                Effect.Flinch => EItemAttributeId.ChangeTurningSpeed,
                Effect.LimbDamage => EItemAttributeId.ArmorZone,
                _ => throw new System.ArgumentOutOfRangeException(nameof(key)),
            };

        private static bool HasPenetration(Attributes rows)
        {
            for (int i = 0; i < rows.Count; ++i)
                if (rows[i]?.Id?.Unbox<EItemAttributeId>() == EItemAttributeId.AmmoPenetrationPower)
                    return true;
            return false;
        }

        internal static void EnsureZeroPenetration(Attributes rows)
        {
            if (HasPenetration(rows))
                return;

            var id = Il2CppSystem
                .Enum.ToObject(
                    Il2CppType.Of<EItemAttributeId>(),
                    (int)EItemAttributeId.AmmoPenetrationPower
                )
                .Cast<Il2CppSystem.Enum>();
            rows.Add(
                new ItemAttribute(id)
                {
                    Name = "AMMO PENETRATION POWER",
                    DisplayNameFunc = (System.Func<string>)(
                        () => "AMMO PENETRATION POWER".Localized()
                    ),
                    Base = (System.Func<float>)(() => 0f),
                    StringValue = (System.Func<string>)(() => "0"),
                    DisplayType = (System.Func<EItemAttributeDisplayType>)(
                        () => EItemAttributeDisplayType.Compact
                    ),
                }
            );
        }

        private static bool HasRow(Attributes rows, Effect key)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (
                    row?.Name == key.ToString()
                    && row.Id?.Unbox<EItemAttributeId>() == AttributeId(key)
                )
                    return true;
            }
            return false;
        }

        // Calling the getter here would re-enter the patch.
        internal static void Add(Attributes attributes, string id)
        {
            void Row(Effect key, float number, System.Func<string> label, System.Func<string> value)
            {
                if (HasRow(attributes, key))
                    return;
                attributes.Add(
                    new ItemAttribute(
                        Il2CppSystem
                            .Enum.ToObject(Il2CppType.Of<EItemAttributeId>(), (int)AttributeId(key))
                            .Cast<Il2CppSystem.Enum>()
                    )
                    {
                        Name = key.ToString(),
                        DisplayNameFunc = label,
                        Base = (System.Func<float>)(
                            () =>
                                key == Effect.HeavyBleed && TtvMode.Explosive
                                    ? TtvMode.Damage
                                    : number
                        ),
                        DisplayType = (System.Func<EItemAttributeDisplayType>)(
                            () => EItemAttributeDisplayType.Compact
                        ),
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
