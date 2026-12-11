using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Input/Input Icons Database")]
public class InputIconsDatabase : ScriptableObject
{
    [SerializeField]
    private List<InputDeviceIcons> devices;

    public Sprite GetIcon(InputActionType action, InputDeviceType device)
    {
        foreach (var deviceIcons in devices)
        {
            if (deviceIcons.deviceType != device)
            {
                continue;
            }

            foreach (var entry in deviceIcons.icons)
            {
                if (entry.action == action)
                {
                    return entry.icon;
                }
            }
        }

        return null;
    }
}