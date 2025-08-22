using BepInEx;
using BepInEx.Logging;

using HarmonyLib;

using System;

using static System.Net.Mime.MediaTypeNames;

namespace PeakVoiceFix
{
    [BepInPlugin("chuxiaaaa.PeakVoiceFix", "PeakVoiceFix", "1.0.0")]
    public class VoiceFix : BaseUnityPlugin
    {
        public static ManualLogSource logger = null;

        private void Awake()
        {
            logger = Logger;
            Harmony.CreateAndPatchAll(typeof(CharacterPatch));
            Harmony.CreateAndPatchAll(typeof(LoadBalancingClientPatch));
        }
    }
}
