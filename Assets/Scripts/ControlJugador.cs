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
    public float distanciaGolpe = 5.5f;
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
    private InventarioObjeto inventarioEquipado = null; // Inventario que ha cogido el jugador (en la mano o el del vehículo)
    private VehiculoConducible vehiculoActual = null; // Vehículo en el que va montado
    private RigidbodyInterpolation interpolacionOriginal;

    void OnEnable()
    {
        Olivo.OnOlivoActualizado += AlActualizarOlivo;
    }

    void OnDisable()
    {
        Olivo.OnOlivoActualizado -= AlActualizarOlivo;
    }

    void AlActualizarOlivo(Olivo olivo)
    {
        if (olivo == ultimoOlivoGolpeado)
        {
            ActualizarTexto();
        }
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (camaraTransform == null && Camera.main != null)
            camaraTransform = Camera.main.transform;

        ActualizarTexto();
    }

    void Update()
    {
        // Montado en un vehículo: el jugador solo puede bajarse con F
        if (vehiculoActual != null)
        {
            if (Input.GetKeyDown(KeyCode.F))
                BajarDelVehiculo();
            return;
        }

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
        estaCorriendo = !estaGolpeando && Input.GetKey(KeyCode.LeftShift) 
            && direccionMovimiento.magnitude > 0.1f;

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

        // Golpear con CLIC IZQUIERDO
        if (Input.GetMouseButtonDown(0) && !estaGolpeando)
        {
            proximoGolpePermitido = Time.time + tiempoEntreGolpes;

            if (animador != null) animador.SetTrigger("Golpear");
            GolpearOlivo();
        }

        // Transferir inventario con E
        if (!estaGolpeando && Input.GetKeyDown(KeyCode.E))
        {
            Debug.Log("Se ha pulsado E");
            TransferirInventario();
        }

        // Recoger/Soltar inventario con F
        if (!estaGolpeando && Input.GetKeyDown(KeyCode.F))
        {
            RecogerSoltarInventario();
            ActualizarTexto(); // Mostrar u ocultar la línea del objeto en el HUD
        }

        // Enviar velocidad al Animator (0 = quieto/golpeando, 1 = caminar, 2 = correr)
        if (animador != null)
        {
            float estadoVelocidad = 
                estaGolpeando ? 0f : (direccionMovimiento.magnitude > 0.1f ? (estaCorriendo ? 2f : 1f) : 0f);
            animador.SetFloat("Velocidad", estadoVelocidad);
        }
    }

    void FixedUpdate()
    {
        // Montado, el movimiento lo controla VehiculoConducible
        if (vehiculoActual != null) return;

        // Si estamos golpeando, anulamos la velocidad horizontal para clocar los pies
        if (Time.time < proximoGolpePermitido)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            return;
        }

        float velActual = estaCorriendo ? velocidadCorrer : velocidadCaminar;
        rb.linearVelocity = new Vector3(
            direccionMovimiento.x * velActual, 
            rb.linearVelocity.y, 
            direccionMovimiento.z * velActual
            );
    }

    void GolpearOlivo()
    {
        //Debug.Log($"[GolpearOlivo] Buscando olivos a distancia {distanciaGolpe}");
        Collider[] objetosCercanos = Physics.OverlapSphere(transform.position, distanciaGolpe);
        //Debug.Log($"[GolpearOlivo] Encontrados {objetosCercanos.Length} objetos cercanos");

        foreach (Collider col in objetosCercanos)
        {
            //Debug.Log($"[GolpearOlivo] Objeto encontrado: {col.gameObject.name}, Tag: {col.tag}");

            // Solo procesar objetos con tag "Arbol"
            if (!col.CompareTag("Arbol"))
            {
                //Debug.Log($"[GolpearOlivo] {col.gameObject.name} no es un árbol, saltando...");
                continue;
            }

            // Buscar el script Olivo en el mismo GameObject o en el padre
            Olivo olivo = col.GetComponent<Olivo>();
            if (olivo == null)
                olivo = col.GetComponentInParent<Olivo>();

            if (olivo != null)
            {
                //Debug.Log($"[GolpearOlivo] ¡Golpeando olivo: {olivo.nombreOlivo}!");
                int recolectado = olivo.RecibirGolpe(kilosPorGolpe);
                inventarioKilos += recolectado;
                ultimoOlivoGolpeado = olivo;
                //Debug.Log($"[GolpearOlivo] Recolectados {recolectado} kilos. Total: {inventarioKilos} kg");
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
            info += ultimoOlivoGolpeado.nombreOlivo + ": " +
                ultimoOlivoGolpeado.kilosActuales + " / " + 
                ultimoOlivoGolpeado.kilosMaximos + " kg";
        else
            info += "Acércate a un olivo y haz Clic Izquierdo para varear";

        // Línea extra con el inventario del objeto que lleva o del vehículo que conduce
        InventarioObjeto objeto = inventarioEquipado;
        if (objeto != null)
            info += "\n" + objeto.gameObject.name + ": " + objeto.kilosActuales + " / " + objeto.kilosMaximos + " kg";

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

    void TransferirInventario()
    {
        Collider[] objetosCercanos = Physics.OverlapSphere(transform.position, distanciaGolpe);

        foreach (Collider col in objetosCercanos)
        {
            // Solo procesar objetos con tag "Inventario"
            if (!col.CompareTag("Inventario"))
                continue;

            // Buscar el script InventarioObjeto
            InventarioObjeto inventario = col.GetComponent<InventarioObjeto>();
            if (inventario == null)
                inventario = col.GetComponentInParent<InventarioObjeto>();

            if (inventario != null && inventarioKilos > 0)
            {
                // Transferir todos los kilos del jugador al objeto inventario
                int kilosTransferidos = inventario.RecibirKilos(inventarioKilos);
                inventarioKilos -= kilosTransferidos;

                Debug.Log($"[Inventario] Transferencia: +{kilosTransferidos} kg al {col.gameObject.name}");
                Debug.Log($"[Inventario] Estado jugador: {inventarioKilos} kg |" +
                    $" {col.gameObject.name}: {inventario.kilosActuales}/{inventario.kilosMaximos} kg");

                ActualizarTexto();
                break;
            }
            else if (inventario != null && inventarioKilos == 0)
            {
                Debug.Log("[Inventario] El jugador no tiene kilos para transferir");
            }
        }
    }

    void SubirAlVehiculo(VehiculoConducible vehiculo, InventarioObjeto asiento)
    {
        vehiculoActual = vehiculo;
        inventarioEquipado = asiento;

        // Parar al jugador y apagar su física para que no empuje el vehículo
        direccionMovimiento = Vector3.zero;
        estaCorriendo = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        interpolacionOriginal = rb.interpolation;
        rb.interpolation = RigidbodyInterpolation.None;
        rb.isKinematic = true;
        rb.detectCollisions = false;
        if (animador != null) animador.SetFloat("Velocidad", 0f);

        // Colocar al jugador encima, mirando hacia el frente del vehículo
        transform.SetParent(asiento.transform);
        transform.localPosition = new Vector3(0, asiento.posicionEnMano.y, asiento.posicionEnMano.z);
        transform.localRotation = Quaternion.Euler(0f, vehiculo.frenteInvertido ? 180f : 0f, 0f);

        vehiculo.IniciarConduccion();
        Debug.Log($"[Vehículo] Se subió al {vehiculo.gameObject.name}");
    }

    void BajarDelVehiculo()
    {
        vehiculoActual.DetenerConduccion();

        // Dejar al jugador de pie a un lado del vehículo
        Vector3 lado = vehiculoActual.transform.right;
        lado.y = 0f;
        lado.Normalize();
        Vector3 posicionBajada = vehiculoActual.transform.position + lado * vehiculoActual.distanciaBajada;
        posicionBajada.y = transform.position.y;

        float rumbo = transform.eulerAngles.y;
        transform.SetParent(null);
        transform.SetPositionAndRotation(posicionBajada, Quaternion.Euler(0f, rumbo, 0f));

        // Restaurar la física del jugador
        rb.isKinematic = false;
        rb.detectCollisions = true;
        rb.interpolation = interpolacionOriginal;
        enSuelo = false;

        Debug.Log($"[Vehículo] Se bajó del {vehiculoActual.gameObject.name}");
        vehiculoActual = null;
        inventarioEquipado = null;
        ActualizarTexto();
    }

    void RecogerSoltarInventario()
    {
        if (inventarioEquipado != null)
        {
            // Soltar el inventario
            Transform t = inventarioEquipado.transform;
            t.SetParent(null);

            // Restaurar physics
            Rigidbody rbObjeto = inventarioEquipado.GetComponent<Rigidbody>();
            if (rbObjeto != null)
                rbObjeto.isKinematic = false;

            Debug.Log($"[Inventario] Se soltó {inventarioEquipado.gameObject.name}");
            inventarioEquipado = null;
        }
        else
        {
            // Buscar y recoger inventario cercano
            Collider[] objetosCercanos = Physics.OverlapSphere(transform.position, distanciaGolpe);

            foreach (Collider col in objetosCercanos)
            {
                if (!col.CompareTag("Inventario"))
                    continue;

                InventarioObjeto inventario = col.GetComponent<InventarioObjeto>();
                if (inventario == null)
                    inventario = col.GetComponentInParent<InventarioObjeto>();

                if (inventario != null)
                {
                    if (inventario.esVehiculo)
                    {
                        // Es un vehículo (tractor): montarse
                        VehiculoConducible vehiculo = inventario.GetComponentInParent<VehiculoConducible>();

                        if (vehiculo != null)
                        {
                            SubirAlVehiculo(vehiculo, inventario);
                            break;
                        }
                    }
                    else
                    {
                        // Es un inventario normal - recogerlo
                        Transform t = inventario.transform;
                        t.SetParent(transform);

                        // Posicionar usando la configuración del objeto
                        t.localPosition = inventario.posicionEnMano;
                        t.localRotation = Quaternion.identity;

                        // Desactivar physics
                        Rigidbody rbInv = inventario.GetComponent<Rigidbody>();
                        if (rbInv != null)
                            rbInv.isKinematic = true;

                        inventarioEquipado = inventario;
                        Debug.Log($"[Inventario] Se recogió {inventario.gameObject.name}");
                        break;
                    }
                }
            }
        }
    }
}


// cunado se pulsa F mirando un objeto de inventario añadir el objeto a GameObject Inventario (hecho)
// cuando se pulsa E con GameObjet inventario = null mirando a un GameObjet inventario, se
//              pasa el inventario de int inventarioKilos a GameObjet inventario (hecho)

// cuando se pulsa E mirando a un arbol sin GameObjet inventario se
//              añaden a int inventarioKilos y se eliminan de el arbol
//


// Siguiente semana

// (cambio)cuando se pulsa E mirando un monton de aceitunas sin GameObjet inventario se
//              añaden a int inventarioKilos y se eliminan de el arbol

// cuando se pulsa E mirando un monton de aceitunas con un GameObjet inventario --> EsVehiculo = true
// que las aceitunas se añadan al GameObject directamente

// hay que cambiar para que unity devuelva objetos que esten un angulo de vision del juagdor
// para que no coja todo lo que hay a su alrrededor y se tenga que apuntar con la camara