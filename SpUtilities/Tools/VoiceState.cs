using GorillaNetworking;
using GorillaTag;
using Photon.Realtime;
using Photon.Voice.Unity;
using SpUtilities.Models.UI;
using System;

namespace SpUtilities.Tools
{
    internal static class VoiceState
    {
        public static Symbols For(Player player)
        {
            if (player == null) return Symbols.None;

            RigContainer container = RigLocator.FindContainer(player);

            if (container != null)
            {
                if (AutoMuteEnabled() && container.GetIsPlayerAutoMuted())
                    return Symbols.AutoMute;

                if (container.IsMutedFor(RigContainer.MuteReason.Manual))
                    return Symbols.MicMute;
            }

            return IsTalking(player, container) ? Symbols.Speaker : Symbols.None;
        }

        private static bool AutoMuteEnabled()
        {
            GorillaComputer computer = GorillaComputer.instance;
            if (computer == null) return false;

            return !string.Equals(computer.autoMuteType, "OFF", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsTalking(Player player, RigContainer container)
        {
            VRRig rig = container != null
                ? container.Rig
                : player.IsLocal ? RigLocator.LocalRig : null;
            if (rig == null) return false;

            if (container != null && container.IsMuted) return false;

            if (rig.remoteUseReplacementVoice || rig.localUseReplacementVoice ||
                GorillaComputer.instance?.voiceChatOn == "FALSE")
                return rig.SpeakingLoudness > rig.replacementVoiceLoudnessThreshold;

            if (player.IsLocal)
            {
                Recorder recorder = NetworkSystem.Instance?.LocalRecorder;
                return recorder != null && recorder.IsCurrentlyTransmitting;
            }

            if (container == null || container.Voice == null) return false;

            Speaker speaker = container.Voice.SpeakerInUse;
            if (speaker == null || !speaker.enabled) return false;

            return container.Voice.IsSpeaking;
        }
    }
}
