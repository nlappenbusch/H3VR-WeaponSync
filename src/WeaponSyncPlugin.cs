using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using FistVR;
using H3MP;
using H3MP.Networking;
using H3MP.Tracking;
using HarmonyLib;
using UnityEngine;

namespace H3VRWeaponSync
{
    /// <summary>
    /// Experimental add-on for H3MP: mirrors the "operating state" of firearms (moving parts such as
    /// revolver cylinders, hammers, slides, bolts, charging handles, safeties, levers ...) from the
    /// player who controls a weapon to everyone else.
    ///
    /// Two layers:
    ///  1. Moving-parts mirror (all firearms): every moving child transform referenced by the weapon's
    ///     scripts is sampled on the controller and its local pose is applied on the other clients.
    ///  2. Semantic handlers (Revolver, Handgun, ClosedBoltWeapon): sync the game-logic state behind
    ///     those parts (cylinder locked/unlocked, hammer, safety, slide lock, bolt lock, held slide/bolt
    ///     position) so the weapon behaves correctly when someone else picks it up afterwards.
    /// </summary>
    [BepInPlugin(Guid, "H3VR WeaponSync (H3MP add-on)", Version)]
    [BepInDependency(Mod.pluginGuid, BepInDependency.DependencyFlags.HardDependency)]
    public class WeaponSyncPlugin : BaseUnityPlugin
    {
        public const string Guid = "nlappenbusch.H3VR.WeaponSync";
        public const string Version = "0.1.0";
        public const string PacketId = "H3VR_WS";
        public const byte Protocol = 1;

        internal static WeaponSyncPlugin Instance;
        internal static ManualLogSource Log;

        internal static ConfigEntry<bool> CfgEnabled;
        internal static ConfigEntry<bool> CfgMirror;
        internal static ConfigEntry<bool> CfgRevolver;
        internal static ConfigEntry<bool> CfgHandgun;
        internal static ConfigEntry<bool> CfgClosedBolt;
        internal static ConfigEntry<float> CfgSendHz;
        internal static ConfigEntry<float> CfgKeepalive;
        internal static ConfigEntry<float> CfgSmoothing;
        internal static ConfigEntry<bool> CfgSounds;
        internal static ConfigEntry<bool> CfgDebug;

        private float sendTimer;
        private bool wasConnected;

        private void Awake()
        {
            Instance = this;
            Log = Logger;

            CfgEnabled = Config.Bind("General", "Enabled", true, "Master switch for weapon state sync.");
            CfgMirror = Config.Bind("Types", "MirrorMovingParts", true, "Mirror the moving parts (hammer, trigger, cylinder, levers, covers, bolts ...) of ALL firearms visually.");
            CfgRevolver = Config.Bind("Types", "Revolver", true, "Sync revolver cylinder open/closed, swing-out angle and hammer.");
            CfgHandgun = Config.Bind("Types", "Handgun", true, "Sync pistol safety, slide lock, slide stop and a slide held by hand.");
            CfgClosedBolt = Config.Bind("Types", "ClosedBolt", true, "Sync rifle bolt lock, bolt/charging handle held by hand and charging handle rotation.");
            CfgSendHz = Config.Bind("Network", "SendRateHz", 20f, "How often (per second) changes of your weapons are sent. 5-60.");
            CfgKeepalive = Config.Bind("Network", "KeepaliveSeconds", 5f, "Full state of weapons you have touched is re-sent this often (for late joiners).");
            CfgSmoothing = Config.Bind("Display", "Smoothing", 25f, "How fast remote parts move towards the received pose. 0 = snap.");
            CfgSounds = Config.Bind("Display", "Sounds", true, "Play click sounds (cylinder open/close, hammer cock, safety) for other players' weapons.");
            CfgDebug = Config.Bind("Debug", "DebugLog", false, "Verbose log of sent/received states in BepInEx/LogOutput.log.");

            Mod.GenericCustomPacketReceived += Net.OnGenericPacket;

            try
            {
                Harmony harmony = new Harmony(Guid);
                Patches.Apply(harmony);
            }
            catch (Exception e)
            {
                Log.LogError("Harmony patching failed, freeze of remote slides/bolts disabled: " + e);
            }

            Log.LogInfo("H3VR WeaponSync " + Version + " loaded (experimental).");
        }

        private void OnDestroy()
        {
            Mod.GenericCustomPacketReceived -= Net.OnGenericPacket;
        }

        internal static bool Connected
        {
            get { return Mod.managerObject != null; }
        }

        internal static void Debug(string s)
        {
            if (CfgDebug != null && CfgDebug.Value) Log.LogInfo("[dbg] " + s);
        }

        private void Update()
        {
            if (!CfgEnabled.Value) return;

            bool connected = Connected;
            if (!connected)
            {
                if (wasConnected)
                {
                    Sync.Reset();
                    wasConnected = false;
                }
                return;
            }
            wasConnected = true;

            float hz = Mathf.Clamp(CfgSendHz.Value, 5f, 60f);
            sendTimer += Time.unscaledDeltaTime;
            if (sendTimer < 1f / hz) return;
            sendTimer = 0f;

            try
            {
                Sync.SendTick();
            }
            catch (Exception e)
            {
                Log.LogError("SendTick failed: " + e);
            }
        }

        private void LateUpdate()
        {
            if (!CfgEnabled.Value || !Connected) return;
            try
            {
                Sync.ApplyTick(Time.deltaTime);
            }
            catch (Exception e)
            {
                Log.LogError("ApplyTick failed: " + e);
            }
        }
    }
}
