using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD de partida (opción A de Figma). Va en Canvas_HUD.
// Solo lee datos del juego y los pinta; no cambia nada del juego.
public class HUDController : MonoBehaviour
{
    [Header("Juego")]
    public ControlJugador jugador;
    public ArbolHabilidades habilidades;

    [Header("Carga")]
    public TMP_Text textoCarga;
    public RectTransform rellenoCarga;

    [Header("Dinero (todavía no existe en el juego)")]
    public TMP_Text textoDinero;
    public int dinero = 450;

    [Header("Cuadrilla (todavía no existe en el juego)")]
    public TMP_Text textoCuadrilla;
    public TMP_Text textoRecogidoHoy;
    public Image[] sombreros;
    public Sprite sombreroContratado, sombreroLibre;
    public int jornaleros = 2;
    public int kilosHoy = 38;

    [Header("Objetivo (todavía no existe en el juego)")]
    public TMP_Text textoObjetivo;
    public TMP_Text textoProgresoObjetivo;
    public RectTransform rellenoObjetivo;
    public string objetivo = "Contratar 3 jornaleros";
    public int objetivoActual = 2, objetivoTotal = 3;

    [Header("Botón Habilidades: brilla si puedes comprar algo")]
    public GameObject habilidadesNormal;
    public GameObject habilidadesBrilla;

    // Últimos valores pintados: solo se reescribe el texto cuando algo cambia
    int kilos = -1, capacidad = -1, euros = -1, jorn = -1, hoy = -1, objAct = -1, objTot = -1;
    string objTexto;
    int brilla = -1;

    void Awake()
    {
        if (jugador == null) jugador = FindFirstObjectByType<ControlJugador>();
        if (habilidades == null && jugador != null) habilidades = jugador.GetComponent<ArbolHabilidades>();
    }

    void Update()
    {
        if (jugador != null && (jugador.inventarioKilos != kilos || jugador.CapacidadMaxima != capacidad))
        {
            kilos = jugador.inventarioKilos;
            capacidad = jugador.CapacidadMaxima;
            textoCarga.text = $"{kilos} / {capacidad} kg";
            Llenar(rellenoCarga, capacidad > 0 ? (float)kilos / capacidad : 0f);
        }

        if (dinero != euros)
        {
            euros = dinero;
            textoDinero.text = $"{euros} €";
        }

        if (jornaleros != jorn)
        {
            jorn = jornaleros;
            textoCuadrilla.text = $"{jorn} / {sombreros.Length} jornaleros";
            for (int i = 0; i < sombreros.Length; i++)
                sombreros[i].sprite = i < jorn ? sombreroContratado : sombreroLibre;
        }

        if (kilosHoy != hoy)
        {
            hoy = kilosHoy;
            textoRecogidoHoy.text = $"{hoy} kg";
        }

        if (objetivo != objTexto || objetivoActual != objAct || objetivoTotal != objTot)
        {
            objTexto = objetivo; objAct = objetivoActual; objTot = objetivoTotal;
            textoObjetivo.text = objTexto;
            textoProgresoObjetivo.text = $"{objAct}/{objTot}";
            Llenar(rellenoObjetivo, objTot > 0 ? (float)objAct / objTot : 0f);
        }

        int puede = PuedeComprarHabilidad() ? 1 : 0;
        if (puede != brilla)
        {
            brilla = puede;
            if (habilidadesNormal) habilidadesNormal.SetActive(puede == 0);
            if (habilidadesBrilla) habilidadesBrilla.SetActive(puede == 1);
        }
    }

    bool PuedeComprarHabilidad()
    {
        if (habilidades == null) return false;
        foreach (Habilidad h in habilidades.habilidades)
            if (h.nivel < h.nivelMaximo && habilidades.puntos >= h.coste) return true;
        return false;
    }

    // Las barras se rellenan estirando la imagen (así mantienen las puntas redondeadas)
    static void Llenar(RectTransform relleno, float fraccion)
    {
        if (relleno == null) return;
        fraccion = Mathf.Clamp01(fraccion);
        relleno.gameObject.SetActive(fraccion > 0.001f);
        relleno.anchorMax = new Vector2(fraccion, 1f);
    }
}
