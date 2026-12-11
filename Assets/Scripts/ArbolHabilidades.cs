using System.Collections.Generic;
using UnityEngine;
using TMPro;

public enum TipoMejora
{
    CapacidadInventario,  // Kilos extra (valor fijo)
    KilosPorGolpe,        // Kilos extra por golpe (valor fijo)
    VelocidadMovimiento   // Porcentaje extra (0.05 = +5%)
}

[System.Serializable]
public class Habilidad
{
    public string nombre;
    public KeyCode tecla;
    public TipoMejora tipo;
    public float valorPorNivel;   // Lo que aporta cada nivel (15 kg, 0.05 = 5%...)
    public int nivelMaximo = 3;
    public int coste = 1;         // Puntos que cuesta cada nivel
    public int nivel = 0;         // Nivel actual (0 = sin comprar)

    public float BonusTotal => nivel * valorPorNivel;
}

// Poner en el mismo GameObject que ControlJugador
public class ArbolHabilidades : MonoBehaviour
{
    [Header("Puntos")]
    public int puntos = 0;
    public KeyCode teclaDarPuntos = KeyCode.P; // SOLO PARA PRUEBAS: da puntos al pulsarla
    public int puntosPorPulsacion = 1;

    [Header("Habilidades (se compran con su tecla)")]
    public List<Habilidad> habilidades = new List<Habilidad>
    {
        new Habilidad { nombre = "Capacidad de inventario", tecla = KeyCode.Alpha1, tipo = TipoMejora.CapacidadInventario, valorPorNivel = 15f,   nivelMaximo = 3, coste = 1 },
        new Habilidad { nombre = "Aceitunas por golpe",     tecla = KeyCode.Alpha2, tipo = TipoMejora.KilosPorGolpe,        valorPorNivel = 1f,    nivelMaximo = 3, coste = 1 },
        new Habilidad { nombre = "Velocidad de movimiento", tecla = KeyCode.Alpha3, tipo = TipoMejora.VelocidadMovimiento,  valorPorNivel = 0.05f, nivelMaximo = 3, coste = 1 },
    };

    [Header("Interfaz (opcional)")]
    public TextMeshProUGUI textoHabilidades;

    private ControlJugador jugador;

    void Start()
    {
        jugador = GetComponent<ControlJugador>();
        if (jugador == null)
            Debug.LogError("[Habilidades] Este script debe estar en el mismo objeto que ControlJugador");

        AplicarBonus();
        ActualizarTexto();
    }

    void Update()
    {
        if (Input.GetKeyDown(teclaDarPuntos))
            SumarPuntos(puntosPorPulsacion);

        foreach (Habilidad h in habilidades)
        {
            if (Input.GetKeyDown(h.tecla))
                Comprar(h);
        }
    }

    public void SumarPuntos(int cantidad)
    {
        puntos += cantidad;
        Debug.Log($"[Habilidades] +{cantidad} puntos. Total: {puntos}");
        ActualizarTexto();
    }

    public bool Comprar(Habilidad h)
    {
        if (h.nivel >= h.nivelMaximo)
        {
            Debug.Log($"[Habilidades] {h.nombre} ya está al máximo ({h.nivelMaximo})");
            return false;
        }
        if (puntos < h.coste)
        {
            Debug.Log($"[Habilidades] Faltan puntos para {h.nombre}: cuesta {h.coste} y tienes {puntos}");
            return false;
        }

        puntos -= h.coste;
        h.nivel++;
        Debug.Log($"[Habilidades] {h.nombre} sube a nivel {h.nivel}/{h.nivelMaximo}");

        AplicarBonus();
        ActualizarTexto();
        return true;
    }

    // Suma lo que aportan todas las habilidades de un tipo
    public float ObtenerBonus(TipoMejora tipo)
    {
        float total = 0f;
        foreach (Habilidad h in habilidades)
            if (h.tipo == tipo)
                total += h.BonusTotal;
        return total;
    }

    // Escribe los bonus en el jugador
    void AplicarBonus()
    {
        if (jugador == null) return;

        jugador.bonusCapacidad = Mathf.RoundToInt(ObtenerBonus(TipoMejora.CapacidadInventario));
        jugador.bonusKilosPorGolpe = Mathf.RoundToInt(ObtenerBonus(TipoMejora.KilosPorGolpe));
        jugador.bonusVelocidad = ObtenerBonus(TipoMejora.VelocidadMovimiento);

        jugador.ActualizarTexto(); // Refrescar el HUD del jugador (capacidad)
    }

    void ActualizarTexto()
    {
        if (textoHabilidades == null) return;

        string t = "Puntos: " + puntos + "  (" + teclaDarPuntos + " = pruebas)\n";
        foreach (Habilidad h in habilidades)
        {
            string tecla = h.tecla.ToString().Replace("Alpha", "");
            string efecto = h.tipo == TipoMejora.VelocidadMovimiento
                ? "+" + Mathf.RoundToInt(h.BonusTotal * 100f) + "%"
                : "+" + h.BonusTotal + " kg";
            t += "[" + tecla + "] " + h.nombre + " " + h.nivel + "/" + h.nivelMaximo + " (" + efecto + ")\n";
        }
        textoHabilidades.text = t;
    }
}
