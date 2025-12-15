using UnityEngine;

public class PortalCameraController : MonoBehaviour
{
    public Transform playerCamera;    // MainCamera transform
    public Transform portalEntrada;   // Transform del portal de entrada
    public Transform portalSalida;    // Transform del portal de salida
    public Camera portalExitCamera;   // La cámara que renderiza al RenderTexture

    void LateUpdate()
    {
        if (playerCamera == null || portalEntrada == null || portalSalida == null || portalExitCamera == null)
            return;

        // Posición relativa del jugador respecto al portal de entrada
        Vector3 localPos = portalEntrada.InverseTransformPoint(playerCamera.position);
        // Reproyectamos esa posición al portal de salida
        Vector3 targetPos = portalSalida.TransformPoint(localPos);
        portalExitCamera.transform.position = targetPos;

        // Orientación: aplicamos la diferencia de rotación entre los portales
        Quaternion deltaRot = portalSalida.rotation * Quaternion.Inverse(portalEntrada.rotation);
        Quaternion targetRot = deltaRot * playerCamera.rotation;
        portalExitCamera.transform.rotation = targetRot;
    }
}
