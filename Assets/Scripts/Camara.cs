using UnityEngine;

public class Camara : MonoBehaviour
{
    [Header("Arrastra aquí a tu Personaje")]
    public Transform objetivo;
    public Vector3 alturaPivote = new Vector3(0, 1.5f, 0);
    public float sensibilidadRaton = 3f;

    private float rotacionX = 0f;
    private float rotacionY = 15f;

    void Start()
    {
        // Esconde la flecha del ratón en el centro al jugar (Pulsa ESC para verla)
        Cursor.lockState = CursorLockMode.Locked;
    }

    void LateUpdate()
    {
        if (objetivo == null) return;

        // Leer el movimiento del ratón
        rotacionX += Input.GetAxis("Mouse X") * sensibilidadRaton;
        rotacionY -= Input.GetAxis("Mouse Y") * sensibilidadRaton;
        rotacionY = Mathf.Clamp(rotacionY, -25f, 60f); // Límite para no dar la vuelta completa arriba/abajo

        // Rotar y seguir al personaje suavemente
        transform.rotation = Quaternion.Euler(rotacionY, rotacionX, 0);
        transform.position = objetivo.position + alturaPivote;
    }
}