using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.Ballistics;
using Fika.Core.Main.Players;
using Fika.Core.Modding;
using Fika.Core.Modding.Events;
using Fika.Core.Networking;
using Fika.Core.Networking.LiteNetLib;
using Fika.Core.Networking.LiteNetLib.Utils;
using Hawks.DeltaAmmo.Client;
using UnityEngine;

namespace Hawks.DeltaAmmo.Sync
{
    public struct TtvEvent : INetSerializable
    {
        public byte Kind;
        public int Target,
            Shooter,
            Sequence,
            Revision;
        public Vector3 Position;

        public void Serialize(NetDataWriter w)
        {
            w.Put(Kind);
            w.Put(Target);
            w.Put(Shooter);
            w.Put(Sequence);
            w.Put(Revision);
            w.Put(Position.x);
            w.Put(Position.y);
            w.Put(Position.z);
        }

        public void Deserialize(NetDataReader r)
        {
            Kind = r.GetByte();
            Target = r.GetInt();
            Shooter = r.GetInt();
            Sequence = r.GetInt();
            Revision = r.GetInt();
            Position = new Vector3(r.GetFloat(), r.GetFloat(), r.GetFloat());
        }
    }

    public static class Link
    {
        const byte Request = 1,
            Off = 2,
            On = 3,
            Contact = 4,
            Blast = 5;
        const DeliveryMethod Ordered = DeliveryMethod.ReliableOrdered;
        static IFikaNetworkManager net;
        static int seq,
            last,
            revision;
        static readonly Dictionary<NetPeer, int> received = new();
        static bool Host => net is FikaServer;
        static readonly Action<Player, DamageInfo> Solo = TtvMode.Hit;

        public static void Start()
        {
            FikaEventDispatcher.SubscribeEvent<FikaNetworkManagerCreatedEvent>(Created);
            FikaEventDispatcher.SubscribeEvent<FikaNetworkManagerDestroyedEvent>(Destroyed);
            FikaEventDispatcher.SubscribeEvent<PeerConnectedEvent>(Connected);
            FikaEventDispatcher.SubscribeEvent<FikaRaidStartedEvent>(_ => SyncMode());
            TtvMode.Changed += Changed;
        }

        static void Created(FikaNetworkManagerCreatedEvent e)
        {
            net = e.Manager;
            seq = last = revision = 0;
            received.Clear();
            if (Host)
                net.RegisterPacket<TtvEvent, NetPeer>(Receive);
            else
                net.RegisterPacket<TtvEvent>(Apply);
            TtvMode.Owns = p => !(p is ObservedPlayer) && (Host || p.IsYourPlayer);
            TtvMode.Hit = Report;
            if (!Host)
                TtvMode.SetRemote(false);
        }

        static void Destroyed(FikaNetworkManagerDestroyedEvent e)
        {
            if (!ReferenceEquals(net, e.Manager))
                return;
            net.UnregisterPacket<TtvEvent>();
            net = null;
            received.Clear();
            TtvMode.Hit = Solo;
            TtvMode.Owns = p => true;
            TtvMode.SetRemote(null);
        }

        static void Connected(PeerConnectedEvent e)
        {
            if (ReferenceEquals(net, e.NetworkManager))
                SyncMode();
        }

        static void Changed()
        {
            if (Host)
            {
                revision++;
                SyncMode();
            }
        }

        static void SyncMode()
        {
            if (net == null)
                return;
            var msg = new TtvEvent
            {
                Kind = Host ? (TtvMode.Local ? On : Off) : Request,
                Revision = revision,
            };
            net.SendData(ref msg, Ordered);
        }

        static FikaPlayer Find(int id)
        {
            var players = net?.CoopHandler?.Players;
            return players != null && players.TryGetValue(id, out var p) ? p : null;
        }

        static void Report(Player victim, DamageInfo shot)
        {
            if (!(victim is FikaPlayer target) || !(shot.Player?.iPlayer is FikaPlayer source))
                return;
            var hit = new TtvEvent
            {
                Kind = Contact,
                Target = target.NetId,
                Shooter = source.NetId,
                Sequence = ++seq,
                Revision = revision,
                Position = shot.HitPoint,
            };
            if (Host)
                Resolve(hit, target, source);
            else
                net.SendData(ref hit, Ordered);
        }

        static void Receive(TtvEvent hit, NetPeer peer)
        {
            if (!Host || peer == null)
                return;
            if (hit.Kind == Request)
            {
                var mode = new TtvEvent { Kind = TtvMode.Local ? On : Off, Revision = revision };
                net.SendDataToPeer(ref mode, Ordered, peer);
                return;
            }
            if (!TtvMode.Local || hit.Kind != Contact || hit.Revision != revision)
                return;
            var target = Find(hit.Target) as ObservedPlayer;
            var source = Find(hit.Shooter);
            if (
                !target
                || !source
                || target.IsObservedAI
                || !(peer.Tag is string name)
                || name != target.Profile?.Info?.MainProfileNickname
                || !((hit.Position - target.Position).sqrMagnitude <= 9f)
            )
                return;
            // Each peer numbers its own hits. The host assigns a separate sequence to confirmed blasts.
            if (received.TryGetValue(peer, out int n) && hit.Sequence <= n)
                return;
            received[peer] = hit.Sequence;
            Resolve(hit, target, source);
        }

        static void Resolve(TtvEvent hit, FikaPlayer victim, FikaPlayer source)
        {
            if (!TtvMode.Count(victim, source))
                return;
            hit.Kind = Blast;
            hit.Sequence = ++seq;
            net.SendData(ref hit, Ordered);
            Apply(hit);
        }

        static void Apply(TtvEvent msg)
        {
            if (!Host && (msg.Kind == On || msg.Kind == Off))
            {
                if (msg.Revision < revision)
                    return;
                revision = msg.Revision;
                if (TtvMode.Explosive != (msg.Kind == On))
                    TtvMode.SetRemote(msg.Kind == On);
                return;
            }
            if (
                msg.Kind != Blast
                || msg.Revision != revision
                || !TtvMode.Explosive
                || msg.Sequence <= last
            )
                return;
            last = msg.Sequence;
            var source = Find(msg.Shooter);
            if (!source || !Singleton<GameWorld>.Instantiated)
                return;
            var bridge = Singleton<GameWorld>.Instance.GetEverExistedBridgeByProfileID(
                source.ProfileId
            );
            TtvMode.Burst(Find(msg.Target), msg.Position, bridge, source.HandsController?.Item);
        }
    }
}
