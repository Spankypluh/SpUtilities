using System;
using System.Collections.Generic;
using System.Reflection;
using Object = UnityEngine.Object;
using GorillaGameModes;
using GorillaLocomotion;
using Photon.Pun;
using UnityEngine;
using static SpUtilities.ModSupport;

namespace SpUtilities;

[SpMod("Fly", Order = 10)]
internal static class Fly
{
    private const float FlySpeed = 10f;

    private static void Tick(bool uiOpen)
    {
        if (!ModInput.FlyHeld) return;

        GTPlayer player = GTPlayer.Instance;
        if (player == null || player.headCollider == null) return;

        Vector3 forward = player.headCollider.transform.forward;
        player.transform.position += forward * (Time.deltaTime * FlySpeed * player.scale);

        if (player.playerRigidBody != null)
            player.playerRigidBody.linearVelocity = Vector3.zero;
    }
}
