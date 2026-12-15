using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Monta el HUD de partida (opción A de Figma) en la escena abierta.
// Menú Olivares → Montar HUD. Si ya existe un Canvas_HUD, lo vuelve a crear.
// Todas las medidas son las del frame de Figma (1600 × 900, y hacia abajo).
public static class MontarHUDOlivares
{
    const string RutaSprites = "Assets/UI/OlivaresUI/";
    const string RutaFuentes = "Assets/UI/Fuentes/";
    const float AnchoRef = 1600f, AltoRef = 900f;

    internal class Nodo
    {
        public RectTransform rt;
        public Vector2 origen; // esquina superior izquierda en coordenadas de Figma
    }

    static readonly Dictionary<string, TMP_FontAsset> fuentes = new Dictionary<string, TMP_FontAsset>();
    static readonly Dictionary<string, Material> sinRelieve = new Dictionary<string, Material>();

    [MenuItem("Olivares/Montar HUD")]
    public static void Montar()
    {
        fuentes.Clear(); sinRelieve.Clear();

        var viejo = GameObject.Find("Canvas_HUD");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);

        // ---- Canvas ----
        var goCanvas = new GameObject("Canvas_HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(goCanvas, "Montar HUD");
        var canvas = goCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5;
        var escalador = goCanvas.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(AnchoRef, AltoRef);
        escalador.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        escalador.matchWidthOrHeight = 0.5f;
        escalador.referencePixelsPerUnit = 100f;
        var hud = goCanvas.AddComponent<HUDController>();
        var raiz = new Nodo { rt = (RectTransform)goCanvas.transform, origen = Vector2.zero };

        Color crema = C("#FFF6E3"), etiqueta = C("#FBE6BF"), oro = C("#FFE39A"), tinta = C("#3A2A1C");
        Color separador = C("#6E4426", 0.6f);

        // ---- Carga y dinero (arriba a la izquierda) ----
        var cd = Grupo(raiz, "CargaDinero", 30, 30, 293, 185, new Vector2(0, 1));
        Panel(cd, "Fondo", "Paneles/tablilla_madera", 30, 30, 293, 185, 16, 2, 16, 30);
        Panel(cd, "Medalla espuerta", "HUD/medalla_espuerta", 53, 53, 54, 54, 0, 0, 0, 4);
        Texto(cd, "Etiqueta carga", "CARGA", 121, 49, 120, 16, "Nunito-ExtraBold", 12, etiqueta, 12);
        hud.textoCarga = Texto(cd, "Texto carga", "12 / 50 kg", 121, 68, 180, 27, "Fredoka-SemiBold", 22, crema);
        hud.rellenoCarga = Barra(cd, "Barra carga", 121, 98, 180, 14, "Paneles/barra_fondo", Color.white, "Paneles/barra_relleno_oro", 12f / 50f);
        Caja(cd, "Separador", 53, 126, 240, 2, separador);
        Panel(cd, "Medalla moneda", "HUD/medalla_moneda", 53, 142, 54, 54, 0, 0, 0, 4);
        Texto(cd, "Etiqueta dinero", "DINERO", 121, 142, 120, 16, "Nunito-ExtraBold", 12, etiqueta, 12);
        hud.textoDinero = Texto(cd, "Texto dinero", "450 €", 121, 161, 170, 36, "Fredoka-Bold", 30, oro);

        // ---- Cuadrilla (abajo a la izquierda) ----
        var cu = Grupo(raiz, "Cuadrilla", 30, 696, 393, 170, new Vector2(0, 0));
        Panel(cu, "Fondo", "Paneles/tablilla_madera", 30, 696, 393, 170, 16, 2, 16, 30);
        Panel(cu, "Medalla sombrero", "HUD/medalla_sombrero", 53, 715, 54, 54, 0, 0, 0, 4);
        Texto(cu, "Etiqueta cuadrilla", "CUADRILLA", 121, 719, 160, 16, "Nunito-ExtraBold", 12, etiqueta, 12);
        hud.textoCuadrilla = Texto(cu, "Texto cuadrilla", "2 / 10 jornaleros", 121, 738, 270, 27, "Fredoka-SemiBold", 22, crema);
        Panel(cu, "Tira", "Paneles/tira_hundida", 53, 781, 348, 35, 0, 0, 0, 0);
        hud.sombreroContratado = Spr("HUD/sombrero_contratado");
        hud.sombreroLibre = Spr("HUD/sombrero_libre");
        hud.sombreros = new Image[10];
        for (int i = 0; i < 10; i++)
            hud.sombreros[i] = Panel(cu, "Sombrero " + (i + 1), i < 2 ? "HUD/sombrero_contratado" : "HUD/sombrero_libre",
                                     63 + 33 * i, 783, 31, 31, 0, 0, 0, 0);
        Texto(cu, "Etiqueta recogido", "Recogido hoy:", 53, 828, 100, 20, "Nunito-Bold", 15, etiqueta);
        hud.textoRecogidoHoy = Texto(cu, "Texto recogido", "38 kg", 157, 828, 120, 20, "Nunito-ExtraBold", 15, crema);

        // ---- Equipo (abajo en el centro) ----
        var eq = Grupo(raiz, "Equipo", 620, 690, 360, 176, new Vector2(0.5f, 0));
        Panel(eq, "Fondo", "Paneles/tablilla_madera", 620, 690, 360, 176, 16, 2, 16, 30);
        Ranura(eq, "Herramienta", 641, "HUD/icono_vara_oro", "Nv 1", "Vara tradicional", 4, 1);
        Caja(eq, "Separador", 799, 707, 3, 143, separador);
        Ranura(eq, "Espuerta", 820, "HUD/icono_espuerta_oro", "Nv 2", "Espuerta grande", 3, 2);

        // ---- Objetivo (abajo a la derecha) ----
        var ob = Grupo(raiz, "Objetivo", 1252, 741, 318, 125, new Vector2(1, 0));
        Panel(ob, "Fondo", "Paneles/pergamino", 1252, 741, 318, 125, 16, 2, 16, 30);
        Panel(ob, "Bandera", "HUD/bandera_objetivo", 1275, 760, 22, 22, 0, 0, 0, 0);
        Texto(ob, "Etiqueta objetivo", "OBJETIVO", 1305, 763, 120, 16, "Nunito-ExtraBold", 12, C("#7A6448"), 12, true);
        hud.textoObjetivo = Texto(ob, "Texto objetivo", "Contratar 3 jornaleros", 1275, 790, 280, 28, "Fredoka-SemiBold", 23, tinta, 0, true);
        hud.rellenoObjetivo = Barra(ob, "Barra objetivo", 1275, 830, 236, 14, null, C("#D9CAA6"), "Paneles/barra_relleno_verde", 2f / 3f);
        hud.textoProgresoObjetivo = Texto(ob, "Texto progreso", "2/3", 1521, 826, 40, 22, "Nunito-ExtraBold", 16, tinta, 0, true);

        // ---- Botones (arriba a la derecha) ----
        var bo = Grupo(raiz, "Botones", 1166, 30, 404, 53, new Vector2(1, 1));

        var est = Hijo(bo, "Estadisticas", 1166, 30, 187, 53);
        var fondoEst = Panel(est, "Fondo", "Paneles/boton_madera", 1166, 30, 187, 53, 14, 2, 14, 26);
        fondoEst.raycastTarget = true;
        est.rt.gameObject.AddComponent<Button>().targetGraphic = fondoEst;
        Panel(est, "Icono", "HUD/icono_estadisticas_crema", 1185, 43, 28, 28, 0, 0, 0, 0);
        Texto(est, "Texto", "Estadísticas", 1223, 44, 130, 25, "Fredoka-SemiBold", 21, crema);

        var hab = Hijo(bo, "Habilidades", 1369, 31, 201, 52);
        var normal = Panel(hab, "Normal", "Paneles/boton_madera", 1369, 31, 201, 52, 14, 2, 14, 26);
        var brillo = Panel(hab, "Brilla", "Paneles/boton_madera_brilla", 1369, 31, 201, 52, 25, 25, 25, 26);
        normal.raycastTarget = brillo.raycastTarget = true;
        normal.gameObject.SetActive(false);
        hab.rt.gameObject.AddComponent<Button>().targetGraphic = brillo;
        hud.habilidadesNormal = normal.gameObject;
        hud.habilidadesBrilla = brillo.gameObject;
        Texto(hab, "Texto", "Habilidades", 1388, 44, 120, 25, "Fredoka-SemiBold", 21, crema);
        Panel(hab, "Tecla", "Paneles/tecla", 1509, 44, 44, 26, 0, 0, 0, 3);
        var tab = Texto(hab, "Tecla texto", "Tab", 1509, 44, 44, 26, "Nunito-ExtraBold", 14, tinta, 0, true);
        tab.alignment = TextAlignmentOptions.Center;

        hud.jugador = Object.FindFirstObjectByType<ControlJugador>();
        if (hud.jugador != null) hud.habilidades = hud.jugador.GetComponent<ArbolHabilidades>();
        else Debug.LogWarning("[Olivares] No hay ningún ControlJugador en la escena: la barra de carga no se moverá.");

        EditorUtility.SetDirty(hud);
        var escena = goCanvas.scene;
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Selection.activeGameObject = goCanvas;
        Debug.Log($"[Olivares] HUD montado en {escena.name} y escena guardada.");
    }

    // ---------- Piezas ----------

    // Hueco de equipo: ranura + icono + etiqueta de nivel + nombre + rombos de mejora
    static void Ranura(Nodo padre, string nombre, float x, string icono, string nivel, string titulo, int pasos, int tiene)
    {
        var col = Hijo(padre, nombre, x, 707, 140, 143);
        Panel(col, "Hueco", "HUD/ranura_equipo", x + 24, 707, 92, 92, 0, 0, 0, 2);
        Panel(col, "Icono", icono, x + 39, 721, 62, 62, 0, 0, 0, 0);
        Panel(col, "Etiqueta nivel", "Paneles/etiqueta_nivel", x + 67, 770, 41, 21, 0, 0, 0, 0);
        var nv = Texto(col, "Nivel", nivel, x + 67, 770, 41, 21, "Nunito-ExtraBold", 12, C("#3A2A1C"), 0, true);
        nv.alignment = TextAlignmentOptions.Center;
        var t = Texto(col, "Nombre", titulo, x, 806, 140, 19, "Fredoka-SemiBold", 16, C("#FFF6E3"));
        t.alignment = TextAlignmentOptions.Center;
        float ancho = pasos * 15 + (pasos - 1) * 6;
        float x0 = x + (140 - ancho) / 2f;
        for (int i = 0; i < pasos; i++)
            Panel(col, "Mejora " + (i + 1), i < tiene ? "HUD/rombo_tiene" : "HUD/rombo_falta", x0 + 21 * i, 832, 15, 18, 0, 0, 0, 0);
    }

    // Barra con fondo y relleno; devuelve el relleno (se estira con anchorMax.x)
    static RectTransform Barra(Nodo padre, string nombre, float x, float y, float w, float h,
                               string spriteFondo, Color colorFondo, string spriteRelleno, float fraccion)
    {
        var zona = Hijo(padre, nombre, x, y, w, h);
        if (spriteFondo != null) Panel(zona, "Fondo", spriteFondo, x, y, w, h, 0, 0, 0, 0);
        else
        {
            var f = Caja(zona, "Fondo", x, y, w, h, colorFondo);
            f.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            f.type = Image.Type.Sliced;
        }
        var relleno = Panel(zona, "Relleno", spriteRelleno, x, y, w, h, 0, 0, 0, 0).rectTransform;
        relleno.anchorMin = Vector2.zero;
        relleno.anchorMax = new Vector2(fraccion, 1f);
        relleno.pivot = new Vector2(0f, 0.5f);
        relleno.offsetMin = new Vector2(-1f, -1f); // el PNG lleva 1 px de margen
        relleno.offsetMax = new Vector2(1f, 1f);
        return relleno;
    }

    // ---------- Ayudantes de colocación ----------

    // Grupo anclado a una esquina de la pantalla. esquina: (0,1) arriba izq, (1,1) arriba der,
    // (0,0) abajo izq, (1,0) abajo der, (0.5,0) abajo centro.
    internal static Nodo Grupo(Nodo raiz, string nombre, float x, float y, float w, float h, Vector2 esquina)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(raiz.rt, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = esquina;
        float px = x + w * esquina.x, py = y + h * (1f - esquina.y);
        rt.anchoredPosition = new Vector2(px - AnchoRef * esquina.x, -(py - AltoRef * (1f - esquina.y)));
        rt.sizeDelta = new Vector2(w, h);
        return new Nodo { rt = rt, origen = new Vector2(x, y) };
    }

    internal static Nodo Hijo(Nodo padre, string nombre, float x, float y, float w, float h)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre.rt, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x - padre.origen.x, -(y - padre.origen.y));
        rt.sizeDelta = new Vector2(w, h);
        return new Nodo { rt = rt, origen = new Vector2(x, y) };
    }

    // Sprite exportado de Figma. (x, y, w, h) es la parte visible; i/a/d/b es lo que sobresale
    // su sombra por izquierda/arriba/derecha/abajo. Todos los PNG llevan además 1 px de margen.
    internal static Image Panel(Nodo padre, string nombre, string sprite, float x, float y, float w, float h,
                       float i, float a, float d, float b)
    {
        var n = Hijo(padre, nombre, x - i - 1, y - a - 1, w + i + d + 2, h + a + b + 2);
        var img = n.rt.gameObject.AddComponent<Image>();
        img.sprite = Spr(sprite);
        img.type = img.sprite != null && img.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        img.raycastTarget = false;
        return img;
    }

    internal static Image Caja(Nodo padre, string nombre, float x, float y, float w, float h, Color color)
    {
        var n = Hijo(padre, nombre, x, y, w, h);
        var img = n.rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    internal static TextMeshProUGUI Texto(Nodo padre, string nombre, string texto, float x, float y, float w, float h,
                                 string fuente, float tam, Color color, float espaciado = 0f, bool sinRelieveOscuro = false)
    {
        var n = Hijo(padre, nombre, x, y, w, h);
        var t = n.rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = Fuente(fuente);
        if (sinRelieveOscuro) t.fontSharedMaterial = SinRelieve(t.font);
        t.text = texto;
        t.fontSize = tam;
        t.color = color;
        t.characterSpacing = espaciado;
        t.alignment = TextAlignmentOptions.Left;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // ---------- Recursos ----------

    internal static Sprite Spr(string ruta)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(RutaSprites + ruta + ".png");
        if (s == null) Debug.LogError("[Olivares] No encuentro el sprite " + ruta);
        return s;
    }

    internal static TMP_FontAsset Fuente(string nombre)
    {
        if (!fuentes.TryGetValue(nombre, out var fa))
        {
            fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(RutaFuentes + nombre + " SDF.asset");
            if (fa == null) Debug.LogError("[Olivares] Falta la fuente " + nombre + " SDF (menú Olivares → Crear fuentes)");
            fuentes[nombre] = fa;
        }
        return fa;
    }

    // Copia del material de la fuente sin el relieve oscuro, para texto oscuro sobre pergamino
    internal static Material SinRelieve(TMP_FontAsset fa)
    {
        if (fa == null) return null;
        if (sinRelieve.TryGetValue(fa.name, out var m)) return m;
        string ruta = RutaFuentes + fa.name + " Sin relieve.mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(fa.material) { name = fa.name + " Sin relieve" };
            m.DisableKeyword(ShaderUtilities.Keyword_Underlay);
            AssetDatabase.CreateAsset(m, ruta);
        }
        sinRelieve[fa.name] = m;
        return m;
    }

    internal static Color C(string hex, float alfa = 1f)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        c.a = alfa;
        return c;
    }
}
