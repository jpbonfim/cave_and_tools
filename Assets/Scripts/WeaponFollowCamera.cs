using UnityEngine;

/// <summary>
/// Faz a arma seguir a rotação da câmera (horizontal e vertical).
/// Coloque este script no WeaponHolder e atribua a câmera.
/// </summary>
[ExecuteInEditMode]
public class WeaponFollowCamera : MonoBehaviour
{
    [Header("Camera Reference")]
    [Tooltip("A câmera que a arma deve seguir")]
    public Transform cameraTransform;

    [Header("Position Settings")]
    [Tooltip("Posição local relativa à câmera")]
    public Vector3 localPosition = new Vector3(0.3f, -0.3f, 0.6f);

    [Header("Rotation Settings")]
    [Tooltip("Rotação adicional da arma (ajuste fino)")]
    public Vector3 rotationOffset = Vector3.zero;

    [Header("Smoothing")]
    [Tooltip("Suavização do movimento (0 = sem suavização, maior = mais suave)")]
    [Range(0f, 0.3f)]
    public float positionSmoothing = 0.1f;
    
    [Tooltip("Suavização da rotação (0 = sem suavização, maior = mais suave)")]
    [Range(0f, 0.3f)]
    public float rotationSmoothing = 0.05f;

    private Vector3 targetPosition;
    private Quaternion targetRotation;
    private Vector3 currentVelocity;

    void Start()
    {
        // Se não foi atribuída, tenta encontrar a câmera principal
        if (cameraTransform == null)
        {
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                cameraTransform = mainCam.transform;
            }
            else
            {
                Debug.LogError("[WeaponFollowCamera] Nenhuma câmera atribuída e Camera.main não encontrada!");
            }
        }
    }

    void LateUpdate()
    {
        if (cameraTransform == null) return;

        UpdateWeaponPosition();
    }

    void UpdateWeaponPosition()
    {
        // Calcula a posição target em world space
        targetPosition = cameraTransform.position + cameraTransform.TransformDirection(localPosition);
        
        // Calcula a rotação target (mesma da câmera + offset)
        targetRotation = cameraTransform.rotation * Quaternion.Euler(rotationOffset);

        // Aplica com suavização apenas em Play Mode
        bool isPlaying = Application.isPlaying;
        
        if (isPlaying && positionSmoothing > 0)
        {
            transform.position = Vector3.SmoothDamp(transform.position, targetPosition, ref currentVelocity, positionSmoothing);
        }
        else
        {
            transform.position = targetPosition;
        }

        if (isPlaying && rotationSmoothing > 0)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - rotationSmoothing);
        }
        else
        {
            transform.rotation = targetRotation;
        }
    }

#if UNITY_EDITOR
    void Update()
    {
        // No editor (fora do Play Mode), atualiza a posição em Update também
        if (!Application.isPlaying && cameraTransform != null)
        {
            UpdateWeaponPosition();
        }
    }
#endif

    // Métodos de debug para testar no editor
#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (cameraTransform == null) return;

        // Desenha uma linha da câmera até a arma
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(cameraTransform.position, transform.position);
        
        // Desenha a direção da arma
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, transform.forward * 0.5f);
    }
#endif
}
