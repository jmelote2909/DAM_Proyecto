// Datos de una herramienta de vareo. Se crea un asset por herramienta:
// clic derecho en Project → Create → Olivares → Herramienta.
//
//   Vara tradicional       Golpe    1 kg cada 0,8 s   apertura 1
//   Peine murciélago       Golpe    2 kg cada 0,7 s   apertura 1,6
//   Vareadora eléctrica    Maquina  4 kg cada 0,6 s
//   Vareadora de gasolina  Maquina  8 kg cada 0,6 s   humo
//
// Los kg y el tiempo son los de la guía de progresión v4. ControlJugador puede leerlos
// al equipar la herramienta (kilosPorGolpe y tiempoEntreGolpes).
using UnityEngine;

public enum ModoVareo
{
    Golpe,   // vara y peine: un puñado de aceitunas en cada golpe
    Maquina, // vareadoras: lluvia de aceitunas y hojas por toda la copa mientras varea
}

[CreateAssetMenu(menuName = "Olivares/Herramienta", fileName = "Herramienta")]
public class Herramienta : ScriptableObject
{
    public string nombre = "Vara tradicional";
    [Tooltip("El .glb de la herramienta (vara.glb, peine_murcielago.glb...).")]
    public GameObject modelo;
    public ModoVareo modo = ModoVareo.Golpe;

    [Header("Ritmo (guía v4)")]
    public float kgPorGolpe = 1f;
    public float tiempoEntreGolpes = 0.8f;

    [Header("Partículas")]
    [Tooltip("Solo vara y peine: cuánto se reparte el puñado por la copa. 1 = vara; el peine, más ancho.")]
    [Range(0.5f, 2.5f)] public float apertura = 1f;
    [Tooltip("Humo del motor mientras varea (vareadora de gasolina).")]
    public bool humo;
    [Tooltip("Dónde sale el humo, en coordenadas de la herramienta (el origen es el puño). " +
             "El de vareadora_gasolina.glb está detrás del motor, bajo el puño.")]
    public Vector3 escape = new Vector3(0f, -0.26f, -0.135f);

    public float KgPorSegundo => tiempoEntreGolpes > 0f ? kgPorGolpe / tiempoEntreGolpes : 0f;

    /// Velocidad del estado Varear del Animator para que el clip (0,8 s) siga el ritmo.
    public float VelocidadAnimacion => tiempoEntreGolpes > 0f ? 0.8f / tiempoEntreGolpes : 1f;
}
