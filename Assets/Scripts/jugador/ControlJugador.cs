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
    public float anguloVision = 45f; // Medio ángulo del cono de interacción alrededor de donde mira la cámara
    public bool mostrarGuiaVision = true; // Dibuja el cono y el alcance (Scene, o Game con Gizmos activado)
    public float tiempoEntreGolpes = 1.5f; // Duración de tu animación de golpe
    public int inventarioKilos = 0;
    public int capacidadBase = 100; // Kilos que puede llevar el jugador sin mejoras

    [Header("Dinero")]
    public int dinero = 0;

    [Header("Bonus de habilidades (los rellenará el árbol de habilidades)")]
    public float bonusVelocidad = 0f;    // 0.2 = +20% de velocidad al caminar y correr
    public int bonusKilosPorGolpe = 0;   // Kilos extra por golpe
    public int bonusCapacidad = 0;       // Kilos extra de capacidad del inventario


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

    public void GanarDinero(int cantidad)
    {
        dinero += cantidad;
    }

    // Devuelve false (y no cobra nada) si no hay suficiente dinero
    public bool GastarDinero(int cantidad)
    {
        if (dinero < cantidad)
            return false;

        dinero -= cantidad;
        return true;
    }

    // Valores reales: base + bonus de habilidades
    public int CapacidadMaxima => capacidadBase + bonusCapacidad;
    public int KilosPorGolpeReal => kilosPorGolpe + bonusKilosPorGolpe;
    public float MultiplicadorVelocidad => 1f + bonusVelocidad;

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

        // Recoger aceitunas del suelo / pasar kilos a un inventario con E
        if (!estaGolpeando && Input.GetKeyDown(KeyCode.E))
        {
            Debug.Log("Se ha pulsado E");
            InteractuarConE();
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

        float velActual = (estaCorriendo ? velocidadCorrer : velocidadCaminar) * MultiplicadorVelocidad;
        rb.linearVelocity = new Vector3(
            direccionMovimiento.x * velActual,
            rb.linearVelocity.y,
            direccionMovimiento.z * velActual
            );
    }

    void GolpearOlivo()
    {
        // El olivo más centrado en la dirección de la cámara
        Olivo olivo = BuscarOlivoEnVision(false, out float angulo);
        if (olivo == null)
            return;

        // Las aceitunas caen al suelo (fardo del olivo). Se recogen después con E.
        int caidas = olivo.RecibirGolpe(KilosPorGolpeReal);
        ultimoOlivoGolpeado = olivo;
        Debug.Log($"[Olivo] Golpe a {olivo.nombreOlivo}: {caidas} kg al suelo (en el suelo: {olivo.kilosEnFardo} kg)");
        ActualizarTexto();
    }

    // Olivo (tag "Arbol") más centrado en la dirección de la cámara, o null.
    // soloConFardo: solo cuenta si tiene aceitunas en el suelo para recoger.
    Olivo BuscarOlivoEnVision(bool soloConFardo, out float mejorAngulo)
    {
        Olivo mejor = null;
        mejorAngulo = float.MaxValue;

        Collider[] objetosCercanos = Physics.OverlapSphere(transform.position, distanciaGolpe);
        foreach (Collider col in objetosCercanos)
        {
            if (!col.CompareTag("Arbol"))
                continue;

            // Buscar el script Olivo en el mismo GameObject o en el padre
            Olivo olivo = col.GetComponent<Olivo>();
            if (olivo == null)
                olivo = col.GetComponentInParent<Olivo>();
            if (olivo == null)
                continue;

            if (soloConFardo && olivo.kilosEnFardo <= 0)
                continue;

            if (EstaEnVision(col, out float angulo) && angulo < mejorAngulo)
            {
                mejorAngulo = angulo;
                mejor = olivo;
            }
        }

        return mejor;
    }

    // Dirección horizontal hacia donde mira la cámara
    Vector3 DireccionVision(Transform cam)
    {
        Vector3 dir = cam.forward;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f)
            dir = transform.forward; // Cámara mirando justo arriba o abajo
        return dir.normalized;
    }

    // Guía visual: cono de detección desde el jugador (verde = centro, amarillo = límites) y alcance (cian)
    void OnDrawGizmos()
    {
        if (!mostrarGuiaVision) return;

        Transform cam = camaraTransform != null ? camaraTransform : (Camera.main != null ? Camera.main.transform : null);
        if (cam == null) return;

        // Se dibuja a la altura de los pies del jugador: la detección solo mide el ángulo horizontal
        float altura = transform.position.y + 0.1f;
        Vector3 centroJugador = new Vector3(transform.position.x, altura, transform.position.z);
        Vector3 inicio = centroJugador;

        Vector3 dir = DireccionVision(cam);
        float largo = distanciaGolpe;

        Gizmos.color = Color.green;
        Gizmos.DrawLine(inicio, inicio + dir * largo);

        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(inicio, inicio + Quaternion.Euler(0f, -anguloVision, 0f) * dir * largo);
        Gizmos.DrawLine(inicio, inicio + Quaternion.Euler(0f, anguloVision, 0f) * dir * largo);

        // Alcance máximo, medido desde el jugador
        Gizmos.color = Color.cyan;
        const int segmentos = 48;
        Vector3 anterior = centroJugador + new Vector3(distanciaGolpe, 0f, 0f);
        for (int i = 1; i <= segmentos; i++)
        {
            float a = i * Mathf.PI * 2f / segmentos;
            Vector3 siguiente = centroJugador + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * distanciaGolpe;
            Gizmos.DrawLine(anterior, siguiente);
            anterior = siguiente;
        }
    }

    // ¿Está el collider dentro del cono de visión de la cámara? Devuelve el ángulo (0 = justo en el centro).
    // El ángulo y el alcance (distanciaGolpe) se miden desde el jugador; la cámara solo marca la dirección.
    // Solo cuenta la dirección horizontal: mirar arriba o abajo no cambia nada.
    bool EstaEnVision(Collider col, out float angulo)
    {
        angulo = 0f;

        Vector3 dirCamara = DireccionVision(camaraTransform);

        // Punto del collider más cercano al jugador (así los objetos grandes se detectan bien)
        Vector3 origen = transform.position;
        Vector3 punto;
        bool sinClosestPoint = col is TerrainCollider || (col is MeshCollider mc && !mc.convex);
        punto = sinClosestPoint ? col.bounds.ClosestPoint(origen) : col.ClosestPoint(origen);

        Vector3 haciaObjeto = punto - origen;
        haciaObjeto.y = 0f;
        if (haciaObjeto.sqrMagnitude < 0.0001f)
            return true; // El jugador está pegado o dentro del collider

        angulo = Vector3.Angle(dirCamara, haciaObjeto);
        return angulo <= anguloVision;
    }

    // Objeto con tag "Inventario" más centrado en la dirección de la cámara (o null)
    InventarioObjeto BuscarInventarioEnVision()
    {
        return BuscarInventarioEnVision(out float angulo);
    }

    InventarioObjeto BuscarInventarioEnVision(out float mejorAngulo)
    {
        InventarioObjeto mejor = null;
        mejorAngulo = float.MaxValue;

        Collider[] objetosCercanos = Physics.OverlapSphere(transform.position, distanciaGolpe);
        foreach (Collider col in objetosCercanos)
        {
            if (!col.CompareTag("Inventario"))
                continue;

            InventarioObjeto inventario = col.GetComponent<InventarioObjeto>();
            if (inventario == null)
                inventario = col.GetComponentInParent<InventarioObjeto>();
            if (inventario == null)
                continue;

            if (EstaEnVision(col, out float angulo) && angulo < mejorAngulo)
            {
                mejorAngulo = angulo;
                mejor = inventario;
            }
        }

        return mejor;
    }

    public void ActualizarTexto()
    {
        if (textoPantalla == null) return;

        string info = "Inventario: " + inventarioKilos + " / " + CapacidadMaxima + " kg de aceituna"
            + (inventarioKilos >= CapacidadMaxima ? " (LLENO)" : "") + "\n";
        if (ultimoOlivoGolpeado != null)
        {
            info += ultimoOlivoGolpeado.nombreOlivo + ": " +
                ultimoOlivoGolpeado.kilosActuales + " / " +
                ultimoOlivoGolpeado.kilosMaximos + " kg";
            if (ultimoOlivoGolpeado.kilosEnFardo > 0)
                info += "  ·  En el suelo: " + ultimoOlivoGolpeado.kilosEnFardo + " kg (E para recoger)";
        }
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

    // E: recoge las aceitunas del suelo del olivo que miras, o pasa tus kilos al inventario que miras.
    // Si hay las dos cosas a la vista, gana la que esté más centrada en la cámara.
    void InteractuarConE()
    {
        int espacioLibre = CapacidadMaxima - inventarioKilos;

        float angOlivo = float.MaxValue;
        float angInventario = float.MaxValue;

        // Solo cuenta recoger si te cabe algo, y solo cuenta transferir si llevas algo
        Olivo olivo = espacioLibre > 0 ? BuscarOlivoEnVision(true, out angOlivo) : null;
        InventarioObjeto inventario = inventarioKilos > 0 ? BuscarInventarioEnVision(out angInventario) : null;

        if (olivo == null && inventario == null)
        {
            if (espacioLibre <= 0)
                Debug.Log("[Inventario] Inventario lleno");
            return;
        }

        if (olivo != null && (inventario == null || angOlivo <= angInventario))
            RecogerDelSuelo(olivo, espacioLibre);
        else
            TransferirInventario(inventario);
    }

    // Recoge del suelo (fardo) del olivo todas las aceitunas que caben en el inventario
    void RecogerDelSuelo(Olivo olivo, int espacioLibre)
    {
        int recogidos = olivo.RecogerDelFardo(espacioLibre);
        inventarioKilos += recogidos;
        ultimoOlivoGolpeado = olivo;

        Debug.Log($"[Inventario] Recogidos {recogidos} kg del suelo de {olivo.nombreOlivo}. " +
            $"Jugador: {inventarioKilos}/{CapacidadMaxima} kg | En el suelo: {olivo.kilosEnFardo} kg");

        ActualizarTexto();
    }

    // Pasa todos los kilos del jugador al objeto inventario
    void TransferirInventario(InventarioObjeto inventario)
    {
        int kilosTransferidos = inventario.RecibirKilos(inventarioKilos);
        inventarioKilos -= kilosTransferidos;

        Debug.Log($"[Inventario] Transferencia: +{kilosTransferidos} kg al {inventario.gameObject.name}");
        Debug.Log($"[Inventario] Estado jugador: {inventarioKilos} kg |" +
            $" {inventario.gameObject.name}: {inventario.kilosActuales}/{inventario.kilosMaximos} kg");

        ActualizarTexto();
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
            // Buscar el inventario más centrado en la dirección de la cámara
            InventarioObjeto inventario = BuscarInventarioEnVision();
            if (inventario == null)
                return;

            if (inventario.esVehiculo)
            {
                // Es un vehículo (tractor): montarse
                VehiculoConducible vehiculo = inventario.GetComponentInParent<VehiculoConducible>();

                if (vehiculo != null)
                    SubirAlVehiculo(vehiculo, inventario);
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
            }
        }
    }
}