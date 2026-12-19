using GorillaGameModes;
using GorillaLocomotion;
using Object = UnityEngine.Object;
using Photon.Pun;
using SpUtilities.Models.Mods;
using static SpUtilities.Models.Mods.InstantTag;
using static SpUtilities.Models.Mods.ModSupport;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SpUtilities.Mods
{
    [SpMod("Tag All", Order = 40)]
    internal static class TagAll
    {
        private static void Disable()
        {
            if (_instantDriver == InstantDriverAll) InstantTagEnd();
            _instantNextShot = 0f;
            _instantLoggedIdle = false;
            _instantLastFired = null;
            _instantHoldUntil.Clear();
        }

        private static void Tick(bool uiOpen)
        {
            InstantTagTick(InstantDriverAll, null, uiOpen);
        }
    }
}
