// Pone en la mano la herramienta equipada y lanza las partículas que tocan con ella.
// Va en el aceitunero y en cada jornalero.
//
//  · Equipar(herramienta)      → cambia el modelo de la mano (y le pone humo si lo lleva).
//  · Golpe(olivo, kg)           → en cada golpe que quita kg al olivo. Según la herramienta:
//                                  vara y peine → un puñado de aceitunas por el lado del jugador;
//                                  vareadoras   → lluvia por toda la copa que dura mientras sigan
//                                                 llegando golpes y se para sola al dejar de varear.
//  · Parar()                    → corta la lluvia y el humo enseguida (el olivo se ha vaciado).
//
// Necesita ParticulasAceituna.cs en la raíz del prefab del olivo.
using UnityEngine;

[DisallowMultipleComponent]
public class Vareador : MonoBehaviour
{
    [Tooltip("La herramienta con la que empieza (Vara tradicional).")]
    public Herramienta herramienta;
    [Tooltip("Hueso de la mano derecha (ManoDer). Vacío = no cambia el modelo de la mano.")]
    public Transform mano;

    GameObject modeloEnMano;
    HumoVareadora humo;
    ParticulasAceituna olivoConLluvia;
    float finMaquina = -1f;

    public Herramienta Equipada => herramienta;

    void Start()
    {
        if (herramienta != null) Equipar(herramienta);
    }

    public void Equipar(Herramienta nueva)
    {
        Parar();
        herramienta = nueva;
        if (mano == null || nueva == null) return;

        if (modeloEnMano != null) Destroy(modeloEnMano);
        humo = null;
        if (nueva.modelo == null) return;

        // todas las herramientas tienen el origen en el puño y el palo hacia +Y
        modeloEnMano = Instantiate(nueva.modelo, mano, false);
        modeloEnMano.name = nueva.nombre;
        if (nueva.humo)
        {
            humo = modeloEnMano.AddComponent<HumoVareadora>();
            humo.Colocar(nueva.escape);
        }
    }

    /// Llamar en cada golpe, en el mismo sitio donde se le quitan los kg al olivo.
    /// `olivo`: cualquier componente del olivo (tu script Olivo, su collider...).
    /// `kg`: los kg de este golpe, ya con Golpe fuerte. `segundosEntreGolpes`: el ritmo real
    /// (con Golpe rápido); si no se pasa, el de la herramienta.
    public void Golpe(Component olivo, float kg, float segundosEntreGolpes = -1f)
    {
        if (herramienta == null || olivo == null) return;
        var p = olivo.GetComponentInParent<ParticulasAceituna>();
        if (p == null)
        {
            Debug.LogWarning($"Vareador: «{olivo.name}» no tiene ParticulasAceituna en su raíz.", olivo);
            return;
        }

        if (herramienta.modo == ModoVareo.Golpe)
        {
            p.Golpe(kg, transform.position, herramienta.apertura);
            return;
        }

        // vareadoras: cada golpe alarga la lluvia un golpe y medio, así no se corta entre
        // golpe y golpe y se para sola poco después del último
        float t = segundosEntreGolpes > 0f ? segundosEntreGolpes : herramienta.tiempoEntreGolpes;
        if (olivoConLluvia != null && olivoConLluvia != p) olivoConLluvia.PararLluvia();
        olivoConLluvia = p;
        p.Lluvia(t * 1.5f, kg / Mathf.Max(t, 0.05f));
        finMaquina = Time.time + t * 1.5f;
        if (humo != null) humo.Encender(true);
    }

    /// Corta ya la lluvia y el humo (el olivo se vacía, el jugador cambia de herramienta...).
    public void Parar()
    {
        if (olivoConLluvia != null) olivoConLluvia.PararLluvia();
        olivoConLluvia = null;
        finMaquina = -1f;
        if (humo != null) humo.Encender(false);
    }

    void Update()
    {
        if (finMaquina > 0f && Time.time >= finMaquina)
        {
            finMaquina = -1f;
            olivoConLluvia = null;
            if (humo != null) humo.Encender(false);
        }
    }

    void OnDisable() => Parar();
}
