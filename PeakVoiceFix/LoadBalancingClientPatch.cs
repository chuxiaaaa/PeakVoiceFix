using HarmonyLib;

using Photon.Pun;
using Photon.Realtime;

using System;
using System.Collections.Generic;
using System.Text;

using static System.Net.Mime.MediaTypeNames;

namespace PeakVoiceFix
{
    [HarmonyPatch(typeof(LoadBalancingClient))]
    [HarmonyWrapSafe]
    public class LoadBalancingClientPatch
    {
        [HarmonyPatch("MasterServerAddress", MethodType.Setter)]
        [HarmonyPrefix]
        public static void MasterServerAddress(LoadBalancingClient __instance, ref string value)
        {
            VoiceFix.logger.LogInfo($"LoadBalancingClient({__instance.AppId}): MasterServerAddress set to {value}");
            if (!GameHandler.GetService<SteamLobbyHandler>().InSteamLobby())
            {
                return;
            }
            if (PhotonNetwork.IsMasterClient)
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(CharacterPatch.MasterServerAddress) && value != CharacterPatch.MasterServerAddress && __instance.AppId == CharacterPatch.AppId)
            {
                VoiceFix.logger.LogInfo($"Overriding MasterServerAddress to {CharacterPatch.MasterServerAddress}");
                value = CharacterPatch.MasterServerAddress;
            }
        }

        [HarmonyPatch("GameServerAddress", MethodType.Setter)]
        [HarmonyPrefix]
        public static void GameServerAddress(LoadBalancingClient __instance,ref string value)
        {
            VoiceFix.logger.LogInfo($"LoadBalancingClient({__instance.AppId}): GameServerAddress set to {value}");
            if (!GameHandler.GetService<SteamLobbyHandler>().InSteamLobby())
            {
                return;
            }
            if (PhotonNetwork.IsMasterClient)
            {
                return;
            }
            if (!string.IsNullOrWhiteSpace(CharacterPatch.GameServerAddress) && value != CharacterPatch.GameServerAddress && __instance.AppId == CharacterPatch.AppId)
            {
                VoiceFix.logger.LogInfo($"Overriding GameServerAddress to {CharacterPatch.GameServerAddress}");
                value = CharacterPatch.GameServerAddress;
            }
        }
    }
}
