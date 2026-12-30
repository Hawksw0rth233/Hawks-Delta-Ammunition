using System;
using System.Runtime.CompilerServices;
using BepInEx;
using EFT;
using EFT.Animations;
using EFT.Ballistics;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Hawks.DeltaAmmo.Client
{
    [BepInPlugin("team.aminus.delta-ammo", "Hawks's Delta Ammo", "1.0.0")]
    [BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Bootstrap : BepInEx.Unity.IL2CPP.BasePlugin
    {
        internal static Bootstrap Instance;

        public override void Load()
        {
            Instance = this;
            AddComponent<Plugin>();
        }
    }

    public sealed class Plugin : UnityEngine.MonoBehaviour
    {
        public Plugin(System.IntPtr pointer)
            : base(pointer) { }

        internal BepInEx.Configuration.ConfigFile Config => Bootstrap.Instance.Config;
        private BepInEx.Logging.ManualLogSource Logger => Bootstrap.Instance.Log;

        private void Awake()
        {
            TtvMode.Initialize(this);
            var patches = new DamageEffects();
            try
            {
                patches.Enable();
                Logger.LogInfo("CT, TTV, SUB and DVC12 +P effects ready");
            }
            catch
            {
                patches.Disable();
                throw;
            }
            Special.Runner = this;
            try { if (!Application.isBatchMode) DragonVisuals.Load(); }
            catch (Exception ex) { Logger.LogError("Dragon FX setup failed: " + ex); }
            try
            {
                new PolymerShot().Enable();
                new PolymerRecoil().Enable();
            }
            catch (Exception ex) { Logger.LogError("PLY recoil setup failed: " + ex); }
            var rows = new AmmoRowsPatch();
            try
            {
                rows.Enable();
                StartCoroutine(AmmoInfo.Register(Logger));
            }
            catch (Exception ex)
            {
                Logger.LogError("Ammo inspection setup failed: " + ex);
            }
        }
    }

    internal sealed class DamageEffects : ModulePatch
    {
        protected override System.Reflection.MethodBase GetTargetMethod() =>
            AccessTools.Method(
                typeof(ActiveHealthController),
                "ApplyDamage",
                new Type[] { typeof(EBodyPart), typeof(float), typeof(DamageInfo) }
            );

        private static ConditionalWeakTable<
            ActiveHealthController,
            ConditionalWeakTable<object, HitWindow>
        > Hits = new(), TivHits = new();

        internal static void Reset() { Hits = new(); TivHits = new(); }

        [PatchPrefix]
        static void Prefix(ActiveHealthController __instance, EBodyPart __0, ref float __1, DamageInfo __2)
        {
            if (__1 > 0 && __2.DamageType is (EDamageType.Bullet or EDamageType.Blunt)
                && !__2.OverDamageFrom.HasValue && __0 != EBodyPart.Common
                && __2.SourceId?.StartsWith("df00000000000", StringComparison.Ordinal) == true
                && TtvMode.Owns(__instance.Player))
                __1 *= TtvMode.Adjust(Special.Scale(__instance, __0, __2));
        }

        [PatchPostfix]
        static void Postfix(
            ActiveHealthController __instance,
            EBodyPart __0,
            DamageInfo __2,
            float __result
        )
        {
            var ___Player = __instance.Player;
            if (TtvMode.Percent == 0 || __2.DamageType != EDamageType.Bullet || !(__result > 0) || ___Player == null
                || __2.SourceId?.StartsWith("df00000000000", StringComparison.Ordinal) != true
                || !TtvMode.Owns(___Player))
                return;
            if (__2.SourceId is Special.Dragon or Special.Cinder && __instance.IsAlive
                && !__2.Blunt && !__2.OverDamageFrom.HasValue && __0 != EBodyPart.Common)
                Special.Burn(__instance, __0, __2);
            if (__2.SourceId is Rules.Ttv or Special.Tiv)
            {
                if (
                    __2.OverDamageFrom.HasValue
                    || __0 == EBodyPart.Common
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
                object shooter = TtvMode.ActorKey(__2.Player?.iPlayer) ?? (object)__2.Weapon;
                if (shooter == null)
                    return;
                var hits = (__2.SourceId == Special.Tiv ? TivHits : Hits).GetOrCreateValue(__instance)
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
            if (__2.SourceId is Rules.Dvc or Special.Dbp or Special.BtPlus or Special.BsPlus or Special.Knock)
            {
                // Independent timed entry so stock debuffs cannot extend this limit or be cleared by it.
                ___Player.UpdateSpeedLimit(
                    TtvMode.SpeedCap,
                    (Player.ESpeedLimit)904213,
                    Rules.SlowSeconds
                );
                if (___Player.IsYourPlayer && __2.SourceId != Special.Knock)
                    ___Player.ProceduralWeaponAnimation?.Shootingg?.CurrentRecoilEffect?.HandRotationRecoilEffect?.AddAccelerationLimitless(
                        0,
                        -0.35f * TtvMode.Strength
                    );
                return;
            }
            float seconds = Rules.Hearing(
                __2.SourceId,
                __0 == EBodyPart.Head,
                __0 == EBodyPart.Chest
            );
            if (seconds > 0)
                __instance.DoContusion(seconds, Math.Min(1f, 0.55f * TtvMode.Strength));
        }
    }
}
