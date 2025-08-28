using HarmonyLib;

using Photon.Pun;
using Photon.Voice.PUN;

using Steamworks;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using UnityEngine;
using UnityEngine.SceneManagement;

namespace PeakVoiceFix
{
    [HarmonyPatch(typeof(Character))]
    [HarmonyWrapSafe]
    public class CharacterPatch
    {
        private static ulong hasHostRegistered { get; set; }
        private static ulong hasClientAttempted { get; set; }
        private static float lastAttemptTime;
        private const float RETRY_INTERVAL = 1f;
        public static string? GameServerAddress { get; set; }
        public static string? MasterServerAddress { get; set; }

        public static string? AppId { get; set; }

        private static float lastRetryTime;


        [HarmonyPatch("Update")]
        [HarmonyPostfix]
        public static void HandleVoiceConnection()
        {
            if (Time.time - lastAttemptTime < RETRY_INTERVAL)
                return;
            lastAttemptTime = Time.time;
            if (log == null)
            {
                log = UnityEngine.Object.FindFirstObjectByType<PlayerConnectionLog>();
            }
            if (punVoice == null)
            {
                var voiceObj = GameObject.Find("VoiceClient");
                if (voiceObj == null)
                {
                    return;
                }
                punVoice = voiceObj.GetComponent<Photon.Voice.PUN.PunVoiceClient>();
                if (punVoice == null || punVoice.Client == null)
                {
                    return;
                }
            }
            if (log != null && punVoice != null)
            {
                if (punVoice.Client.State == Photon.Realtime.ClientState.Disconnected && Time.time - lastRetryTime > 10f)
                {
                    lastRetryTime = Time.time;
                    var ret = punVoice.ConnectVoice();
                    VoiceFix.logger.LogInfo($"try to ConnectVoice:{ret}");
                }
                if (log.currentLog.Count < 2)
                {
                    if (SceneManager.GetActiveScene().name == "Airport" || punVoice.Client.State != Photon.Realtime.ClientState.Joined || (punVoice.Client.State == Photon.Realtime.ClientState.Joined && punVoice.linkedSpeakers.Count == 0 && Character.AllCharacters.Count != 1))
                    {
                        lock (log.currentLog)
                        {
                            if (punVoice.Client.State == Photon.Realtime.ClientState.Disconnected)
                            {
                                log.currentLog.Add($"<color=red>Voice State：{punVoice.Client.State}</color>");
                            }
                            else
                            {
                                log.currentLog.Add($"{log.GetColorTag(log.joinedColor)}Voice State：{punVoice.Client.State}</color>");
                                log.currentLog.Add($"{log.GetColorTag(log.joinedColor)}People In Voice：{(punVoice.linkedSpeakers.Count + 1)}</color>");
                            }
                            log.RebuildString();
                            log.currentLog.Clear();
                        }
                    }
                    else if (!log.currentLog.Any() && !string.IsNullOrWhiteSpace(log.text.text))
                    {
                        log.RebuildString();
                    }
                }
                else if (log.currentLog.Count > 2)
                {
                    return;
                }
            }
            if (PhotonNetwork.IsMasterClient)
            {
                HandleHostRegistration();
            }
            else
            {
                HandleClientConnection();
            }
        }

        private static void HandleHostRegistration()
        {
            bool doFix = FixCheck(hasHostRegistered, out var lobbyId);
            if (!doFix)
            {
                return;
            }
            SteamMatchmaking.SetLobbyData(lobbyId, "GameServerAddress", punVoice.Client.GameServerAddress);
            SteamMatchmaking.SetLobbyData(lobbyId, "MasterServerAddress", punVoice.Client.MasterServerAddress);
            SteamMatchmaking.SetLobbyData(lobbyId, "CloudRegion", punVoice.Client.CloudRegion);
            VoiceFix.logger.LogInfo($"Host set lobby data: {punVoice.Client.GameServerAddress}, {punVoice.Client.MasterServerAddress}, {punVoice.Client.CloudRegion}");
            hasHostRegistered = lobbyId.m_SteamID;
        }

        private static PlayerConnectionLog log = null;
        private static PunVoiceClient punVoice = null;

        public static bool FixCheck(ulong checkValue, out CSteamID lobbyId)
        {
            lobbyId = CSteamID.Nil;
            punVoice = null;
            if (!GameHandler.GetService<SteamLobbyHandler>().InSteamLobby(out lobbyId))
                return false;
            if (lobbyId.m_SteamID == checkValue)
            {
                return false;
            }
            var voiceObj = GameObject.Find("VoiceClient");
            if (voiceObj == null)
            {
                return false;
            }
            punVoice = voiceObj.GetComponent<Photon.Voice.PUN.PunVoiceClient>();
            if (punVoice == null || punVoice.Client == null)
                return false;
            if (string.IsNullOrEmpty(punVoice.Client.GameServerAddress) || string.IsNullOrEmpty(punVoice.Client.MasterServerAddress))
                return false;
            return true;
        }

        private static void HandleClientConnection()
        {
            bool doFix = FixCheck(hasClientAttempted, out var lobbyId);
            if (!doFix)
            {
                return;
            }
            var gameServerAddress = SteamMatchmaking.GetLobbyData(lobbyId, "GameServerAddress");
            var masterServerAddress = SteamMatchmaking.GetLobbyData(lobbyId, "MasterServerAddress");
            var cloudRegion = SteamMatchmaking.GetLobbyData(lobbyId, "CloudRegion");

            if (string.IsNullOrEmpty(gameServerAddress) ||
                string.IsNullOrEmpty(masterServerAddress))
            {
                hasClientAttempted = lobbyId.m_SteamID;
                VoiceFix.logger.LogWarning("host no install VoiceFix");
                return;
            }

            VoiceFix.logger.LogInfo($"Client got lobby data: {gameServerAddress}, {masterServerAddress}, {cloudRegion}");

            if (punVoice.Client.MasterServerAddress != masterServerAddress || punVoice.Client.GameServerAddress != gameServerAddress)
            {
                MasterServerAddress = masterServerAddress;
                GameServerAddress = gameServerAddress;
                punVoice.Client.MasterServerAddress = masterServerAddress;
                punVoice.Client.GameServerAddress = gameServerAddress;
                punVoice.Client.CloudRegion = cloudRegion;
                AppId = punVoice.Client.AppId;
                VoiceFix.logger.LogInfo("Reconnecting voice client...");
                punVoice.Client.Disconnect();
                var success = punVoice.Client.ReconnectAndRejoin();
                VoiceFix.logger.LogInfo($"Reconnect result: {success}");
            }
            else
            {
                VoiceFix.logger.LogInfo("No need to reconnect voice client, addresses match.");
            }
            hasClientAttempted = lobbyId.m_SteamID;
        }
    }
}
