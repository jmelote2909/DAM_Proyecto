using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// ARCHIVO TEMPORAL: árbol de habilidades de prueba, mientras se implementa el definitivo.
//
// - Tab abre y cierra el árbol (también el botón "Habilidades" del HUD).
// - Dibuja un árbol con las habilidades que hay en ArbolHabilidades (se crea todo por código).
// - Restricción de prueba: "Aceitunas por golpe" no se puede subir hasta que
//   "Capacidad de inventario" esté al nivel máximo (lista "Requisitos" del Inspector).
//
// Depende de ArbolHabilidades: habilidades (Habilidad: nombre, tipo, nivel, nivelMaximo, coste,
// valorPorNivel, tecla), puntos, teclaDarPuntos y Comprar(). No modifica ese archivo.
// Poner en el mismo objeto que ControlJugador (Personaje).

[System.Serializable]
public class RequisitoTemporal
{
    [Tooltip("Habilidad que se bloquea")]
    public TipoMejora habilidad;
    [Tooltip("Habilidad que debe estar al nivel máximo para poder subir la anterior")]
    public TipoMejora requiere;
}

public class SkillTree : MonoBehaviour
{
    [Header("Control")]
    public KeyCode teclaAbrir = KeyCode.Tab;
    [Tooltip("Las teclas de ArbolHabilidades (1, 2, 3) se desactivan, porque se saltarían las restricciones. " +
             "Con esto marcado las gestiona este script respetándolas.")]
    public bool atajosDeTeclado = true;

    [Header("Restricciones (temporal)")]
    public List<RequisitoTemporal> requisitos = new List<RequisitoTemporal>
    {
        new RequisitoTemporal { habilidad = TipoMejora.KilosPorGolpe, requiere = TipoMejora.CapacidadInventario },
    };

    [Header("Tamaño del árbol")]
    public float anchoNodo = 280f;
    public float altoNodo = 110f;
    public float separacionX = 360f;
    public float separacionY = 150f;

    [Header("Enlaces (si se dejan vacíos se buscan solos)")]
    public ArbolHabilidades arbol;
    [Tooltip("Botón Habilidades del HUD. Se busca en Canvas_HUD/Botones/Habilidades.")]
    public Button botonHabilidades;
    [Tooltip("Se apagan mientras el árbol está abierto. Vacío = ControlJugador y los scripts de la cámara.")]
    public MonoBehaviour[] scriptsAPausar;

    private class Nodo
    {
        public Habilidad habilidad;
        public Image fondo;
        public TextMeshProUGUI texto;
    }

    private ControlJugador jugador;
    private MenuPausa pausa;
    private GameObject canvasGO;
    private GameObject panel;
    private TextMeshProUGUI textoPuntos;
    private readonly List<Nodo> nodos = new List<Nodo>();
    private KeyCode[] teclasOriginales;

    private bool abierto = false;
    private float escalaTiempoPrevia = 1f;
    private CursorLockMode bloqueoPrevio;
    private bool cursorVisiblePrevio;
    private readonly List<MonoBehaviour> desactivados = new List<MonoBehaviour>();

    private static readonly Color colorMaximo = new Color(0.75f, 0.60f, 0.15f);
    private static readonly Color colorBloqueada = new Color(0.25f, 0.25f, 0.28f);
    private static readonly Color colorSinPuntos = new Color(0.20f, 0.30f, 0.45f);
    private static readonly Color colorComprable = new Color(0.20f, 0.55f, 0.30f);

    // Se añade solo al objeto que tiene ArbolHabilidades (Personaje) si no se ha puesto a mano
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CrearSiFalta()
    {
        if (FindFirstObjectByType<SkillTree>() != null) return;

        ArbolHabilidades existente = FindFirstObjectByType<ArbolHabilidades>();
        if (existente != null)
            existente.gameObject.AddComponent<SkillTree>();
    }

    void Start()
    {
        if (arbol == null) arbol = GetComponent<ArbolHabilidades>();
        if (arbol == null) arbol = FindFirstObjectByType<ArbolHabilidades>();
        if (arbol == null)
        {
            Debug.LogError("[SkillTree] No encuentro ArbolHabilidades en la escena");
            enabled = false;
            return;
        }

        jugador = arbol.GetComponent<ControlJugador>();
        if (jugador == null) jugador = FindFirstObjectByType<ControlJugador>();
        pausa = FindFirstObjectByType<MenuPausa>();

        if (FindFirstObjectByType<EventSystem>() == null)
            Debug.LogWarning("[SkillTree] Falta un EventSystem en la escena: los botones no responderán a los clics");

        // Las teclas de ArbolHabilidades se saltarían las restricciones: se apagan y las gestionamos aquí
        teclasOriginales = new KeyCode[arbol.habilidades.Count];
        for (int i = 0; i < arbol.habilidades.Count; i++)
        {
            teclasOriginales[i] = arbol.habilidades[i].tecla;
            arbol.habilidades[i].tecla = KeyCode.None;
        }

        PrepararScriptsAPausar();
        ConstruirInterfaz();
        panel.SetActive(false);

        if (botonHabilidades == null)
        {
            GameObject go = GameObject.Find("Canvas_HUD/Botones/Habilidades");
            if (go != null) botonHabilidades = go.GetComponent<Button>();
        }
        if (botonHabilidades != null)
            botonHabilidades.onClick.AddListener(Alternar);

        Debug.Log($"[SkillTree] Listo en '{name}': {teclaAbrir} abre el árbol ({arbol.habilidades.Count} habilidades)");
    }

    void OnDestroy()
    {
        if (botonHabilidades != null)
            botonHabilidades.onClick.RemoveListener(Alternar);

        if (abierto)
            Cerrar();

        // Devolver las teclas originales a ArbolHabilidades
        if (arbol != null && teclasOriginales != null)
            for (int i = 0; i < teclasOriginales.Length && i < arbol.habilidades.Count; i++)
                arbol.habilidades[i].tecla = teclasOriginales[i];

        if (canvasGO != null)
            Destroy(canvasGO);
    }

    void Update()
    {
        // Si se abre la pausa, el menú de pausa manda: el árbol se cierra sin tocar nada más
        if (pausa != null && pausa.Pausado)
        {
            if (abierto)
                CerrarPorPausa();
            return;
        }

        if (Input.GetKeyDown(teclaAbrir))
            Alternar();

        if (atajosDeTeclado)
        {
            for (int i = 0; i < teclasOriginales.Length && i < arbol.habilidades.Count; i++)
                if (teclasOriginales[i] != KeyCode.None && Input.GetKeyDown(teclasOriginales[i]))
                    Intentar(arbol.habilidades[i]);
        }

        if (abierto)
            Refrescar();
    }

    // ---------------------------------------------------------------- abrir y cerrar

    void Alternar()
    {
        if (pausa != null && pausa.Pausado) return;

        if (abierto) Cerrar(); else Abrir();
    }

    void Abrir()
    {
        Debug.Log("[SkillTree] Árbol abierto");
        abierto = true;
        panel.SetActive(true);

        escalaTiempoPrevia = Time.timeScale;
        Time.timeScale = 0f;

        desactivados.Clear();
        foreach (MonoBehaviour s in scriptsAPausar)
        {
            if (s != null && s.enabled)
            {
                s.enabled = false;
                desactivados.Add(s);
            }
        }

        bloqueoPrevio = Cursor.lockState;
        cursorVisiblePrevio = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        Refrescar();
    }

    void Cerrar()
    {
        Debug.Log("[SkillTree] Árbol cerrado");
        abierto = false;
        if (panel != null) panel.SetActive(false);

        Time.timeScale = escalaTiempoPrevia;

        foreach (MonoBehaviour s in desactivados)
            if (s != null) s.enabled = true;
        desactivados.Clear();

        Cursor.lockState = bloqueoPrevio;
        Cursor.visible = cursorVisiblePrevio;
    }

    // La pausa ya se encarga de la escala de tiempo, el cursor y los scripts
    void CerrarPorPausa()
    {
        abierto = false;
        panel.SetActive(false);
        desactivados.Clear();
    }

    void PrepararScriptsAPausar()
    {
        if (scriptsAPausar != null && scriptsAPausar.Length > 0)
            return;

        List<MonoBehaviour> lista = new List<MonoBehaviour>();
        if (jugador != null)
        {
            lista.Add(jugador);

            // Scripts de la cámara (giro con el ratón), sin tocar los componentes de Unity/URP
            if (jugador.camaraTransform != null)
            {
                foreach (MonoBehaviour mb in jugador.camaraTransform.GetComponents<MonoBehaviour>())
                {
                    if (mb == null || mb == this) continue;
                    string ns = mb.GetType().Namespace;
                    if (ns != null && ns.StartsWith("UnityEngine")) continue;
                    lista.Add(mb);
                }
            }
        }
        scriptsAPausar = lista.ToArray();
    }

    // ---------------------------------------------------------------- reglas

    Habilidad Buscar(TipoMejora tipo)
    {
        foreach (Habilidad h in arbol.habilidades)
            if (h.tipo == tipo)
                return h;
        return null;
    }

    // Habilidad que hay que tener al máximo para poder subir esta (o null si no tiene requisito)
    Habilidad RequisitoDe(Habilidad h)
    {
        foreach (RequisitoTemporal r in requisitos)
        {
            if (r.habilidad != h.tipo) continue;

            Habilidad requerida = Buscar(r.requiere);
            if (requerida != null && requerida != h)
                return requerida;
        }
        return null;
    }

    bool Desbloqueada(Habilidad h)
    {
        Habilidad r = RequisitoDe(h);
        return r == null || r.nivel >= r.nivelMaximo;
    }

    void Intentar(Habilidad h)
    {
        if (!Desbloqueada(h))
        {
            Habilidad r = RequisitoDe(h);
            Debug.Log($"[SkillTree] {h.nombre} está bloqueada: sube primero {r.nombre} al máximo ({r.nivel}/{r.nivelMaximo})");
            return;
        }

        arbol.Comprar(h);
        if (abierto) Refrescar();
    }

    // Columna del nodo: 0 si no tiene requisito, y una más que la de su requisito si lo tiene
    int Profundidad(Habilidad h, int guardia = 0)
    {
        Habilidad p = RequisitoDe(h);
        if (p == null || guardia > 10)
            return 0;
        return 1 + Profundidad(p, guardia + 1);
    }

    string Efecto(Habilidad h, int nivel)
    {
        float valor = nivel * h.valorPorNivel;
        return h.tipo == TipoMejora.VelocidadMovimiento
            ? "+" + Mathf.RoundToInt(valor * 100f) + "%"
            : "+" + valor + " kg";
    }

    // ---------------------------------------------------------------- interfaz

    void ConstruirInterfaz()
    {
        canvasGO = new GameObject("CanvasArbolHabilidades");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 8; // Encima del HUD (5) y debajo de la pausa (10)

        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGO.AddComponent<GraphicRaycaster>();

        // --- Colocar los nodos: columnas según los requisitos, y el hijo a la altura de su requisito ---
        List<Habilidad> lista = arbol.habilidades;
        int n = lista.Count;
        int[] columna = new int[n];
        int columnas = 1;
        for (int i = 0; i < n; i++)
        {
            columna[i] = Profundidad(lista[i]);
            columnas = Mathf.Max(columnas, columna[i] + 1);
        }

        float[] y = new float[n];
        int filaRaiz = 0;
        Dictionary<Habilidad, int> hijosColocados = new Dictionary<Habilidad, int>();
        for (int c = 0; c < columnas; c++)
        {
            for (int i = 0; i < n; i++)
            {
                if (columna[i] != c) continue;

                Habilidad padre = RequisitoDe(lista[i]);
                if (padre == null)
                {
                    y[i] = -filaRaiz * separacionY;
                    filaRaiz++;
                }
                else
                {
                    hijosColocados.TryGetValue(padre, out int colocados);
                    y[i] = y[lista.IndexOf(padre)] - colocados * separacionY;
                    hijosColocados[padre] = colocados + 1;
                }
            }
        }

        // Que dos nodos de la misma columna no se pisen
        for (int c = 0; c < columnas; c++)
        {
            List<int> enColumna = new List<int>();
            for (int i = 0; i < n; i++)
                if (columna[i] == c) enColumna.Add(i);

            enColumna.Sort((a, b) => y[b].CompareTo(y[a]));
            for (int k = 1; k < enColumna.Count; k++)
            {
                float maximo = y[enColumna[k - 1]] - separacionY;
                if (y[enColumna[k]] > maximo)
                    y[enColumna[k]] = maximo;
            }
        }

        // Centrar en vertical
        float minY = float.MaxValue, maxY = float.MinValue;
        for (int i = 0; i < n; i++)
        {
            minY = Mathf.Min(minY, y[i]);
            maxY = Mathf.Max(maxY, y[i]);
        }
        if (n == 0) { minY = 0f; maxY = 0f; }
        float centro = (minY + maxY) / 2f;

        Dictionary<Habilidad, Vector2> posiciones = new Dictionary<Habilidad, Vector2>();
        for (int i = 0; i < n; i++)
        {
            float x = (columna[i] - (columnas - 1) / 2f) * separacionX;
            posiciones[lista[i]] = new Vector2(x, y[i] - centro);
        }

        // --- Panel ---
        float anchoPanel = Mathf.Max(760f, columnas * separacionX + 120f);
        float altoPanel = Mathf.Max(480f, (maxY - minY) + altoNodo + 230f);

        Image panelImg = CrearImagen("Panel", canvasGO.transform, new Color(0.08f, 0.08f, 0.10f, 0.94f));
        panel = panelImg.gameObject;
        CentrarEn(panelImg.rectTransform, new Vector2(anchoPanel, altoPanel), Vector2.zero);

        TextMeshProUGUI titulo = CrearTexto("Titulo", panel.transform, "Árbol de habilidades", 40f, TextAlignmentOptions.Center);
        AnclarArriba(titulo.rectTransform, 60f, -12f);

        textoPuntos = CrearTexto("Puntos", panel.transform, "", 26f, TextAlignmentOptions.Center);
        AnclarArriba(textoPuntos.rectTransform, 40f, -72f);

        TextMeshProUGUI ayuda = CrearTexto("Ayuda", panel.transform,
            "Clic en una habilidad para mejorarla   -   " + teclaAbrir + ": cerrar", 20f, TextAlignmentOptions.Center);
        ayuda.color = new Color(1f, 1f, 1f, 0.6f);
        AnclarAbajo(ayuda.rectTransform, 36f, 10f);

        GameObject contenedor = new GameObject("Arbol", typeof(RectTransform));
        contenedor.transform.SetParent(panel.transform, false);
        CentrarEn((RectTransform)contenedor.transform, new Vector2(anchoPanel, altoPanel - 200f), new Vector2(0f, -15f));

        // --- Líneas entre habilidades (antes que los nodos, para que queden debajo) ---
        foreach (Habilidad h in lista)
        {
            Habilidad r = RequisitoDe(h);
            if (r == null) continue;

            CrearLinea(contenedor.transform,
                posiciones[r] + new Vector2(anchoNodo / 2f, 0f),
                posiciones[h] - new Vector2(anchoNodo / 2f, 0f));
        }

        // --- Nodos ---
        foreach (Habilidad h in lista)
        {
            Habilidad habilidad = h; // Copia para el botón

            Image fondo = CrearImagen("Nodo " + h.nombre, contenedor.transform, colorBloqueada);
            CentrarEn(fondo.rectTransform, new Vector2(anchoNodo, altoNodo), posiciones[h]);

            Button boton = fondo.gameObject.AddComponent<Button>();
            boton.targetGraphic = fondo;
            boton.onClick.AddListener(() => Intentar(habilidad));

            TextMeshProUGUI texto = CrearTexto("Texto", fondo.transform, "", 22f, TextAlignmentOptions.Center);
            RectTransform rt = texto.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8f, 8f);
            rt.offsetMax = new Vector2(-8f, -8f);

            nodos.Add(new Nodo { habilidad = h, fondo = fondo, texto = texto });
        }
    }

    // Redibuja textos y colores según el estado actual
    void Refrescar()
    {
        if (panel == null) return;

        string puntos = "Puntos: " + arbol.puntos + "     (" + arbol.teclaDarPuntos + " = dar punto de prueba)";
        if (textoPuntos.text != puntos)
            textoPuntos.text = puntos;

        foreach (Nodo nodo in nodos)
        {
            Habilidad h = nodo.habilidad;
            string estado;
            Color color;

            if (h.nivel >= h.nivelMaximo)
            {
                estado = "MÁXIMO";
                color = colorMaximo;
            }
            else if (!Desbloqueada(h))
            {
                Habilidad r = RequisitoDe(h);
                estado = "Bloqueada: " + r.nombre + " " + r.nivel + "/" + r.nivelMaximo;
                color = colorBloqueada;
            }
            else if (arbol.puntos < h.coste)
            {
                estado = "Coste: " + h.coste + " (faltan puntos)";
                color = colorSinPuntos;
            }
            else
            {
                estado = "Clic para mejorar  -  Coste: " + h.coste;
                color = colorComprable;
            }

            string efecto = Efecto(h, h.nivel);
            if (h.nivel < h.nivelMaximo)
                efecto += "  >  " + Efecto(h, h.nivel + 1);

            string texto = "<b>" + h.nombre + "</b>\nNivel " + h.nivel + "/" + h.nivelMaximo + "   " + efecto + "\n" + estado;

            nodo.fondo.color = color;
            if (nodo.texto.text != texto)
                nodo.texto.text = texto;
        }
    }

    // ---------- Ayudas para crear elementos de interfaz ----------

    Image CrearImagen(string nombre, Transform padre, Color color)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        Image img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    TextMeshProUGUI CrearTexto(string nombre, Transform padre, string contenido, float tamano, TextAlignmentOptions alineacion)
    {
        GameObject go = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(padre, false);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        t.text = contenido;
        t.fontSize = tamano;
        t.alignment = alineacion;
        t.color = Color.white;
        t.raycastTarget = false; // Que el texto no tape los clics del botón
        return t;
    }

    void CentrarEn(RectTransform rt, Vector2 tamano, Vector2 posicion)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = tamano;
        rt.anchoredPosition = posicion;
    }

    void AnclarArriba(RectTransform rt, float alto, float yPos)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(0f, alto);
        rt.anchoredPosition = new Vector2(0f, yPos);
    }

    void AnclarAbajo(RectTransform rt, float alto, float yPos)
    {
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, alto);
        rt.anchoredPosition = new Vector2(0f, yPos);
    }

    void CrearLinea(Transform padre, Vector2 a, Vector2 b)
    {
        Image img = CrearImagen("Linea", padre, new Color(1f, 1f, 1f, 0.5f));
        img.raycastTarget = false;

        Vector2 d = b - a;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(d.magnitude, 4f);
        rt.anchoredPosition = a;
        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
    }
}