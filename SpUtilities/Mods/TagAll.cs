using System;
using System.Collections.Generic;
using System.Reflection;
using Object = UnityEngine.Object;
using GorillaGameModes;
using GorillaLocomotion;
using Photon.Pun;
using UnityEngine;
using static SpUtilities.ModSupport;
using static SpUtilities.InstantTag;

namespace SpUtilities;

[SpMod("Tag All", Order = 50)]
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
