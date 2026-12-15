using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Menú de pausa: Esc lo abre y lo cierra. Va en el objeto "Pausa" (siempre activo).
public class MenuPausa : MonoBehaviour
{
    [SerializeField] GameObject canvasPausa;
    [SerializeField] GameObject canvasHUD;          // se oculta durante la pausa
    [SerializeField] Volume desenfoque;              // Depth of Field con Weight 0
    [SerializeField] GameObject primerBoton;         // seleccionado al abrir (teclado / mando)

    [Header("Se apagan durante la pausa")]
    [SerializeField] MonoBehaviour[] scriptsDelJuego; // ControlJugador, ArbolHabilidades, Camara

    [Header("Música y sonido")]
    [SerializeField] AudioSource musica;
    [SerializeField] Image iconoMusica, iconoSonido;
    [SerializeField] Sprite musicaOn, musicaOff, sonidoOn, sonidoOff;

    public bool Pausado { get; private set; }
    bool musicaApagada;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (Pausado) Continuar(); else Pausar();
        }
    }

    public void Pausar()
    {
        Pausado = true;
        canvasPausa.SetActive(true);
        if (canvasHUD) canvasHUD.SetActive(false);
        if (desenfoque) desenfoque.weight = 1f;
        Time.timeScale = 0f;
        foreach (var s in scriptsDelJuego) if (s) s.enabled = false; // así un clic no golpea el olivo
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (primerBoton && EventSystem.current) EventSystem.current.SetSelectedGameObject(primerBoton);
    }

    public void Continuar()
    {
        Pausado = false;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        canvasPausa.SetActive(false);
        if (canvasHUD) canvasHUD.SetActive(true);
        if (desenfoque) desenfoque.weight = 0f;
        Time.timeScale = 1f;
        foreach (var s in scriptsDelJuego) if (s) s.enabled = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void AlternarMusica()
    {
        musicaApagada = !musicaApagada;
        if (musica) musica.mute = musicaApagada;
        if (iconoMusica) iconoMusica.sprite = musicaApagada ? musicaOff : musicaOn;
    }

    public void AlternarSonido()
    {
        bool apagar = AudioListener.volume > 0f;
        AudioListener.volume = apagar ? 0f : 1f;
        if (iconoSonido) iconoSonido.sprite = apagar ? sonidoOff : sonidoOn;
    }

    public void GuardarYSalir()
    {
        Time.timeScale = 1f;
        // Aquí irá el guardado de la partida (SQLite, según el GDD)
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
