using SpUtilities.Behaviours;
using UnityEngine;

namespace SpUtilities.Models
{
    internal interface IUIPage
    {
        void Initialize(GameObject uiObject, ExpandController expand);
        void Move(int delta);
        void Activate();
    }
}
