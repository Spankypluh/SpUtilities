using UnityEngine;

namespace SpUtilities;

public interface IUIComponent
{
    void Initialize(GameObject uiObject, ExpandController expand);
}
