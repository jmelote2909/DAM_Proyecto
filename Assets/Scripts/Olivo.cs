using System.Collections;
using UnityEngine;

public class Olivo : MonoBehaviour
{
    public string nombreOlivo = "Olivo";
    public int kilosMaximos = 100;
    public int kilosActuales = 100;

    [Header("Malla de Aceitunas")]
    public GameObject objetoAceitunas;

    [Header("Efecto de Golpe")]
    public float ensanchamiento = 1.07f; // Solo un 7% más ancho
    public float aplastamiento = 0.95f;  // Apenas baja un 5%
    public float duracionRebote = 0.15f; // Recuperación rápida

    private Vector3 escalaOriginal;
    private Coroutine rutinaRebote;

    void Start()
    {
        escalaOriginal = transform.localScale;

        // Si no se asignó a mano en el Inspector, busca el hijo llamado "Aceitunas"
        if (objetoAceitunas == null)
        {
            Transform hijoAceitunas = transform.Find("Aceitunas");
            if (hijoAceitunas != null)
            {
                objetoAceitunas = hijoAceitunas.gameObject;
            }
        }

        if (objetoAceitunas != null)
        {
            objetoAceitunas.SetActive(kilosActuales > 0);
        }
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

        if (kilosActuales == 0 && objetoAceitunas != null)
        {
            objetoAceitunas.SetActive(false);
        }

        return kilosRecogidos;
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