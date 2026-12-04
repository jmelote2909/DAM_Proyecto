using UnityEngine;

public class VehiculoConducible : MonoBehaviour
{
    [Header("Movimiento")]
    public float velocidadMaxima = 6f;
    public float velocidadMaximaAtras = 3f;
    public float aceleracion = 4f;      // Al avanzar con W o retroceder con S
    public float deceleracion = 6f;     // Al soltar W y S
    public float fuerzaFreno = 15f;     // S yendo hacia delante, W yendo hacia atrás
    public float velocidadGiro = 90f;   // Grados por segundo con A / D

    [Header("Bajada")]
    public float distanciaBajada = 2f;  // A qué distancia del centro aparece el jugador al bajar

    [Header("Orientación del modelo")]
    public bool frenteInvertido = true; // Marcar si el morro del modelo apunta hacia -Z

    private Rigidbody rb;
    private bool estaConductiendo = false;
    private float velocidadActual = 0f;
    private bool acelerando;
    private bool retrocediendo;
    private float giro;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        // Evitar que vuelque: la física no puede inclinarlo (X y Z), solo girar en Y
        if (rb != null)
            rb.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
    }

    void Update()
    {
        if (!estaConductiendo)
            return;

        acelerando = Input.GetKey(KeyCode.W);
        retrocediendo = Input.GetKey(KeyCode.S);

        giro = 0f;
        if (Input.GetKey(KeyCode.A)) giro -= 1f;
        if (Input.GetKey(KeyCode.D)) giro += 1f;
    }

    void FixedUpdate()
    {
        if (!estaConductiendo || rb == null)
            return;

        // velocidadActual: positiva hacia delante, negativa hacia atrás

        // velocidad a la que se quiere llegar entre 6f (cuando se avanza) y
        // -3f (cuando se retocede)
        //inicia en parado. Si detecta que se pulsan teclas cambiara en el siguite bloque de condicionales
        float objetivo = 0f;

        //acceleracion del tractor.
        // deceleracion es la frenada natural por rozamiento
        float ritmo = deceleracion;

        //si se pulsan los dos a la vez el vehiculo frena sin importar la direccion que se mueva
        if (acelerando && retrocediendo)
        {
            ritmo = fuerzaFreno; // Las dos teclas a la vez: frenar
        }
        //si se esta pulsando solo la w
        else if (acelerando)
        {
            // Si iba marcha atrás frena
            if (velocidadActual < 0f)
                ritmo = fuerzaFreno; 
            // Si no acelera
            else
            {
                objetivo = velocidadMaxima;
                ritmo = aceleracion;
            }
        }
        //si se esta pulsando solo la s
        else if (retrocediendo)
        {
            // Si iba hacia delante frena
            if (velocidadActual > 0f)
                ritmo = fuerzaFreno; 
            // Si no acelera hacia atras
            else
            {
                objetivo = -velocidadMaximaAtras;
                ritmo = aceleracion;
            }
        }


        //velocidad se calcula con la velocidad actual, el objetivo de velocidad y la aceleracion
        velocidadActual = Mathf.MoveTowards(velocidadActual, objetivo, ritmo * Time.fixedDeltaTime);

        // Girar sobre el eje vertical
        Quaternion rotacionGiro = Quaternion.Euler(0f, giro * velocidadGiro * Time.fixedDeltaTime, 0f);
        rb.MoveRotation(rotacionGiro * rb.rotation);
        rb.angularVelocity = Vector3.zero; // Evita que siga girando tras un choque

        // Mover en el eje del frente (con velocidad negativa va hacia atrás)
        Vector3 frente = rb.rotation * (frenteInvertido ? Vector3.back : Vector3.forward);
        frente.y = 0f;
        frente.Normalize();

        rb.linearVelocity = new Vector3(
            frente.x * velocidadActual,
            rb.linearVelocity.y,
            frente.z * velocidadActual
        );
    }

    public void IniciarConduccion()
    {
        estaConductiendo = true;
        ReiniciarMandos();
        if (rb != null)
            rb.isKinematic = false; // Activar física para conducir
        Debug.Log($"[Vehículo] {gameObject.name} iniciando conducción");
    }

    public void DetenerConduccion()
    {
        estaConductiendo = false;
        ReiniciarMandos();
        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true; // Desactivar física al bajar
        }
        Debug.Log($"[Vehículo] {gameObject.name} detenido");
    }

    private void ReiniciarMandos()
    {
        velocidadActual = 0f;
        acelerando = false;
        retrocediendo = false;
        giro = 0f;
    }
}