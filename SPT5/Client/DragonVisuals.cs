using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using HarmonyLib;
using Il2CppInterop.Runtime;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Hawks.DeltaAmmo.Client;

internal static class DragonVisuals
{
    static AssetBundle bundle;
    static Dictionary<string, GameObject> prefabs;
    static bool reported;

    internal static void Load()
    {
        var file = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "hawks_dragon.fx");
        bundle = AssetBundle.LoadFromFile(file);
        if (!bundle) throw new InvalidDataException(file);
        prefabs = bundle.LoadAllAssets(Il2CppType.Of<GameObject>())
            .Select(x => x.Cast<GameObject>()).ToDictionary(x => x.name);
        foreach (var key in new[] { "muzzle1", "muzzle3", "body", "impact", "water" })
            if (!prefabs.ContainsKey(key)) throw new InvalidDataException("Missing Dragon FX " + key);
        new Launch().Enable();
        new Impact().Enable();
    }

    static void Report(Exception error)
    {
        if (reported) return;
        reported = true;
        Bootstrap.Instance.Log.LogError("Dragon visual effect: " + error);
    }

    static void Spawn(string key, Vector3 position, Vector3 direction)
    {
        var rotation = direction.sqrMagnitude < .00001f ? Quaternion.identity : Quaternion.LookRotation(direction);
        var copy = Object.Instantiate(prefabs[key], position, rotation);
        Object.Destroy(copy, 1.35f);
    }

    sealed class Launch : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(Player.FirearmController), nameof(Player.FirearmController.InitiateShot));

        // One world-space spray per shell, even when a pellet finishes inside the firing frame.
        [PatchPostfix]
        static void After(Player.FirearmController __instance, Ammo __1, Vector3 __2, Vector3 __3, Vector3 __4)
        {
            if (__1?.TemplateId != Special.Dragon) return;
            try
            {
                var muzzle = __4.sqrMagnitude > 0f ? __4 : __2;
                Spawn(__instance._player.IsYourPlayer ? "muzzle1" : "muzzle3", muzzle, __3);
            }
            catch (Exception ex) { Report(ex); }
        }
    }

    sealed class Impact : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Shot), nameof(Shot.HandleCollision));

        [PatchPostfix]
        static void After(Shot __instance)
        {
            if (__instance.Ammo?.TemplateId != Special.Dragon || !__instance.HitCollider) return;
            try
            {
                var material = __instance.HittedBallisticCollider?.TypeOfMaterial;
                var key = material switch
                {
                    MaterialType.Body => "body",
                    MaterialType.Water => "water",
                    _ => "impact"
                };
                Spawn(key, __instance.HitPoint + __instance.HitNormal * .01f, __instance.HitNormal);
            }
            catch (Exception ex) { Report(ex); }
        }
    }
}
