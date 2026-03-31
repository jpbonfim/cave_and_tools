using UnityEngine;

/// <summary>
/// [DEPRECATED] Use WeaponFollowCamera para armas que seguem a câmera.
/// Este script apenas define posição/rotação local estática.
/// Útil apenas se a arma for filha direta da câmera.
/// </summary>
public class WeaponPositioner : MonoBehaviour
{
    [Header("Position Adjustment")]
    [Range(-2f, 2f)] public float xOffset = 0.3f;
    [Range(-2f, 2f)] public float yOffset = -0.3f;
    [Range(-2f, 2f)] public float zOffset = 0.6f;

    [Header("Rotation Adjustment")]
    [Range(-180f, 180f)] public float xRotation = 0f;
    [Range(-180f, 180f)] public float yRotation = 0f;
    [Range(-180f, 180f)] public float zRotation = 0f;

    [Header("Settings")]
    public bool updateInEditor = true;
    public bool updateInRuntime = true;

    void Update()
    {
        if (!updateInRuntime) return;
        ApplyTransform();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (!updateInEditor) return;
        ApplyTransform();
    }
#endif

    void ApplyTransform()
    {
        transform.localPosition = new Vector3(xOffset, yOffset, zOffset);
        transform.localEulerAngles = new Vector3(xRotation, yRotation, zRotation);
    }

    [ContextMenu("Print Current Position")]
    void PrintPosition()
    {
        Debug.Log($"Position: ({xOffset:F2}, {yOffset:F2}, {zOffset:F2})");
        Debug.Log($"Rotation: ({xRotation:F2}, {yRotation:F2}, {zRotation:F2})");
    }

    [ContextMenu("Reset to Default FPS Position")]
    void ResetToDefault()
    {
        xOffset = 0.3f;
        yOffset = -0.3f;
        zOffset = 0.6f;
        xRotation = 0f;
        yRotation = 0f;
        zRotation = 0f;
        ApplyTransform();
    }
}
