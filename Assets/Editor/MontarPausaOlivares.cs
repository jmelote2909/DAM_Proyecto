using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using N = MontarHUDOlivares;

// Monta el menú de pausa de Figma en la escena abierta: menú Olivares → Montar menú de pausa.
// Se ejecuta solo una vez al compilar. Medidas del frame de Figma (1600 × 900).
[InitializeOnLoad]
public static class MontarPausaOlivares
{
    const string RutaPerfil = "Assets/Settings/DesenfoquePausa.asset";
    static string ClaveHecho => "OlivaresPausaMontada_" + Application.dataPath;

    static MontarPausaOlivares()
    {
        if (EditorPrefs.GetBool(ClaveHecho, false)) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
            Montar();
        };
    }

    [MenuItem("Olivares/Montar menú de pausa")]
    public static void Montar()
    {
        var viejo = GameObject.Find("Pausa");
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);

        var goRaiz = new GameObject("Pausa");
        Undo.RegisterCreatedObjectUndo(goRaiz, "Montar pausa");
        var menu = goRaiz.AddComponent<MenuPausa>();

        // ---- Canvas ----
        var goCanvas = new GameObject("Canvas_Pausa", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        goCanvas.transform.SetParent(goRaiz.transform, false);
        var canvas = goCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var esc = goCanvas.GetComponent<CanvasScaler>();
        esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        esc.referenceResolution = new Vector2(1600, 900);
        esc.matchWidthOrHeight = 0.5f;
        esc.referencePixelsPerUnit = 100f;
        var raiz = new N.Nodo { rt = (RectTransform)goCanvas.transform, origen = Vector2.zero };

        // Oscurecido a pantalla completa
        var osc = new GameObject("Oscurecido", typeof(RectTransform), typeof(Image));
        var ort = (RectTransform)osc.transform;
        ort.SetParent(raiz.rt, false);
        ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one; ort.offsetMin = ort.offsetMax = Vector2.zero;
        osc.GetComponent<Image>().color = new Color(0.1f, 0.06f, 0.02f, 0.35f);

        // Contenido de 1600 × 900 centrado
        var c = N.Grupo(raiz, "Contenido", 0, 0, 1600, 900, new Vector2(0.5f, 0.5f));
        Exacto(c, "Marco de troncos", "Pausa/marco_troncos", 0, 0, 1600, 900);
        Exacto(c, "Ramita izquierda", "Pausa/ramita_olivo", 262, 520, 220, 340);
        Girar(Exacto(c, "Ramita derecha", "Pausa/ramita_olivo", 1132, 130, 220, 340).rectTransform, 180f);
        Exacto(c, "Titulo", "Pausa/titulo_pausa", 671.5f, 187, 257, 118);
        var sub = N.Texto(c, "Subtitulo", "Esc para volver al juego", 600, 290, 400, 25, "Nunito-Bold", 18, N.C("#857A69"), 0, true);
        sub.alignment = TMPro.TextAlignmentOptions.Center;

        var continuar = Tablon(c, "Continuar", 590, 318, 420, 80, "icono_menu_continuar", 705, "Continuar", 759, out _);
        Tablon(c, "Como se juega", 590, 412, 420, 80, "icono_menu_ayuda", 676, "Cómo se juega", 730, out _);
        Tablon(c, "Ajustes", 590, 506, 420, 80, "icono_menu_ajustes", 723, "Ajustes", 777, out _);
        var musica = Tablon(c, "Musica", 590, 600, 205, 80, "icono_menu_musica", 619, "Música", 673, out var icMusica);
        var sonido = Tablon(c, "Sonido", 805, 600, 205, 80, "icono_menu_sonido", 835, "Sonido", 889, out var icSonido);
        var salir = Tablon(c, "Guardar y salir", 906.5f, 730.5f, 330, 80, "icono_menu_salir", 941.5f, "Guardar y salir", 995.5f, out _);
        Girar((RectTransform)salir.transform, 2f);

        // ---- Desenfoque del juego (URP Depth of Field) ----
        var volumen = CrearDesenfoque();
        var cam = Camera.main;
        if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        // ---- Conexiones ----
        var so = new SerializedObject(menu);
        so.FindProperty("canvasPausa").objectReferenceValue = goCanvas;
        so.FindProperty("canvasHUD").objectReferenceValue = GameObject.Find("Canvas_HUD");
        so.FindProperty("desenfoque").objectReferenceValue = volumen;
        so.FindProperty("primerBoton").objectReferenceValue = continuar.gameObject;
        so.FindProperty("iconoMusica").objectReferenceValue = icMusica;
        so.FindProperty("iconoSonido").objectReferenceValue = icSonido;
        so.FindProperty("musicaOn").objectReferenceValue = N.Spr("Iconos/Menu/icono_menu_musica");
        so.FindProperty("musicaOff").objectReferenceValue = N.Spr("Iconos/Menu/icono_menu_musica_off");
        so.FindProperty("sonidoOn").objectReferenceValue = N.Spr("Iconos/Menu/icono_menu_sonido");
        so.FindProperty("sonidoOff").objectReferenceValue = N.Spr("Iconos/Menu/icono_menu_sonido_off");
        var scripts = new List<MonoBehaviour>();
        var jugador = Object.FindFirstObjectByType<ControlJugador>();
        if (jugador) { scripts.Add(jugador); var arbol = jugador.GetComponent<ArbolHabilidades>(); if (arbol) scripts.Add(arbol); }
        var camara = Object.FindFirstObjectByType<Camara>();
        if (camara) scripts.Add(camara);
        var lista = so.FindProperty("scriptsDelJuego");
        lista.arraySize = scripts.Count;
        for (int i = 0; i < scripts.Count; i++) lista.GetArrayElementAtIndex(i).objectReferenceValue = scripts[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        UnityEventTools.AddPersistentListener(continuar.onClick, menu.Continuar);
        UnityEventTools.AddPersistentListener(musica.onClick, menu.AlternarMusica);
        UnityEventTools.AddPersistentListener(sonido.onClick, menu.AlternarSonido);
        UnityEventTools.AddPersistentListener(salir.onClick, menu.GuardarYSalir);

        goCanvas.SetActive(false); // empieza cerrado

        var escena = goRaiz.scene;
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        EditorPrefs.SetBool(ClaveHecho, true);
        Debug.Log($"[Olivares] Menú de pausa montado en {escena.name} ({scripts.Count} scripts se pausan) y escena guardada.");
    }

    // Botón de tablón: brillo (oculto) + tablón + icono + texto
    static Button Tablon(N.Nodo padre, string nombre, float x, float y, float w, float h,
                         string icono, float ix, string texto, float tx, out Image imgIcono)
    {
        var b = N.Hijo(padre, nombre, x, y, w, h);
        var brillo = N.Panel(b, "Brillo", "Pausa/tablon_brillo", x, y, w, h, 35, 27, 34, 45);
        brillo.gameObject.SetActive(false);
        var fondo = N.Panel(b, "Tablon", "Pausa/tablon", x, y, w, h, 11, 3, 10, 21);
        fondo.raycastTarget = true;
        imgIcono = N.Panel(b, "Icono", "Iconos/Menu/" + icono, ix, y + 14, 40, 40, 0, 0, 0, 0);
        imgIcono.preserveAspect = true;
        N.Texto(b, "Texto", texto, tx, y + 16, 260, 36, "Fredoka-SemiBold", 30, N.C("#3A2A1C"), 0, true);
        var boton = b.rt.gameObject.AddComponent<Button>();
        boton.targetGraphic = fondo;
        boton.transition = Selectable.Transition.None;
        b.rt.gameObject.AddComponent<BotonTablon>().brillo = brillo.gameObject;
        return boton;
    }

    // Sprite sin sombra ni margen: ocupa exactamente (x, y, w, h)
    static Image Exacto(N.Nodo padre, string nombre, string sprite, float x, float y, float w, float h)
    {
        var img = N.Panel(padre, nombre, sprite, x, y, w, h, -1, -1, -1, -1);
        img.type = Image.Type.Simple;
        return img;
    }

    // Gira alrededor del centro (en Figma y en Unity, positivo = antihorario)
    static void Girar(RectTransform rt, float grados)
    {
        var tam = rt.sizeDelta;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition += new Vector2(tam.x / 2f, -tam.y / 2f);
        rt.localEulerAngles = new Vector3(0, 0, grados);
    }

    static Volume CrearDesenfoque()
    {
        var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RutaPerfil);
        if (perfil == null)
        {
            perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(perfil, RutaPerfil);
        }
        if (!perfil.TryGet(out DepthOfField dof))
        {
            dof = perfil.Add<DepthOfField>(true);
            dof.name = "DepthOfField";
            AssetDatabase.AddObjectToAsset(dof, perfil);
        }
        dof.active = true;
        dof.mode.Override(DepthOfFieldMode.Gaussian);
        dof.gaussianStart.Override(0f);
        dof.gaussianEnd.Override(1f);
        dof.gaussianMaxRadius.Override(1.5f);
        dof.highQualitySampling.Override(true);
        EditorUtility.SetDirty(dof);
        EditorUtility.SetDirty(perfil);
        AssetDatabase.SaveAssets();

        var go = GameObject.Find("Desenfoque pausa");
        if (go == null)
        {
            go = new GameObject("Desenfoque pausa");
            Undo.RegisterCreatedObjectUndo(go, "Montar pausa");
        }
        var vol = go.GetComponent<Volume>();
        if (vol == null) vol = go.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 10;
        vol.weight = 0f;
        vol.sharedProfile = perfil;
        return vol;
    }
}
