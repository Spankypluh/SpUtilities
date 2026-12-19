using GorillaGameModes;
using GorillaLocomotion;
using Object = UnityEngine.Object;
using Photon.Pun;
using Photon.Realtime;
using SpUtilities.Mods;
using SpUtilities.Tools;
using static SpUtilities.Models.Mods.ModSupport;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace SpUtilities.Models.Mods
{
    internal static class InstantTag
    {
        internal const float TagAllShotInterval = 0.4f;

        internal const float InstantHoldTime = 1f;

        internal const int InstantTeleportSends = 3;

        internal const int InstantWaitFrames = 2;

        internal const byte PunSendSerializeReliable = 206;

        internal const int InstantDriverNone = 0;

        internal const int InstantDriverGun = 1;

        internal const int InstantDriverAll = 2;

        internal const int InstantDriverAura = 3;

        internal static float TagAuraDistance => ModConfig.TagAuraRadius;

        internal static float _instantNextShot;

        internal static bool _instantLoggedIdle;

        internal static VRRig _instantLastFired;

        internal static int _instantDriver;

        internal static int _instantWaitFrames;

        internal static VRRig _instantTarget;

        internal static Vector3 _instantArchive;

        internal static Vector3 _instantDestination;

        internal static bool _instantHasArchive;

        internal static readonly Dictionary<NetPlayer, float> _instantHoldUntil = [];

        internal static MethodInfo _instantSerializeMethod;

        internal static bool _instantSerializeResolved;

        internal static FieldInfo _instantNetViewField;

        internal static bool _instantNetViewResolved;

        internal static bool InstantTagTick(int driver, VRRig aim, bool uiOpen)
        {
            NetworkSystem network = NetworkSystem.Instance;
            if (network == null || !network.InRoom)
            {
                InstantTagEnd();
                return false;
            }

            GorillaGameManager manager = GorillaGameManager.instance;
            if (manager == null) return false;

            NetPlayer local = network.LocalPlayer;
            if (local == null) return false;

            if (!manager.LocalIsTagged(local))
            {
                InstantTagEnd();
                if (!_instantLoggedIdle)
                {
                    _instantLoggedIdle = true;
                    Logging.Info("[TAG] waiting: not tagged");
                }
                return false;
            }

            if (_instantLoggedIdle)
            {
                _instantLoggedIdle = false;
                Logging.Info("[TAG] active: tagged");
            }

            if (_instantDriver != InstantDriverNone)
            {
                InstantTagAdvance(manager, local);
                return false;
            }

            if (Time.time < _instantNextShot) return false;

            if (network.IsMasterClient)
                return InstantTagMaster(manager, local, driver, aim);

            GorillaTagger tagger = GorillaTagger.hasInstance ? GorillaTagger.Instance : null;
            if (tagger == null) return false;
            if (Time.time <= tagger.taggedTime + tagger.tagCooldown) return false;

            VRRig target;
            if (driver == InstantDriverGun) target = aim;
            else if (driver == InstantDriverAura) target = FindTagAllTarget(manager, local, TagAuraDistance);
            else target = FindTagAllTarget(manager, local);
            if (target == null) return false;

            NetPlayer other = target.Creator;
            if (other == null || other == local || !manager.LocalCanTag(local, other)) return false;

            return InstantTagFire(target, driver);
        }

        internal static VRRig FindTagAllTarget(GorillaGameManager manager, NetPlayer local, float maxDistance = -1f)
        {
            IReadOnlyList<RigContainer> containers = VRRigCache.ActiveRigContainers;
            if (containers == null) return null;

            VRRig localRig = null;
            if (maxDistance >= 0f)
            {
                localRig = RigLocator.LocalRig;
                if (localRig == null) return null;
            }

            VRRig best = null;
            float bestDistance = maxDistance;

            for (int i = 0; i < containers.Count; i++)
            {
                RigContainer container = containers[i];
                VRRig rig = container == null ? null : container.Rig;
                if (rig == null || rig.isMyPlayer || rig == RigLocator.LocalRig) continue;

                NetPlayer other = rig.Creator;
                if (other == null || other == local) continue;
                if (!manager.LocalCanTag(local, other)) continue;
                if (InstantHolding(other)) continue;

                if (maxDistance < 0f) return rig;

                float distance = Vector3.Distance(rig.transform.position, localRig.transform.position);
                if (distance > maxDistance) continue;
                if (best != null && distance >= bestDistance) continue;

                bestDistance = distance;
                best = rig;
            }

            return best;
        }

        internal static bool WithinAura(VRRig rig)
        {
            if (rig == null) return false;

            VRRig localRig = RigLocator.LocalRig;
            if (localRig == null) return false;

            return Vector3.Distance(rig.transform.position, localRig.transform.position) <= TagAuraDistance;
        }

        internal static bool InstantHolding(NetPlayer player)
        {
            if (!_instantHoldUntil.TryGetValue(player, out float until)) return false;
            if (Time.time < until) return true;

            _instantHoldUntil.Remove(player);
            return false;
        }

        internal static bool InstantTagFire(VRRig target, int driver)
        {
            VRRig localRig = RigLocator.LocalRig;
            if (localRig == null) return false;

            _instantArchive = localRig.transform.position;
            _instantDestination = target.transform.position;
            _instantHasArchive = true;

            if (!InstantPushPosition(localRig, _instantDestination))
            {
                localRig.transform.position = _instantArchive;
                _instantHasArchive = false;
                return false;
            }

            _instantDriver = driver;
            _instantTarget = target;
            _instantWaitFrames = 0;

            Logging.Info($"[TAG] instant on {DescribeTagTarget(target)}");
            return true;
        }

        internal static void InstantTagAdvance(GorillaGameManager manager, NetPlayer local)
        {
            _instantWaitFrames++;
            if (_instantWaitFrames < InstantWaitFrames) return;

            VRRig target = _instantTarget;
            int driver = _instantDriver;
            _instantTarget = null;
            _instantDriver = InstantDriverNone;

            VRRig localRig = RigLocator.LocalRig;
            bool pushed = localRig != null && InstantPushPosition(localRig, _instantDestination);

            if (pushed && target != null)
            {
                NetPlayer other = target.Creator;
                if (other != null && other != local && manager.LocalCanTag(local, other))
                {
                    GameMode.ReportTag(other);
                    _instantHoldUntil[other] = Time.time + InstantHoldTime;

                    if (target != _instantLastFired)
                    {
                        _instantLastFired = target;
                        Logging.Info($"[TAG] tagged {DescribeTagTarget(target)}");
                    }

                    if (driver == InstantDriverGun) TagGun.MarkTagGunHit(target);

                    GorillaTagger tagger = GorillaTagger.hasInstance ? GorillaTagger.Instance : null;
                    if (tagger != null)
                        tagger.StartVibration(false, tagger.tagHapticStrength, tagger.tagHapticDuration);
                }
                else
                {
                    Logging.Info("[TAG] target no longer taggable");
                }
            }
            else
            {
                Logging.Info("[TAG] rig serialize unavailable, tag skipped");
            }

            InstantTagEnd();
            _instantNextShot = Time.time + TagAllShotInterval;
        }

        internal static bool InstantTagMaster(GorillaGameManager manager, NetPlayer local, int driver, VRRig aim)
        {
            GorillaTagManager tagManager = manager as GorillaTagManager;
            bool directInfection = tagManager != null && !tagManager.isCurrentlyTag;

            int reported = 0;

            if (driver == InstantDriverGun)
            {
                if (aim != null && InstantTagMasterOne(manager, tagManager, directInfection, local, aim))
                    reported++;
            }
            else
            {
                IReadOnlyList<RigContainer> containers = VRRigCache.ActiveRigContainers;
                if (containers != null)
                {
                    for (int i = 0; i < containers.Count; i++)
                    {
                        RigContainer container = containers[i];
                        VRRig rig = container == null ? null : container.Rig;
                        if (rig == null || rig.isMyPlayer || rig == RigLocator.LocalRig) continue;
                        if (driver == InstantDriverAura && !WithinAura(rig)) continue;
                        if (InstantTagMasterOne(manager, tagManager, directInfection, local, rig)) reported++;
                    }
                }
            }

            _instantNextShot = Time.time + TagAllShotInterval;
            if (reported == 0) return false;

            GorillaTagger tagger = GorillaTagger.hasInstance ? GorillaTagger.Instance : null;
            if (tagger != null)
                tagger.StartVibration(false, tagger.tagHapticStrength, tagger.tagHapticDuration);

            return true;
        }

        internal static bool InstantTagMasterOne(GorillaGameManager manager, GorillaTagManager tagManager, bool directInfection, NetPlayer local, VRRig rig)
        {
            NetPlayer other = rig.Creator;
            if (other == null || other == local) return false;
            if (!manager.LocalCanTag(local, other)) return false;

            if (directInfection)
            {
                tagManager.AddLastTagged(other, local);
                tagManager.HandleTagBroadcast(other, local);
                GameMode.BroadcastTag(other, local);
                tagManager.AddInfectedPlayer(other);
            }
            else
            {
                GameMode.ReportTag(other);
            }

            Logging.Info($"[TAG] master tagged {DescribeTagTarget(rig)}");
            return true;
        }

        internal static bool InstantPushPosition(VRRig localRig, Vector3 destination)
        {
            localRig.transform.position = destination;
            localRig.justTeleportedSendsRemaining = InstantTeleportSends;
            return SendRigSerialize(localRig);
        }

        internal static void InstantTagEnd()
        {
            _instantTarget = null;
            _instantDriver = InstantDriverNone;
            _instantWaitFrames = 0;

            if (!_instantHasArchive) return;
            _instantHasArchive = false;

            VRRig localRig = RigLocator.LocalRig;
            if (localRig == null) return;

            Vector3 current = localRig.transform.position;
            if ((current - _instantDestination).sqrMagnitude < (current - _instantArchive).sqrMagnitude)
                localRig.transform.position = _instantArchive;

            localRig.justTeleportedSendsRemaining = InstantTeleportSends;
            SendRigSerialize(localRig);
        }

        internal static bool SendRigSerialize(VRRig rig)
        {
            try
            {
                PhotonView view = InstantRigView(rig);
                if (view == null)
                {
                    Logging.Error("[TAG] rig photon view unavailable");
                    return false;
                }

                Player master = PhotonNetwork.MasterClient;
                if (master == null)
                {
                    Logging.Error("[TAG] master unavailable");
                    return false;
                }

                List<object> serialized = InstantSerializeWrite(view);
                if (serialized == null || serialized.Count == 0)
                {
                    Logging.Error("[TAG] rig serialize produced no data");
                    return false;
                }

                object[] payload = new object[3];
                payload[0] = PhotonNetwork.ServerTimestamp;
                payload[1] = null;
                payload[2] = serialized.ToArray();

                Photon.Realtime.RaiseEventOptions options = new Photon.Realtime.RaiseEventOptions
                {
                    TargetActors = new int[] { master.ActorNumber }
                };

                PhotonNetwork.NetworkingClient.OpRaiseEvent(
                    PunSendSerializeReliable,
                    payload,
                    options,
                    ExitGames.Client.Photon.SendOptions.SendReliable);

                return true;
            }
            catch (Exception exception)
            {
                Logging.Error($"[TAG] serialize failed: {exception.Message}");
                return false;
            }
        }

        internal static List<object> InstantSerializeWrite(PhotonView view)
        {
            if (!_instantSerializeResolved)
            {
                _instantSerializeMethod = typeof(PhotonNetwork).GetMethod(
                    "OnSerializeWrite",
                    BindingFlags.Static | BindingFlags.NonPublic,
                    null,
                    new Type[] { typeof(PhotonView) },
                    null);
                _instantSerializeResolved = true;

                if (_instantSerializeMethod == null)
                    Logging.Error("[TAG] OnSerializeWrite not found");
            }

            if (_instantSerializeMethod == null) return null;
            return _instantSerializeMethod.Invoke(null, new object[] { view }) as List<object>;
        }

        internal static PhotonView InstantRigView(VRRig rig)
        {
            if (rig == null) return null;

            if (!_instantNetViewResolved)
            {
                _instantNetViewField = typeof(VRRig).GetField(
                    "netView",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                _instantNetViewResolved = true;

                if (_instantNetViewField == null)
                    Logging.Error("[TAG] rig netView field not found");
            }

            if (_instantNetViewField == null) return null;

            NetworkView netView = _instantNetViewField.GetValue(rig) as NetworkView;
            return netView == null ? null : netView.GetView;
        }
    }
}
