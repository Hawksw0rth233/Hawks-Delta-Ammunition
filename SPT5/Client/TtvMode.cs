using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.Ballistics;
using EFT.InventoryLogic;
using Il2CppSystems.Effects;
using UnityEngine;

namespace Hawks.DeltaAmmo.Client
{
    public static class TtvMode
    {
        static ConfigEntry<bool> setting;
        static Plugin runner;
        internal static AmmoTemplate Ammo;
        public static bool Local => setting?.Value ?? true;
        static bool? remote;
        static ConfigEntry<int> strength;
        static int? remotePercent;
        public static int LocalPercent => strength?.Value ?? 100;
        public static int Percent => remotePercent ?? LocalPercent;
        internal static float Strength => Percent / 100f;
        internal static float Adjust(float factor) => Percent == 100 ? factor : 1f + (factor - 1f) * Strength;
        internal static float SpeedCap => Math.Max(.05f, Adjust(Rules.SpeedCap));
        public static bool Explosive => remote ?? Local;
        public static float Damage => (Ammo?.Damage ?? 55) * 2f * Strength;
        public static Func<IPlayer, object> ActorKey = player => player;
        public static Func<Player, bool> Owns = p => true;
        public static Action<Player, DamageInfo> Hit = Solo;
        public static event Action Changed;
        static ConditionalWeakTable<Player, ConditionalWeakTable<object, HitWindow>> chains = new();

        // BepInEx may create a header before the first Bind.
        private static void ImportLegacySettings(ConfigFile config)
        {
            try
            {
                var path = config.ConfigFilePath;
                var legacy = Path.Combine(
                    Path.GetDirectoryName(path),
                    "team.aminus.delta-ammo.effects.cfg"
                );
                if (!File.Exists(legacy))
                    return;
                if (
                    File.Exists(path)
                    && File.ReadLines(path).Any(line => line.TrimStart().StartsWith("["))
                )
                    return;
                File.Copy(legacy, path, true);
                config.Reload();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Debug.LogWarning("[Delta Ammo] Could not import previous settings: " + ex.Message);
            }
        }

        internal static void Initialize(Plugin plugin)
        {
            runner = plugin;
            ImportLegacySettings(plugin.Config);
            plugin.Config.Bind(
                "AI",
                "Use Delta ammunition",
                true,
                "Add Delta rounds to bot ammunition pools on the next SPT server start. Fika uses the server machine's setting."
            );
            plugin.Config.Bind(
                "Loot",
                "Spawn Delta ammo boxes",
                true,
                "Include boxed ammunition in map loot and containers on the next server start. Host setting. Does not change loose cartridges or bot loadouts."
            );
            plugin.Config.Bind("Loot", "Ammo box weight percent", 100,
                new ConfigDescription("Relative share of Delta boxes in matched loot pools. Effective on server restart.",
                    new AcceptableValueRange<int>(0, 300)));
            strength = plugin.Config.Bind("Effects", "Effect strength percent", 100,
                new ConfigDescription("Scales special damage, recoil bonuses, flinch, concussion and movement penalties. Zero disables added effects. Fika host decides.",
                    new AcceptableValueRange<int>(0, 200)));
            strength.SettingChanged += (_, __) => { if (!remote.HasValue) Reset(); };
            setting = plugin.Config.Bind(
                "TTV",
                "Explosive TTV",
                true,
                "On: 4 hits on the same target in 3 s trigger a 2 m blast (2x base damage). Off: bleeding. Fika host decides."
            );
            setting.SettingChanged += (_, __) =>
            {
                if (!remote.HasValue)
                    Reset();
            };
            if (
                !BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.ContainsKey(
                    "com.fika.core"
                )
            )
                return;
            var path = Path.Combine(
                Path.GetDirectoryName(typeof(Plugin).Assembly.Location),
                "Hawks.DeltaAmmo.Fika.bytes"
            );
            Assembly
                .Load(File.ReadAllBytes(path))
                .GetType("Hawks.DeltaAmmo.Sync.Link", true)
                .GetMethod("Start")
                .Invoke(null, null);
        }

        public static void SetRemote(bool? mode, int percent = 100)
        {
            remotePercent = mode.HasValue ? percent : null;
            remote = mode;
            Reset();
        }

        public static void Reset()
        {
            chains = new();
            DamageEffects.Reset();
            Special.ResetRaid();
            Changed?.Invoke();
        }

        public static bool Count(Player victim, object shooter)
        {
            var hits = chains.GetOrCreateValue(victim).GetValue(shooter, _ => new HitWindow());
            return hits.Record(Time.timeAsDouble, true) == Wound.Blast;
        }

        static void Solo(Player victim, DamageInfo info)
        {
            if (Count(victim, info.Player.iPlayer))
                Burst(victim, info.HitPoint, info.Player, info.Weapon);
        }

        static void PlayImpact(Vector3 point)
        {
            var effects = Singleton<Effects>.Instance;
            var sparks = effects.Get(MaterialType.MetalThick)
                ?? effects.Get(MaterialType.MetalThin);
            var grenade = effects.EffectsArray.FirstOrDefault(f => f.Name == "Grenade_new");
            if (sparks == null && grenade == null)
                return;

            // Borrow only the sound bank. The grenade particle system would dwarf the impact.
            var burst = new Effects.Effect
            {
                Sound = grenade?.Sound ?? sparks?.Sound,
                LightPool = (sparks ?? grenade).LightPool,
                Light = true,
                LightRange = .85f,
                LightIntensity = 2.2f,
                LightTime = .055f,
                LightColor = new Color(1f, .59f, .24f),
            };
            if (sparks != null)
            {
                burst.Particles = sparks.Particles;
                burst.BasicParticleSystemMediator = sparks.BasicParticleSystemMediator;
            }
            effects.AddEffectEmit(
                burst,
                point,
                Vector3.up,
                Vector3.zero,
                null,
                withDecal: false,
                volume: .28f
            );
        }

        public static float Falloff(float distance) => Math.Max(0f, 1f - distance / 2f);

        public static void Burst(
            Player victim,
            Vector3 point,
            IObserverToPlayerBridge shooter,
            Item weapon
        )
        {
            // Defer to avoid nesting player damage inside the triggering bullet's damage callback.
            if (runner && Singleton<GameWorld>.Instantiated)
                runner.StartCoroutine(
                    Deliver(Singleton<GameWorld>.Instance, victim, point, shooter, weapon)
                );
        }

        static System.Collections.IEnumerator Deliver(
            GameWorld world,
            Player victim,
            Vector3 point,
            IObserverToPlayerBridge shooter,
            Item weapon
        )
        {
            yield return null;
            if (!Singleton<GameWorld>.Instantiated || world != Singleton<GameWorld>.Instance)
                yield break;
            if (world == null || shooter?.iPlayer == null)
                yield break;
            if (!Application.isBatchMode && Singleton<Effects>.Instantiated)
            {
                try
                {
                    PlayImpact(point);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[TTV] Grenade effect: " + ex.Message);
                }
            }
            // Snapshot before applying lethal damage. Each authority handles its own pawns once.
            foreach (var actor in world.AllAlivePlayersList.ToArray())
            {
                if (!(actor is Player p) || !p || !Owns(p) || p.HealthController?.IsAlive != true)
                    continue;
                var center = p.PlayerBones.Ribcage.position;
                var offset = center - point;
                float multiplier = p == victim ? 1f : Falloff(offset.magnitude);
                if (
                    multiplier <= 0
                    || (
                        p != victim
                        && Physics.Linecast(
                            point,
                            center,
                            LayersMaskController.HighPolyWithTerrainMask,
                            QueryTriggerInteraction.Ignore
                        )
                    )
                )
                    continue;
                var damage = new DamageInfo
                {
                    Damage = Damage * multiplier,
                    DamageType = EDamageType.Explosion,
                    Direction = offset.normalized,
                    HitPoint = center,
                    MasterOrigin = point,
                    Player = shooter,
                    Weapon = weapon,
                    SourceId = Rules.Ttv,
                    BodyPartColliderType = EBodyPartColliderType.RibcageUp,
                };
                p.ApplyDamageInfo(damage, EBodyPart.Chest, damage.BodyPartColliderType, 0f);
            }
        }
    }
}
