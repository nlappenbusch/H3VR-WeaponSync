using System;
using System.Collections.Generic;
using H3MP;
using H3MP.Networking;
using UnityEngine;

namespace H3VRWeaponSync
{
    /// <summary>One mirrored part: hash of its path below the weapon root + local pose.</summary>
    internal struct PartPose
    {
        public int Hash;
        public Vector3 Pos;
        public Quaternion Rot;
    }

    /// <summary>Decoded weapon state message.</summary>
    internal class StateMsg
    {
        public int Sender;
        public int TrackedID;
        public bool Full;
        public byte SemanticType;
        public byte[] Semantic;
        public List<PartPose> Parts = new List<PartPose>();
    }

    /// <summary>
    /// Packet layout (H3MP generic custom packet, TCP):
    ///   string PacketId, byte protocol, int sender, int trackedID, bool full,
    ///   byte semanticType, ushort semanticLength, byte[semanticLength],
    ///   ushort partCount, partCount x (int hash, Vector3 localPos, Quaternion localRot)
    /// The host relays client packets unchanged to everyone else.
    /// </summary>
    internal static class Net
    {
        internal static void Send(StateMsg m)
        {
            Packet p = new Packet(-1);
            try
            {
                Write(p, m);
                if (ThreadManager.host)
                {
                    ServerSend.SendTCPDataToAll(p);
                }
                else
                {
                    ClientSend.SendTCPData(p);
                }
            }
            catch (Exception e)
            {
                WeaponSyncPlugin.Log.LogError("Send failed: " + e);
            }
            finally
            {
                p.Dispose();
            }
        }

        private static void Write(Packet p, StateMsg m)
        {
            p.Write(WeaponSyncPlugin.PacketId);
            p.Write(WeaponSyncPlugin.Protocol);
            p.Write(m.Sender);
            p.Write(m.TrackedID);
            p.Write(m.Full);
            p.Write(m.SemanticType);
            int semLen = m.Semantic == null ? 0 : m.Semantic.Length;
            p.Write((ushort)semLen);
            for (int i = 0; i < semLen; ++i) p.Write(m.Semantic[i]);
            p.Write((ushort)m.Parts.Count);
            for (int i = 0; i < m.Parts.Count; ++i)
            {
                p.Write(m.Parts[i].Hash);
                p.Write(m.Parts[i].Pos);
                p.Write(m.Parts[i].Rot);
            }
        }

        internal static void OnGenericPacket(int clientID, string id, Packet packet)
        {
            if (id != WeaponSyncPlugin.PacketId) return;

            StateMsg m = new StateMsg();
            try
            {
                byte proto = packet.ReadByte();
                if (proto != WeaponSyncPlugin.Protocol)
                {
                    WeaponSyncPlugin.Debug("Ignoring packet with protocol " + proto + " (other player has a different WeaponSync version)");
                    return;
                }
                m.Sender = packet.ReadInt();
                m.TrackedID = packet.ReadInt();
                m.Full = packet.ReadBool();
                m.SemanticType = packet.ReadByte();
                int semLen = packet.ReadUShort();
                if (semLen > 0)
                {
                    m.Semantic = new byte[semLen];
                    for (int i = 0; i < semLen; ++i) m.Semantic[i] = packet.ReadByte();
                }
                int count = packet.ReadUShort();
                for (int i = 0; i < count; ++i)
                {
                    PartPose pp;
                    pp.Hash = packet.ReadInt();
                    pp.Pos = packet.ReadVector3();
                    pp.Rot = packet.ReadQuaternion();
                    m.Parts.Add(pp);
                }
            }
            catch (Exception e)
            {
                WeaponSyncPlugin.Log.LogError("Malformed " + WeaponSyncPlugin.PacketId + " packet: " + e);
                return;
            }

            // Host relays client packets to everyone else
            if (ThreadManager.host && clientID != 0)
            {
                Packet relay = new Packet(-1);
                try
                {
                    Write(relay, m);
                    ServerSend.SendTCPDataToAll(clientID, relay);
                }
                catch (Exception e)
                {
                    WeaponSyncPlugin.Log.LogError("Relay failed: " + e);
                }
                finally
                {
                    relay.Dispose();
                }
            }

            if (m.Sender == GameManager.ID) return;
            if (!WeaponSyncPlugin.CfgEnabled.Value) return;

            try
            {
                Sync.Receive(m);
            }
            catch (Exception e)
            {
                WeaponSyncPlugin.Log.LogError("Applying weapon state failed: " + e);
            }
        }
    }
}
