using UnityEngine;
using UnityEngine.UI;

/// <summary>The interface is drawn into the virtual screen (canvas unit = art pixel), so the scale is always 1.</summary>
[RequireComponent(typeof(CanvasScaler))]
public class UIScale : MonoBehaviour
{
    void Awake()
    {
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        scaler.scaleFactor = 1f;
    }
}
