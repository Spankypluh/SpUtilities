using Photon.Realtime;
using SpUtilities.Tools;

namespace SpUtilities.Behaviours.Networking
{
    internal sealed class MirrorInfo
    {
        public Player Owner;
        public int Page;
        public int SelectedMod;
        public bool SelectedModOn;
        public MediaBridge.Session Media;
    }
}
