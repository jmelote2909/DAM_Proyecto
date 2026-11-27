using UnityEngine;
using TMPro;

public class ControlJugador : MonoBehaviour
{
    [Header("Movimiento y Carrera (Shift)")]
    public float velocidadCaminar = 4f;
    public float velocidadCorrer = 8f;
    public float fuerzaSalto = 5f;
    public Transform camaraTransform;

    [Header("Recolección de Aceituna")]
    public int kilosPorGolpe = 14;
    public float distanciaGolpe = 2.5f;
    public float tiempoEntreGolpes = 1.5f; // Duración de tu animación de golpe
    public int inventarioKilos = 0;

    [Header("Interfaz y Animaciones")]
    public TextMeshProUGUI textoPantalla;
    public Animator animador;

    private Rigidbody rb;
    private bool enSuelo;
    private Olivo ultimoOlivoGolpeado;
    private Vector3 direccionMovimiento;
    private bool estaCorriendo;
    private float proximoGolpePermitido = 0f; // Reloj de control para el bloqueo

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (camaraTransform == null && Camera.main != null)
            camaraTransform = Camera.main.transform;

        ActualizarTexto();
    }

    void Update()
    {
        // Comprobar si estamos en plena animación de golpe (bloquea controles)
        bool estaGolpeando = Time.time < proximoGolpePermitido;

        // Leer teclas WASD (si golpea, ponemos a 0 para que no lea movimiento)
        float movX = estaGolpeando ? 0f : Input.GetAxisRaw("Horizontal");
        float movZ = estaGolpeando ? 0f : Input.GetAxisRaw("Vertical");

        // Calcular dirección según hacia dónde mira la cámara (estilo GTA)
        Vector3 delante = camaraTransform.forward;
        Vector3 derecha = camaraTransform.right;
        delante.y = 0f;
        derecha.y = 0f;
        delante.Normalize();
        derecha.Normalize();

        direccionMovimiento = (delante * movZ + derecha * movX).normalized;

        // Comprobar si mantenemos pulsado Left Shift
        estaCorriendo = !estaGolpeando && Input.GetKey(KeyCode.LeftShift) && direccionMovimiento.magnitude > 0.1f;

        // Girar el personaje hacia donde camina (bloqueado al golpear)
        if (!estaGolpeando && direccionMovimiento.magnitude > 0.1f)
        {
            Quaternion rotacionObjetivo = Quaternion.LookRotation(direccionMovimiento);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotacionObjetivo, Time.deltaTime * 12f);
        }

        // Saltar con ESPACIO (bloqueado al golpear)
        if (!estaGolpeando && Input.GetKeyDown(KeyCode.Space) && enSuelo)
        {
            rb.AddForce(Vector3.up * fuerzaSalto, ForceMode.Impulse);
            enSuelo = false;
            if (animador != null) animador.SetTrigger("Saltar");
        }

        // Golpear con CLIC IZQUIERDO o E
        if ((Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E)) && !estaGolpeando)
        {
            proximoGolpePermitido = Time.time + tiempoEntreGolpes; // Bloquea hasta que termine la animación

            if (animador != null) animador.SetTrigger("Golpear");
            GolpearOlivo();
        }

        // Enviar velocidad al Animator (0 = quieto/golpeando, 1 = caminar, 2 = correr)
        if (animador != null)
        {
            float estadoVelocidad = estaGolpeando ? 0f : (direccionMovimiento.magnitude > 0.1f ? (estaCorriendo ? 2f : 1f) : 0f);
            animador.SetFloat("Velocidad", estadoVelocidad);
        }
    }

    void FixedUpdate()
    {
        // Si estamos golpeando, anulamos la velocidad horizontal para clocar los pies
        if (Time.time < proximoGolpePermitido)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        float velActual = estaCorriendo ? velocidadCorrer : velocidadCaminar;
        rb.linearVelocity = new Vector3(direccionMovimiento.x * velActual, rb.linearVelocity.y, direccionMovimiento.z * velActual);
    }

    void GolpearOlivo()
    {
        Collider[] objetosCercanos = Physics.OverlapSphere(transform.position, distanciaGolpe);

        foreach (Collider col in objetosCercanos)
        {
            Olivo olivo = col.GetComponent<Olivo>();
            if (olivo != null)
            {
                int recolectado = olivo.RecibirGolpe(kilosPorGolpe);
                inventarioKilos += recolectado;
                ultimoOlivoGolpeado = olivo;
                ActualizarTexto();
                break;
            }
        }
    }

    void ActualizarTexto()
    {
        if (textoPantalla == null) return;

        string info = "Inventario: " + inventarioKilos + " kg de aceituna\n";
        if (ultimoOlivoGolpeado != null)
            info += ultimoOlivoGolpeado.nombreOlivo + ": " + ultimoOlivoGolpeado.kilosActuales + " / " + ultimoOlivoGolpeado.kilosMaximos + " kg";
        else
            info += "Acércate a un olivo y haz Clic Izquierdo para varear";

        textoPantalla.text = info;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Suelo"))
        {
            enSuelo = true;
            Debug.Log("El personaje ha tocado el suelo");
        }
    }
}