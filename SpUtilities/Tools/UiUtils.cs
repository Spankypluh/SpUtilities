using UnityEngine;

namespace SpUtilities.Tools
{
    internal static class UiUtils
    {
        public static void RemoveColliders(GameObject root)
        {
            if (root == null) return;

            foreach (Collider collider in root.GetComponentsInChildren<Collider>(true))
            {
                if (collider != null) Object.Destroy(collider);
            }
        }
    }
}
