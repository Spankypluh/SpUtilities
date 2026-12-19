using GorillaGameModes;
using GorillaLocomotion;
using Object = UnityEngine.Object;
using Photon.Pun;
using SpUtilities.Models.Mods;
using SpUtilities.Tools;
using static SpUtilities.Models.Mods.ModSupport;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SpUtilities.Mods
{
    [SpMod("Fly", Order = 60)]
    internal static class Fly
    {
        private static void Tick(bool uiOpen)
        {
            if (!ModInput.FlyHeld) return;

            GTPlayer player = GTPlayer.Instance;
            if (player == null || player.headCollider == null) return;

            Vector3 forward = player.headCollider.transform.forward;
            player.transform.position += forward * (Time.deltaTime * ModConfig.FlySpeed * player.scale);

            if (player.playerRigidBody != null)
                player.playerRigidBody.linearVelocity = Vector3.zero;
        }
    }
}
