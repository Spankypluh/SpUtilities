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

[SpMod("Skeleton ESP", Order = 20)]
internal static class SkeletonEsp
{
    private const float EspLineWidth = 0.01f;

    private const float EspHeadRadius = 0.15f;

    private const int EspPointCount = 28;

    private static readonly Color EspFallbackColor = new Color(0.3f, 1f, 0.4f, 1f);

    private static readonly Dictionary<VRRig, LineRenderer> EspLines = [];

    private static readonly Dictionary<VRRig, EspBoneSet> EspBoneSets = [];

    private static readonly HashSet<VRRig> EspSeen = new HashSet<VRRig>();

    private static readonly List<VRRig> EspRemove = [];

    private static readonly Dictionary<VRRig, Color> EspLastColor = [];

    private static int _espLastLoggedPlayers = -1;

    private static int _espLastLoggedVisible = -1;

    private static bool _espLoggedBones;

    private static bool _espLoggedShader;

    private static bool _espLoggedDraw;

    private static bool _espLoggedJoints;

    private static void Disable()
    {
        foreach (LineRenderer line in EspLines.Values)
        {
            if (line != null) DestroyEspLine(line);
        }

        EspLines.Clear();
        EspBoneSets.Clear();
        EspSeen.Clear();
        EspRemove.Clear();
        EspLastColor.Clear();
    }

    private static void Tick(bool uiOpen)
    {
        IReadOnlyList<RigContainer> containers = VRRigCache.ActiveRigContainers;
        if (containers == null)
        {
            Disable();
            return;
        }

        if (containers.Count != _espLastLoggedPlayers)
        {
            _espLastLoggedPlayers = containers.Count;
            Logging.Info($"[ESP] active rigs={containers.Count}");
        }

        EspSeen.Clear();

        for (int i = 0; i < containers.Count; i++)
        {
            RigContainer container = containers[i];
            VRRig rig = container == null ? null : container.Rig;
            if (rig == null || rig.isMyPlayer || rig == RigLocator.LocalRig) continue;

            EspSeen.Add(rig);

            if (!EspLines.TryGetValue(rig, out LineRenderer line) || line == null)
            {
                line = CreateEspLine();
                if (line == null) continue;
                EspLines[rig] = line;
            }

            UpdateEspSkeleton(rig, line);
        }

        int visible = 0;
        foreach (KeyValuePair<VRRig, LineRenderer> pair in EspLines)
        {
            if (pair.Value != null && pair.Value.enabled) visible++;
        }

        if (visible != _espLastLoggedVisible)
        {
            _espLastLoggedVisible = visible;
            Logging.Info($"[ESP] skeleton lines visible={visible} of {EspLines.Count}");
        }

        EspRemove.Clear();
        foreach (KeyValuePair<VRRig, LineRenderer> pair in EspLines)
        {
            if (pair.Key == null || !EspSeen.Contains(pair.Key))
                EspRemove.Add(pair.Key);
        }

        for (int i = 0; i < EspRemove.Count; i++)
        {
            VRRig rig = EspRemove[i];
            if (EspLines.TryGetValue(rig, out LineRenderer line) && line != null)
                DestroyEspLine(line);
            EspLines.Remove(rig);
            EspBoneSets.Remove(rig);
            EspLastColor.Remove(rig);
        }
    }

    private static void DestroyEspLine(LineRenderer line)
    {
        Material material = line.sharedMaterial;
        Object.Destroy(line.gameObject);
        if (material != null) Object.Destroy(material);
    }

    private sealed class EspBoneSet
    {
        public Transform Head;
        public Transform Body;
        public Transform ShoulderL;
        public Transform UpperL;
        public Transform ForeL;
        public Transform HandL;
        public Transform ShoulderR;
        public Transform UpperR;
        public Transform ForeR;
        public Transform HandR;
    }

    private static EspBoneSet GetEspBones(VRRig rig)
    {
        if (EspBoneSets.TryGetValue(rig, out EspBoneSet cached) && cached != null &&
            cached.Body != null && cached.ShoulderL != null && cached.ShoulderR != null &&
            cached.HandL != null && cached.HandR != null)
            return cached;

        EspBoneSet bones = ResolveEspBones(rig);
        if (bones != null) EspBoneSets[rig] = bones;

        return bones;
    }

    private static EspBoneSet ResolveEspBones(VRRig rig)
    {
        EspBoneSet bones = new EspBoneSet();

        SkinnedMeshRenderer skin = rig.mainSkin;
        Transform[] transforms = skin != null ? skin.bones : null;
        if (transforms != null && transforms.Length > 0)
        {
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform bone = transforms[i];
                if (bone == null) continue;

                string name = bone.name;
                if (name.Equals("head", StringComparison.OrdinalIgnoreCase)) bones.Head = bone;
                else if (name.Equals("body", StringComparison.OrdinalIgnoreCase)) bones.Body = bone;
                else if (name.Equals("shoulder.L", StringComparison.OrdinalIgnoreCase)) bones.ShoulderL = bone;
                else if (name.Equals("upper_arm.L", StringComparison.OrdinalIgnoreCase)) bones.UpperL = bone;
                else if (name.Equals("forearm.L", StringComparison.OrdinalIgnoreCase)) bones.ForeL = bone;
                else if (name.Equals("hand.L", StringComparison.OrdinalIgnoreCase)) bones.HandL = bone;
                else if (name.Equals("shoulder.R", StringComparison.OrdinalIgnoreCase)) bones.ShoulderR = bone;
                else if (name.Equals("upper_arm.R", StringComparison.OrdinalIgnoreCase)) bones.UpperR = bone;
                else if (name.Equals("forearm.R", StringComparison.OrdinalIgnoreCase)) bones.ForeR = bone;
                else if (name.Equals("hand.R", StringComparison.OrdinalIgnoreCase)) bones.HandR = bone;
            }
        }

        Transform root = rig.transform;
        if (bones.Head == null) bones.Head = NameUtils.FindChildRecursive(root, "head");
        if (bones.Body == null) bones.Body = NameUtils.FindChildRecursive(root, "body");
        if (bones.ShoulderL == null) bones.ShoulderL = NameUtils.FindChildRecursive(root, "shoulder.L");
        if (bones.UpperL == null) bones.UpperL = NameUtils.FindChildRecursive(root, "upper_arm.L");
        if (bones.ForeL == null) bones.ForeL = NameUtils.FindChildRecursive(root, "forearm.L");
        if (bones.HandL == null) bones.HandL = NameUtils.FindChildRecursive(root, "hand.L");
        if (bones.ShoulderR == null) bones.ShoulderR = NameUtils.FindChildRecursive(root, "shoulder.R");
        if (bones.UpperR == null) bones.UpperR = NameUtils.FindChildRecursive(root, "upper_arm.R");
        if (bones.ForeR == null) bones.ForeR = NameUtils.FindChildRecursive(root, "forearm.R");
        if (bones.HandR == null) bones.HandR = NameUtils.FindChildRecursive(root, "hand.R");

        if (bones.Body == null) bones.Body = rig.bodyTransform;
        bones.HandL = ResolveEspHand(rig.leftHand != null ? rig.leftHand.rigTarget : null, rig.leftHandTransform, bones.HandL);
        bones.HandR = ResolveEspHand(rig.rightHand != null ? rig.rightHand.rigTarget : null, rig.rightHandTransform, bones.HandR);

        if (bones.Body == null ||
            bones.ShoulderL == null || bones.UpperL == null || bones.ForeL == null || bones.HandL == null ||
            bones.ShoulderR == null || bones.UpperR == null || bones.ForeR == null || bones.HandR == null)
        {
            LogEspBonesUnavailable(rig, transforms);
            return null;
        }

        if (!_espLoggedJoints)
        {
            _espLoggedJoints = true;
            Logging.Info($"[ESP] joints SL={DescribeEspBone(bones.ShoulderL)} UL={DescribeEspBone(bones.UpperL)} FL={DescribeEspBone(bones.ForeL)} HL={DescribeEspBone(bones.HandL)} SR={DescribeEspBone(bones.ShoulderR)} UR={DescribeEspBone(bones.UpperR)} FR={DescribeEspBone(bones.ForeR)} HR={DescribeEspBone(bones.HandR)} body={DescribeEspBone(bones.Body)} head={DescribeEspBone(bones.Head)}");
        }

        return bones;
    }

    private static Transform ResolveEspHand(Transform target, Transform fallback, Transform bone)
    {
        if (target != null) return target;
        if (fallback != null) return fallback;
        return bone;
    }

    private static string DescribeEspBone(Transform bone) => bone == null ? "null" : $"{bone.name}@{bone.position}";

    private static void LogEspBonesUnavailable(VRRig rig, Transform[] transforms)
    {
        if (_espLoggedBones) return;
        _espLoggedBones = true;

        if (transforms == null || transforms.Length == 0)
        {
            Logging.Info($"[ESP] bones unavailable skin={(rig.mainSkin == null ? "null" : "empty")}");
            return;
        }

        string[] names = new string[transforms.Length];
        for (int i = 0; i < transforms.Length; i++)
            names[i] = transforms[i] == null ? "null" : transforms[i].name;

        Logging.Info($"[ESP] required bone missing. bones=[{string.Join(", ", names)}]");
    }

    private static LineRenderer CreateEspLine()
    {
        Material shared = EspMaterial();
        if (shared == null) return null;

        if (!_espLoggedShader)
        {
            _espLoggedShader = true;
            Logging.Info($"[ESP] line material shader={shared.shader.name}");
        }

        GameObject holder = new GameObject("SpESPSkeleton");
        LineRenderer line = holder.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = false;
        line.positionCount = EspPointCount;
        line.sharedMaterial = new Material(shared);
        line.numCapVertices = 2;
        line.numCornerVertices = 2;
        line.startWidth = EspLineWidth;
        line.endWidth = EspLineWidth;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.enabled = false;

        return line;
    }

    private static void UpdateEspSkeleton(VRRig rig, LineRenderer line)
    {
        EspBoneSet bones = GetEspBones(rig);
        if (bones == null)
        {
            line.enabled = false;
            return;
        }

        Transform headTarget = rig.head != null ? rig.head.rigTarget : null;
        if (headTarget == null && bones.Head == null)
        {
            line.enabled = false;
            return;
        }

        float scale = rig.scaleFactor;
        if (scale <= 0f) scale = 1f;

        GTPlayer player = GTPlayer.Instance;
        Camera camera = player != null ? player.mainCamera : null;
        Vector3 camRight = camera != null ? camera.transform.right : Vector3.right;
        Vector3 camUp = camera != null ? camera.transform.up : Vector3.up;

        Vector3 shoulderL = bones.ShoulderL.position;
        Vector3 upperL = bones.UpperL.position;
        Vector3 foreL = bones.ForeL.position;
        Vector3 handL = bones.HandL.position;
        Vector3 shoulderR = bones.ShoulderR.position;
        Vector3 upperR = bones.UpperR.position;
        Vector3 foreR = bones.ForeR.position;
        Vector3 handR = bones.HandR.position;
        Vector3 hub = (shoulderL + shoulderR) * 0.5f;
        Vector3 bodyBottom = bones.Body.position;

        Vector3 headCenter = headTarget != null ? headTarget.position : bones.Head.position;
        float radius = EspHeadRadius * scale;
        Vector3 ringBottom = headCenter - camUp * radius;

        line.enabled = true;
        line.startWidth = EspLineWidth * scale;
        line.endWidth = EspLineWidth * scale;

        Color color = EspRigColor(rig);
        color.a = 1f;
        line.startColor = color;
        line.endColor = color;

        Material lineMaterial = line.sharedMaterial;
        if (lineMaterial != null && lineMaterial.HasProperty("_Color"))
            lineMaterial.SetColor("_Color", color);

        if (!EspLastColor.TryGetValue(rig, out Color last) || !SameColor(last, color))
        {
            EspLastColor[rig] = color;
            Logging.Info($"[ESP] color={DescribeTagTarget(rig)} idx={rig.setMatIndex} rgba={color.r:F2},{color.g:F2},{color.b:F2} player={DescribeColor(rig.playerColor)}");
        }

        if (!_espLoggedDraw)
        {
            _espLoggedDraw = true;
            Logging.Info($"[ESP] drawing head={headCenter} hub={hub} handL={handL} handR={handR} scale={scale}");
        }

        int index = 0;
        line.SetPosition(index++, handL);
        line.SetPosition(index++, foreL);
        line.SetPosition(index++, upperL);
        line.SetPosition(index++, shoulderL);
        line.SetPosition(index++, hub);
        line.SetPosition(index++, ringBottom);

        for (int k = 1; k <= 11; k++)
        {
            float angle = (270f + k * 30f) * Mathf.Deg2Rad;
            Vector3 offset = (camRight * Mathf.Cos(angle) + camUp * Mathf.Sin(angle)) * radius;
            line.SetPosition(index++, headCenter + offset);
        }

        line.SetPosition(index++, ringBottom);
        line.SetPosition(index++, hub);
        line.SetPosition(index++, shoulderR);
        line.SetPosition(index++, upperR);
        line.SetPosition(index++, foreR);
        line.SetPosition(index++, handR);
        line.SetPosition(index++, foreR);
        line.SetPosition(index++, upperR);
        line.SetPosition(index++, shoulderR);
        line.SetPosition(index++, hub);
        line.SetPosition(index++, bodyBottom);
    }

    private static void GetEspSwatchStyle(VRRig rig, out Material material, out Color color)
    {
        int index = rig.setMatIndex;

        material = index > 0
                   && rig.materialsToChangeTo != null
                   && index < rig.materialsToChangeTo.Length
            ? rig.materialsToChangeTo[index]
            : rig.scoreboardMaterial;

        color = index == 0
            ? rig.playerColor
            : material != null ? ReadSwatchColor(material) : rig.playerColor;

        if (color.a < 0.1f) color.a = 1f;
    }

    private static Color ReadSwatchColor(Material material)
    {
        if (material == null) return Color.clear;

        bool found = false;
        Color best = Color.clear;

        if (material.HasProperty("_Color"))
        {
            best = material.GetColor("_Color");
            found = best.a >= 0.1f;
        }

        if (material.HasProperty("_BaseColor"))
        {
            Color value = material.GetColor("_BaseColor");
            if (value.a >= 0.1f && (!found || (IsTinted(value) && !IsTinted(best))))
            {
                best = value;
                found = true;
            }
        }

        return found ? best : Color.clear;
    }

    private static Color EspRigColor(VRRig rig)
    {
        GetEspSwatchStyle(rig, out _, out Color color);
        if (IsTinted(color)) return color;

        Material skin = rig.myDefaultSkinMaterialInstance;
        if (skin != null)
        {
            Color live = skin.color;
            live.a = 1f;
            if (IsTinted(live)) return live;
        }

        Color player = rig.playerColor;
        player.a = 1f;
        if (IsTinted(player)) return player;

        return EspFallbackColor;
    }

    private static bool IsTinted(Color color)
    {
        if (color.a < 0.1f) return false;
        if (color.r + color.g + color.b < 0.05f) return false;

        return !(color.r > 0.92f && color.g > 0.92f && color.b > 0.92f);
    }

    private static bool SameColor(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < 0.01f
        && Mathf.Abs(a.g - b.g) < 0.01f
        && Mathf.Abs(a.b - b.b) < 0.01f;

    private static string DescribeColor(Color color) =>
        $"{color.r:F2},{color.g:F2},{color.b:F2}";
}
