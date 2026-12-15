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

[SpMod("Tag Gun", Order = 40)]
internal static class TagGun
{
    private const float TagGunRange = 10000.5f;

    private const float TagGunBeamLength = 60f;

    private const float TagGunShotInterval = 0.4f;

    private const float TagGunLineWidth = 0.015f;

    private const float TagGunLockAngle = 12f;

    private static readonly Color TagGunIdleColor = new Color(0.55f, 0.55f, 0.55f, 1f);

    private static readonly Color TagGunReadyColor = new Color(0.3f, 0.88f, 0.48f, 1f);

    private static readonly Color TagGunBlockedColor = new Color(0.88f, 0.36f, 0.36f, 1f);

    private static GunBeam _tagBeam;

    private static Vector3 _tagGunBeamEnd;

    private static float _tagGunNextShot;

    private static bool _tagLoggedAimLost;

    private static bool _tagLastHeld;

    private static string _tagLastLock;

    private static string _tagLastState;

    private static VRRig _tagLastFired;

    private static VRRig _tagCheckRig;

    private static float _tagCheckAt;

    private static void Disable()
    {
        if (_instantDriver == InstantDriverGun) InstantTagEnd();
        DestroyTagGunLine();
        _tagGunNextShot = 0f;
        _tagLoggedAimLost = false;
        _tagLastHeld = false;
        _tagLastLock = null;
        _tagLastState = null;
        _tagLastFired = null;
        _tagCheckRig = null;
        _tagCheckAt = 0f;
    }

    private static void Tick(bool uiOpen)
    {
        CheckTagResult();

        bool aiming = !uiOpen && ModInput.TagGunAimHeld;
        bool held = aiming && ModInput.TagGunHeld;
        if (aiming != _tagLastHeld)
        {
            _tagLastHeld = aiming;
            Logging.Info($"[TAG] held={aiming}");
        }

        if (!aiming)
        {
            DestroyTagGunLine();
            return;
        }

        Transform aim = GunAimTransform(false);
        if (aim == null)
        {
            if (!_tagLoggedAimLost)
            {
                _tagLoggedAimLost = true;
                Logging.Info("[TAG] aim unavailable");
            }

            DestroyTagGunLine();
            return;
        }

        _tagLoggedAimLost = false;

        VRRig target = UpdateTagGunLock(aim);
        string block = target == null ? null : TagGunBlockReason(target);
        bool ready = target != null && block == null;

        UpdateTagGunLine(aim, target, ready);
        LogTagGunState(target, block);

        if (!held || !ready || Time.time < _tagGunNextShot) return;

        if (!TagGunInstantTick(target, uiOpen)) return;

        _tagGunNextShot = Time.time + TagGunShotInterval;

        if (target != _tagLastFired)
        {
            _tagLastFired = target;
            Logging.Info($"[TAG] fired at {DescribeTagTarget(target)}");
        }
    }

    private static void LogTagGunState(VRRig target, string block)
    {
        string lockName = DescribeTagTarget(target);
        if (lockName != _tagLastLock)
        {
            _tagLastLock = lockName;
            Logging.Info($"[TAG] lock={lockName}");
        }

        string state = target == null ? "nolock" : block ?? "ready";
        if (state != _tagLastState)
        {
            _tagLastState = state;
            Logging.Info($"[TAG] state={state}");
        }
    }

    private static VRRig UpdateTagGunLock(Transform aim)
    {
        Vector3 origin = aim.position;
        Vector3 forward = aim.forward;

        VRRig target = RaycastTagGun(origin, forward, out Vector3 hitPoint);

        _tagGunBeamEnd = target != null ? hitPoint : origin + forward * TagGunBeamLength;
        return target;
    }

    private static VRRig RaycastTagGun(Vector3 origin, Vector3 forward, out Vector3 point)
    {
        point = origin + forward * TagGunBeamLength;

        if (Physics.Raycast(origin, forward, out RaycastHit hit, TagGunRange,
            TagGunPlayerMask(), QueryTriggerInteraction.Collide))
        {
            VRRig rig = hit.collider.GetComponentInParent<VRRig>();
            if (rig != null && !rig.isMyPlayer && rig != RigLocator.LocalRig)
            {
                point = hit.point;
                return rig;
            }
        }

        return ConeLockTagGun(origin, forward, out point);
    }

    private static VRRig ConeLockTagGun(Vector3 origin, Vector3 forward, out Vector3 point)
    {
        point = origin + forward * TagGunBeamLength;

        IReadOnlyList<RigContainer> containers = VRRigCache.ActiveRigContainers;
        if (containers == null) return null;

        VRRig best = null;
        float bestAngle = TagGunLockAngle;

        for (int i = 0; i < containers.Count; i++)
        {
            RigContainer container = containers[i];
            VRRig rig = container == null ? null : container.Rig;
            if (rig == null || rig.isMyPlayer || rig == RigLocator.LocalRig) continue;

            Vector3 head = TagGunAimPoint(rig);
            Vector3 toTarget = head - origin;
            if (toTarget.sqrMagnitude < 0.0001f) continue;

            float angle = Vector3.Angle(forward, toTarget);
            if (angle >= bestAngle) continue;

            bestAngle = angle;
            best = rig;
        }

        if (best == null) return null;

        point = TagGunAimPoint(best);
        return best;
    }

    private static string TagGunBlockReason(VRRig target)
    {
        NetworkSystem network = NetworkSystem.Instance;
        if (network == null || !network.InRoom) return "room";

        GorillaTagger tagger = GorillaTagger.hasInstance ? GorillaTagger.Instance : null;
        if (tagger == null) return "tagger";
        if (Time.time <= tagger.taggedTime + tagger.tagCooldown) return "cooldown";

        NetPlayer local = network.LocalPlayer;
        NetPlayer other = target.Creator;
        if (local == null || other == null || other == local) return "player";

        GorillaGameManager manager = GorillaGameManager.instance;
        if (manager == null) return "mode";
        if (!manager.LocalCanTag(local, other)) return "mode";

        return null;
    }

    private static void CheckTagResult()
    {
        if (_tagCheckRig == null || Time.time < _tagCheckAt) return;

        VRRig rig = _tagCheckRig;
        _tagCheckRig = null;

        NetworkSystem network = NetworkSystem.Instance;
        GorillaGameManager manager = GorillaGameManager.instance;
        NetPlayer local = network != null ? network.LocalPlayer : null;
        NetPlayer other = rig != null ? rig.Creator : null;
        if (manager == null || local == null || other == null) return;

        string result = manager.LocalCanTag(local, other) ? "NOT landed" : "landed";
        Logging.Info($"[TAG] result {DescribeTagTarget(rig)} {result}");
    }

    private static Vector3 TagGunAimPoint(VRRig rig)
    {
        Transform head = rig.head != null ? rig.head.rigTarget : null;
        return head != null ? head.position : rig.transform.position;
    }

    private static void UpdateTagGunLine(Transform aim, VRRig target, bool ready)
    {
        if (_tagBeam == null)
        {
            _tagBeam = new GunBeam("SpTagGunBeam", true);
            if (!_tagBeam.Valid) { _tagBeam = null; return; }
        }

        Color color = TagGunIdleColor;
        if (target != null) color = ready ? TagGunReadyColor : TagGunBlockedColor;

        _tagBeam.Update(aim.position, _tagGunBeamEnd, color, TagGunLineWidth, LocalScale(), target != null, false, Vector3.up);
    }

    private static void DestroyTagGunLine()
    {
        if (_tagBeam == null) return;

        _tagBeam.Destroy();
        _tagBeam = null;
    }

    private static bool TagGunInstantTick(VRRig target, bool uiOpen) => InstantTagTick(InstantDriverGun, target, uiOpen);

    internal static void MarkTagGunHit(VRRig target)
    {
        _tagCheckRig = target;
        _tagCheckAt = Time.time + 1f;

        float dist = _instantHasArchive
            ? Vector3.Distance(_instantArchive, target.transform.position)
            : -1f;
        Logging.Info($"[TAG] fire {DescribeTagTarget(target)} dist={dist:F1}m");

        if (_tagBeam != null) _tagBeam.Burst(TagGunAimPoint(target), TagGunReadyColor, LocalScale());
    }
}
