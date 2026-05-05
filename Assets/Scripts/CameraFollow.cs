using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target to Follow")]
    public Transform target;

    [Header("Camera Offset")]
    // Posición relativa a la bruja: 3 unidades arriba y 6 unidades hacia atrás
    public Vector3 offset = new Vector3(0, 3f, -6f); 

    [Header("Follow Smoothness")]
    public float smoothSpeed = 5f;

    void LateUpdate()
    {
        if (target == null) return;

        // Calcular la posición deseada
        Vector3 desiredPosition = target.position + offset;

        // Interpolar (suavizar) la transición entre la posición actual y la deseada
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);

        // Hacer que la cámara mire hacia la bruja (un poco más arriba de los pies)
        transform.LookAt(target.position + Vector3.up * 1.5f);
    }
}
