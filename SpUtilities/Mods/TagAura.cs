using GorillaGameModes;
using GorillaLocomotion;
using Object = UnityEngine.Object;
using Photon.Pun;
using SpUtilities.Models.Mods;
using SpUtilities.Tools;
using static SpUtilities.Models.Mods.InstantTag;
using static SpUtilities.Models.Mods.ModSupport;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SpUtilities.Mods
{
    [SpMod("Tag Aura", Order = 50)]
    internal static class TagAura
    {
        private const int RingSegments = 40;

        private const float RingWidth = 0.02f;

        private static readonly Color AuraIdleColor = new Color(0.88f, 0.36f, 0.36f, 1f);

        private static readonly Color AuraReadyColor = new Color(0.3f, 0.88f, 0.48f, 1f);

        private static LineRenderer _ring;

        private static bool _ringFailed;

        private static void Disable()
        {
            if (_instantDriver == InstantDriverAura) InstantTagEnd();
            _instantNextShot = 0f;
            _instantLoggedIdle = false;
            _instantLastFired = null;
            DestroyRing();
        }

        private static void Tick(bool uiOpen)
        {
            bool held = !uiOpen && ModInput.TagAuraHeld;

            if (held) InstantTagTick(InstantDriverAura, null, uiOpen);

            UpdateRing(held);
        }

        private static bool AuraReady()
        {
            NetworkSystem network = NetworkSystem.Instance;
            if (network == null || !network.InRoom) return false;

            GorillaGameManager manager = GorillaGameManager.instance;
            if (manager == null) return false;

            NetPlayer local = network.LocalPlayer;
            if (local == null || !manager.LocalIsTagged(local)) return false;

            IReadOnlyList<RigContainer> containers = VRRigCache.ActiveRigContainers;
            if (containers == null) return false;

            for (int i = 0; i < containers.Count; i++)
            {
                RigContainer container = containers[i];
                VRRig rig = container == null ? null : container.Rig;
                if (rig == null || rig.isMyPlayer || rig == RigLocator.LocalRig) continue;

                NetPlayer other = rig.Creator;
                if (other == null || other == local) continue;
                if (!manager.LocalCanTag(local, other)) continue;
                if (InstantHolding(other)) continue;
                if (!WithinAura(rig)) continue;

                return true;
            }

            return false;
        }

        private static void UpdateRing(bool held)
        {
            if (!held)
            {
                DestroyRing();
                return;
            }

            VRRig localRig = RigLocator.LocalRig;
            if (localRig == null)
            {
                DestroyRing();
                return;
            }

            if (_ring == null)
            {
                if (_ringFailed) return;

                Material shared = EspMaterial();
                if (shared == null)
                {
                    _ringFailed = true;
                    return;
                }

                GameObject root = new GameObject("SpTagAuraRing");
                _ring = root.AddComponent<LineRenderer>();
                _ring.useWorldSpace = true;
                _ring.loop = true;
                _ring.positionCount = RingSegments;
                _ring.sharedMaterial = shared;
                _ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _ring.receiveShadows = false;
            }

            Transform body = localRig.bodyTransform != null ? localRig.bodyTransform : localRig.transform;
            Vector3 center = body.position;
            float width = RingWidth * LocalScale();
            Color color = AuraReady() ? AuraReadyColor : AuraIdleColor;

            _ring.enabled = true;
            _ring.startWidth = width;
            _ring.endWidth = width;
            _ring.startColor = color;
            _ring.endColor = color;

            for (int i = 0; i < RingSegments; i++)
            {
                float angle = Mathf.PI * 2f * i / RingSegments;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * TagAuraDistance;
                _ring.SetPosition(i, center + offset);
            }
        }

        private static void DestroyRing()
        {
            if (_ring == null) return;

            Object.Destroy(_ring.gameObject);
            _ring = null;
        }
    }
}
