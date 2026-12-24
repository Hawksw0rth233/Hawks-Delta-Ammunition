using System;
using System.Runtime.CompilerServices;
using BepInEx;
using EFT;
using EFT.Animations;
using EFT.Ballistics;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using UnityEngine;

namespace Hawks.DeltaAmmo.Client
{
    [BepInPlugin("team.aminus.delta-ammo.effects", "Hawks's Delta Ammunition", "0.1.9")]
    [BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            TtvMode.Initialize(this);
            var patches = new Harmony("team.aminus.delta-ammo.effects");
            try
            {
                patches.PatchAll(typeof(Plugin).Assembly);
                StartCoroutine(AmmoInfo.Register(Logger));
                Logger.LogInfo("CT, TTV, SUB and DVC12 +P effects ready");
            }
            catch
            {
                patches.UnpatchSelf();
                throw;
            }
        }
    }

    [HarmonyPatch(
        typeof(ActiveHealthController),
        "ApplyDamage",
        new Type[] { typeof(EBodyPart), typeof(float), typeof(DamageInfo) }
    )]
    internal static class DamageEffects
    {
        private static ConditionalWeakTable<
            ActiveHealthController,
            ConditionalWeakTable<object, HitWindow>
        > Hits = new();

        internal static void Reset() => Hits = new();

        static void Prefix(EBodyPart __0, ref float __1, DamageInfo __2)
        {
            if (
                __1 > 0f
                && __2.DamageType == EDamageType.Bullet
                && __2.SourceId == Rules.Ct
                && !__2.OverDamageFrom.HasValue
                && (
                    __0
                    is EBodyPart.LeftArm
                        or EBodyPart.RightArm
                        or EBodyPart.LeftLeg
                        or EBodyPart.RightLeg
                )
            )
                __1 *= Rules.CtMultiplier;
        }

        static void Postfix(
            ActiveHealthController __instance,
            Player ___Player,
            EBodyPart __0,
            DamageInfo __2,
            float __result
        )
        {
            if (__2.DamageType != EDamageType.Bullet || !(__result > 0) || ___Player == null)
                return;
            if (__2.SourceId == Rules.Ttv)
            {
                if (
                    __2.OverDamageFrom.HasValue
                    || __0 == EBodyPart.Common
                    || !TtvMode.Owns(___Player)
                )
                    return;
                if (TtvMode.Explosive)
                {
                    if (__2.Player?.iPlayer != null)
                        TtvMode.Hit(___Player, __2);
                    return;
                }
                if (!__instance.IsAlive)
                    return;
                object shooter = __2.Player?.iPlayer ?? (object)__2.Weapon;
                if (shooter == null)
                    return;
                var hits = Hits.GetOrCreateValue(__instance)
                    .GetValue(shooter, _ => new HitWindow());
                var wound = hits.Record(Time.timeAsDouble);
                if (wound == Wound.Heavy)
                    __instance.DoBleed(true, __0);
                else if (
                    wound == Wound.Light
                    && __instance.FindExistingEffect<IHeavyBleeding>(__0) == null
                )
                    __instance.DoBleed(false, __0);
                return;
            }
            if (!__instance.IsAlive)
                return;
            if (__2.SourceId == Rules.Dvc)
            {
                // Independent timed entry so stock debuffs cannot extend this limit or be cleared by it.
                ___Player.UpdateSpeedLimit(
                    Rules.SpeedCap,
                    (Player.ESpeedLimit)904213,
                    Rules.SlowSeconds
                );
                if (___Player.IsYourPlayer)
                    ___Player.ProceduralWeaponAnimation?.Shootingg?.CurrentRecoilEffect?.HandRotationRecoilEffect?.AddAccelerationLimitless(
                        0,
                        -0.35f
                    );
                return;
            }
            float seconds = Rules.Hearing(
                __2.SourceId,
                __0 == EBodyPart.Head,
                __0 == EBodyPart.Chest
            );
            if (seconds > 0)
                __instance.DoContusion(seconds, 0.55f);
        }
    }
}
