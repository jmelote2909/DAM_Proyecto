using System;
using System.Collections;
using UnityEngine;

public class Olivo : MonoBehaviour
{
    public static event Action<Olivo> OnOlivoActualizado;

    public string nombreOlivo = "Olivo";
    public int kilosMaximos = 100;
    public int kilosActuales = 100;

    [Header("Malla de Aceitunas")]
    public GameObject objetoAceitunas;

    [Header("Fardos")]
    public int kilosEnFardo = 0;
    public int kilosMaximosFardo = 100;
    public GameObject fardoVacio;
    public GameObject fardo25;
    public GameObject fardo50;
    public GameObject fardo75;
    public GameObject fardo100;

    [Header("Recarga de Aceitunas")]
    public bool recargaActiva = true;
    public bool soloRecargarSiEstaVacio = true;
    public float retrasoAntesDeRecargar = 5f;
    public bool recargaCompletaDeGolpe = true;
    public int kilosPorTick = 10;
    public float intervaloRecarga = 1f;

    [Header("Efecto de Golpe")]
    public float ensanchamiento = 1.07f; // Solo un 7% más ancho
    public float aplastamiento = 0.95f;  // Apenas baja un 5%
    public float duracionRebote = 0.15f; // Recuperación rápida

    private Vector3 escalaOriginal;
    private Coroutine rutinaRebote;
    private Coroutine rutinaRecarga;

    void Start()
    {
        escalaOriginal = transform.localScale;

        // Si no se asignó a mano en el Inspector, busca "Aceitunas" dentro del modelo del olivo (evitando los fardos)
        if (objetoAceitunas == null)
        {
            Transform aceitunasOlivo = transform.Find("olivo_ligero_con_aceitunas/Aceitunas");
            if (aceitunasOlivo != null)
            {
                objetoAceitunas = aceitunasOlivo.gameObject;
            }
            else
            {
                foreach (Transform hijo in GetComponentsInChildren<Transform>(true))
                {
                    if (string.Equals(hijo.name.Trim(), "Aceitunas", StringComparison.OrdinalIgnoreCase) &&
                        (hijo.parent == null || !hijo.parent.name.StartsWith("fardo", StringComparison.OrdinalIgnoreCase)))
                    {
                        objetoAceitunas = hijo.gameObject;
                        break;
                    }
                }
            }

            if (objetoAceitunas == null)
            {
                Debug.LogWarning($"[Olivo] No se encontró ningún hijo llamado 'Aceitunas' para el olivo en '{gameObject.name}'.", this);
            }
        }

        if (objetoAceitunas != null)
        {
            objetoAceitunas.SetActive(kilosActuales > 0);
        }

        BuscarFardos();
        ActualizarFardos();
        ComprobarInicioRecarga();
    }

    public int RecibirGolpe(int potenciaGolpe)
    {
        if (rutinaRebote != null) StopCoroutine(rutinaRebote);
        rutinaRebote = StartCoroutine(AnimacionGolpe());

        if (kilosActuales <= 0)
        {
            return 0;
        }

        int kilosRecogidos = Mathf.Min(potenciaGolpe, kilosActuales);
        kilosActuales -= kilosRecogidos;
        kilosEnFardo = kilosMaximosFardo > 0
            ? Mathf.Min(kilosMaximosFardo, kilosEnFardo + kilosRecogidos)
            : kilosEnFardo + kilosRecogidos;

        ActualizarVisualAceitunas();
        ActualizarFardos();
        ComprobarInicioRecarga();
        OnOlivoActualizado?.Invoke(this);

        return kilosRecogidos;
    }

    public void RecargarAhora()
    {
        if (rutinaRecarga != null)
        {
            StopCoroutine(rutinaRecarga);
            rutinaRecarga = null;
        }

        kilosActuales = kilosMaximos;
        ActualizarVisualAceitunas();
        ActualizarFardos();
        OnOlivoActualizado?.Invoke(this);
    }

    void BuscarFardos()
    {
        if (fardoVacio == null) fardoVacio = BuscarHijoPorNombre("fardo_vacio");
        if (fardo25 == null) fardo25 = BuscarHijoPorNombre("fardo_25");
        if (fardo50 == null) fardo50 = BuscarHijoPorNombre("fardo_50");
        if (fardo75 == null) fardo75 = BuscarHijoPorNombre("fardo_75");
        if (fardo100 == null) fardo100 = BuscarHijoPorNombre("fardo_100");
    }

    GameObject BuscarHijoPorNombre(string nombre)
    {
        Transform hijo = transform.Find(nombre);
        return hijo != null ? hijo.gameObject : null;
    }

    public int RecogerDelFardo(int cantidadMaxima)
    {
        if (kilosEnFardo <= 0 || cantidadMaxima <= 0)
        {
            return 0;
        }

        int kilosRecogidos = Mathf.Min(cantidadMaxima, kilosEnFardo);
        kilosEnFardo -= kilosRecogidos;
        ActualizarFardos();
        return kilosRecogidos;
    }

    void ActualizarFardos()
    {
        float porcentajeFardo = kilosMaximosFardo > 0
            ? ((float)kilosEnFardo / kilosMaximosFardo) * 100f
            : 0f;

        GameObject fardoActivo;
        if (kilosEnFardo <= 0)
        {
            fardoActivo = fardoVacio;
        }
        else if (porcentajeFardo >= 100f)
        {
            fardoActivo = fardo100;
        }
        else if (porcentajeFardo >= 75f)
        {
            fardoActivo = fardo75;
        }
        else if (porcentajeFardo >= 50f)
        {
            fardoActivo = fardo50;
        }
        else if (porcentajeFardo >= 25f)
        {
            fardoActivo = fardo25;
        }
        else
        {
            fardoActivo = fardoVacio;
        }

        GameObject[] fardos = { fardoVacio, fardo25, fardo50, fardo75, fardo100 };
        foreach (GameObject fardo in fardos)
        {
            if (fardo != null)
            {
                fardo.SetActive(fardo == fardoActivo);
            }
        }
    }

    void ActualizarVisualAceitunas()
    {
        if (objetoAceitunas == null) return;

        if (kilosActuales <= 0)
        {
            objetoAceitunas.SetActive(false);
        }
        else if (kilosActuales >= kilosMaximos)
        {
            objetoAceitunas.SetActive(true);
        }
    }

    void ComprobarInicioRecarga()
    {
        if (!recargaActiva || kilosActuales >= kilosMaximos)
        {
            return;
        }

        if (soloRecargarSiEstaVacio && kilosActuales > 0)
        {
            return;
        }

        if (rutinaRecarga != null)
        {
            StopCoroutine(rutinaRecarga);
        }

        rutinaRecarga = StartCoroutine(RecargarAceitunas());
    }

    IEnumerator RecargarAceitunas()
    {
        if (retrasoAntesDeRecargar > 0f)
        {
            yield return new WaitForSeconds(retrasoAntesDeRecargar);
        }

        if (recargaCompletaDeGolpe)
        {
            kilosActuales = kilosMaximos;
            ActualizarVisualAceitunas();
            ActualizarFardos();
            OnOlivoActualizado?.Invoke(this);
        }
        else
        {
            while (kilosActuales < kilosMaximos)
            {
                kilosActuales = Mathf.Min(kilosMaximos, kilosActuales + Mathf.Max(1, kilosPorTick));
                ActualizarVisualAceitunas();
                ActualizarFardos();
                OnOlivoActualizado?.Invoke(this);

                if (kilosActuales < kilosMaximos)
                {
                    yield return new WaitForSeconds(Mathf.Max(0.05f, intervaloRecarga));
                }
            }
        }

        rutinaRecarga = null;
    }

    IEnumerator AnimacionGolpe()
    {
        transform.localScale = new Vector3(
            escalaOriginal.x * ensanchamiento,
            escalaOriginal.y * aplastamiento,
            escalaOriginal.z * ensanchamiento
        );

        float tiempo = 0f;
        Vector3 escalaDeformada = transform.localScale;

        while (tiempo < duracionRebote)
        {
            tiempo += Time.deltaTime;
            transform.localScale = Vector3.Lerp(escalaDeformada, escalaOriginal, tiempo / duracionRebote);
            yield return null;
        }

        transform.localScale = escalaOriginal;
    }
}