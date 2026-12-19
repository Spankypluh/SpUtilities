using GorillaGameModes;
using GorillaLocomotion;
using Object = UnityEngine.Object;
using Photon.Pun;
using SpUtilities.Tools;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SpUtilities.Models.Mods
{
    internal static class ModSupport
    {
        internal static Material _espMaterial;

        internal static bool _espMaterialFailed;

        internal static Material EspMaterial()
        {
            if (_espMaterial != null) return _espMaterial;
            if (_espMaterialFailed) return null;

            Shader shader = Shader.Find("Hidden/Internal-Colored");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("GUI/Text Shader");

            if (shader == null)
            {
                _espMaterialFailed = true;
                Logging.Error("ESP could not find a line shader.");
                return null;
            }

            _espMaterial = new Material(shader);
            if (_espMaterial.HasProperty("_Color")) _espMaterial.SetColor("_Color", Color.white);
            if (_espMaterial.HasProperty("_ZTest")) _espMaterial.SetInt("_ZTest", 8);
            if (_espMaterial.HasProperty("_ZWrite")) _espMaterial.SetInt("_ZWrite", 0);
            if (_espMaterial.HasProperty("_SrcBlend")) _espMaterial.SetInt("_SrcBlend", 5);
            if (_espMaterial.HasProperty("_DstBlend")) _espMaterial.SetInt("_DstBlend", 10);
            _espMaterial.renderQueue = 4000;

            return _espMaterial;
        }

        internal static string DescribeTagTarget(VRRig rig)
        {
            if (rig == null) return "none";

            NetPlayer player = rig.Creator;
            string name = player != null ? player.NickName : null;
            if (string.IsNullOrEmpty(name)) name = rig.playerNameVisible;
            if (string.IsNullOrEmpty(name)) name = rig.name;

            return name;
        }

        internal static Transform GunAimTransform(bool isLeftHand)
        {
            GTPlayer player = GTPlayer.Instance;
            if (player == null) return null;

            if (ModConfig.EffectivePlacement == UiPlacement.Forearm)
            {
                Transform hand = player.GetControllerTransform(isLeftHand);
                if (hand != null) return hand;
            }

            Camera camera = player.mainCamera;
            return camera != null ? camera.transform : null;
        }

        internal static int TagGunPlayerMask() =>
            UnityLayer.GorillaTagCollider.ToLayerMask()
            | UnityLayer.GorillaBodyCollider.ToLayerMask()
            | UnityLayer.GorillaHead.ToLayerMask();

        internal static int TagGunSurfaceMask() =>
            Physics.DefaultRaycastLayers
            & ~UnityLayer.GorillaTagCollider.ToLayerMask()
            & ~UnityLayer.GorillaBodyCollider.ToLayerMask()
            & ~UnityLayer.GorillaHead.ToLayerMask()
            & ~UnityLayer.GorillaHand.ToLayerMask();

        internal static float LocalScale()
        {
            VRRig local = RigLocator.LocalRig;
            float scale = local != null ? local.scaleFactor : 1f;
            return scale > 0f ? scale : 1f;
        }
    }
}
