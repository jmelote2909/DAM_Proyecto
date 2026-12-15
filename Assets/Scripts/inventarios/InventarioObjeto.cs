using UnityEngine;

public class InventarioObjeto : MonoBehaviour
{
    [Header("Capacidad")]
    public int kilosMaximos = 100;
    public int kilosActuales = 0;

    [Header("Posición en mano")]
    public Vector3 posicionEnMano = new Vector3(0, 0, 1.5f); // Posición relativa al jugador

    [Header("Tipo de objeto")]
    public bool esVehiculo = false; // Si es true, se puede conducir

    public int RecibirKilos(int cantidad)
    {
        int espacioDisponible = kilosMaximos - kilosActuales;
        int kilosAñadidos = Mathf.Min(cantidad, espacioDisponible);

        kilosActuales += kilosAñadidos;
        return kilosAñadidos;
    }

    
    public int ExtraerKilos(int cantidad)
    {
        int kilosExtraidos = Mathf.Min(cantidad, kilosActuales);
        kilosActuales -= kilosExtraidos;
        return kilosExtraidos;
    }
}
