using System;
using System.Runtime.CompilerServices;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using EFT.InventoryLogic;
using EFT.Ballistics;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Hawks.DeltaAmmo.Client;

internal static class Special
{
    internal const string Dbp = "df0000000000037130400002";
    internal const string Pab = "df0000000000037140300002";
    internal const string Ply1 = "df0000000000037150300002";
    internal const string Ply2 = "df0000000000037150400002";
    internal const string Ply3 = "df0000000000037150500002";
    internal const string Duplex = "df0000000000037160400002";
    internal const string Ct45 = "df0000000000037190000002";
    internal const string Rat = "df0000000000037220000001";
    internal const string Dragon = "df0000000000037250400003";
    internal const string BsPlus = "df0000000000037120500002";
    internal const string Dbr = "df0000000000037130000001";
    internal const string BtPlus = "df0000000000037120400002";
    internal const string Sub5 = "df0000000000037110500002";
    internal const string Sub4 = "df0000000000037110400002";
    internal const string Knock = "df0000000000037300600002";
    internal const string BtSt = "df0000000000037120400003";
    internal const string BsSt = "df0000000000037120500003";
    internal const string Ct46 = "df0000000000037260000002";
    internal const string FmjSt = "df0000000000037260400002";
    internal const string ApSt = "df0000000000037260500002";
    internal const string Ht = "df0000000000037210300002";
    internal const string HtPlus = "df0000000000037210400002";
    internal const string Tiv = "df0000000000037280400003";
    internal const string Cinder = "df0000000000037100400003";
    internal static float Limb(string id) => id switch
    {
        Ct45 => 1.6f,
        Ct46 => 1.85f,
        _ => Rules.CtMultiplier
    };
    private sealed class LastHit
    {
        internal double Time;
        internal EBodyPart Part;
        internal string Shooter;
    }
    private static ConditionalWeakTable<ActiveHealthController, LastHit> Last = new();
    internal static void ResetRaid() => Last = new();
    internal static float Scale(ActiveHealthController target, EBodyPart part, DamageInfo info)
    {
        bool limb = part is EBodyPart.LeftArm or EBodyPart.RightArm or EBodyPart.LeftLeg or EBodyPart.RightLeg;
        string id = info.SourceId;
        if (info.Blunt || info.DamageType == EDamageType.Blunt)
            return id switch { Ht => 1.5f, HtPlus => 1.8f, Duplex => 1.35f, _ => 1f };
        switch (id)
        {
            case Rules.Ct: case Ct45: case Ct46: return limb ? Limb(id) : 1f;
            case BtSt:
            case BsSt:
                if (part == EBodyPart.Head) return 1.158f;
                if (part == EBodyPart.Stomach && id == BsSt) return 1.105f;
                return limb ? .875f : 1f;
            case FmjSt: case ApSt: return limb || part == EBodyPart.Stomach ? .72f : 1f;
            case Pab:
                string shooter = info.Player?.iPlayer?.ProfileId;
                if (string.IsNullOrEmpty(shooter)) return 1f;
                var last = Last.GetValue(target, _ => new LastHit());
                double now = Time.timeAsDouble;
                bool repeat = last.Shooter == shooter && last.Part == part && now - last.Time <= 2;
                last.Time = now;
                last.Part = part;
                last.Shooter = shooter;
                return repeat ? 1.15f : 1f;
            default: return 1f;
        }
    }

    internal static Plugin Runner;
    private static readonly System.Collections.Generic.HashSet<IntPtr> Burning = new();
    internal static void Burn(ActiveHealthController target, EBodyPart part, DamageInfo hit)
    {
        if (!Runner || !Singleton<GameWorld>.Instantiated || !TtvMode.Owns(target.Player)) return;
        var key = target.Pointer;
        if (!Burning.Add(key)) return;
        Runner.StartCoroutine(Ticks(Singleton<GameWorld>.Instance, target, part,
            new DamageInfo
            {
                DamageType = EDamageType.Flame,
                Damage = 2f * TtvMode.Strength,
                Player = hit.Player,
                SourceId = hit.SourceId,
                Weapon = hit.Weapon,
                BodyPartColliderType = hit.BodyPartColliderType
            }, key));
    }
    private static System.Collections.IEnumerator Ticks(GameWorld world, ActiveHealthController target,
        EBodyPart part, DamageInfo damage, IntPtr key)
    {
        try
        {
            for (int n = 0; n < 3; ++n)
            {
                yield return new WaitForSeconds(1f);
                if (!world || !TtvMode.Owns(target.Player) || !Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance != world
                    || !target.Player || !target.IsAlive) yield break;
                if (TtvMode.Percent == 0) yield break;
                damage.Damage = 2f * TtvMode.Strength;
                target.ApplyDamage(part, damage.Damage, damage);
            }
        }
        finally { Burning.Remove(key); }
    }
}

internal sealed class PolymerShot : ModulePatch
{
    protected override System.Reflection.MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(Player.FirearmController), "Shot",
            new[] { typeof(Weapon), typeof(Ammo), typeof(int), typeof(bool) });

    internal sealed class Burst
    {
        internal double Time;
        internal int Frame, Steps;
        internal bool Pending;
    }
    internal static readonly ConditionalWeakTable<Player.FirearmController, Burst> Bursts = new();
    [PatchPrefix]
    static void Prefix(Player.FirearmController __instance, Ammo __1)
    {
        if (__1?.TemplateId.ToString() is not (Special.Ply1 or Special.Ply2 or Special.Ply3))
        {
            Bursts.Remove(__instance);
            return;
        }
        double now = Time.timeAsDouble;
        var state = Bursts.GetValue(__instance, _ => new Burst { Time = -1 });
        state.Steps = now - state.Time <= .25 ? Math.Min(5, state.Steps + 1) : 0;
        state.Frame = Time.frameCount;
        state.Pending = true;
        state.Time = now;
    }
}
internal sealed class PolymerRecoil : ModulePatch
{
    protected override System.Reflection.MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(EFT.Animations.ProceduralWeaponAnimation), "Shoot", new[] { typeof(float) });
    [PatchPrefix]
    static void Prefix(EFT.Animations.ProceduralWeaponAnimation __instance, ref float __0)
    {
        var controller = __instance.Shootingg?._firearmController;
        if (controller == null || !PolymerShot.Bursts.TryGetValue(controller, out var state)
            || !state.Pending || state.Frame != Time.frameCount) return;
        state.Pending = false;
        __0 *= 1f - .03f * state.Steps * TtvMode.Strength;
    }
}
