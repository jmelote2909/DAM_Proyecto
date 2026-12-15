using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

// Crea los Font Asset de TextMeshPro del juego (Fredoka y Nunito) con el relieve
// de madera ya puesto. Se ejecuta solo una vez al compilar; para repetirlo:
// menú Olivares → Crear fuentes.
[InitializeOnLoad]
public static class CrearFuentesOlivares
{
    const string Carpeta = "Assets/UI/Fuentes";
    static readonly string[] Fuentes = { "Fredoka-Bold", "Fredoka-SemiBold", "Nunito-Bold", "Nunito-ExtraBold" };
    const string FuentePorDefecto = "Fredoka-SemiBold";
    const string Caracteres =
        " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
        "áéíóúÁÉÍÓÚñÑüÜ¡¿€ºª·×";
    static readonly Color ColorRelieve = new Color32(0x3A, 0x22, 0x12, 0xFF);

    static string ClaveHecho => "OlivaresFuentesHechas_" + Application.dataPath;

    static CrearFuentesOlivares()
    {
        if (EditorPrefs.GetBool(ClaveHecho, false)) return;
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            Crear();
        };
    }

    [MenuItem("Olivares/Crear fuentes")]
    public static void Crear()
    {
        TMP_FontAsset porDefecto = null;
        int creadas = 0;

        foreach (string nombre in Fuentes)
        {
            string rutaTtf = $"{Carpeta}/{nombre}.ttf";
            string rutaSdf = $"{Carpeta}/{nombre} SDF.asset";

            Font ttf = AssetDatabase.LoadAssetAtPath<Font>(rutaTtf);
            if (ttf == null)
            {
                Debug.LogError($"[Olivares] No encuentro {rutaTtf}");
                continue;
            }

            TMP_FontAsset fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(rutaSdf);
            if (fa == null)
            {
                fa = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024,
                                                   AtlasPopulationMode.Dynamic, true);
                if (fa == null)
                {
                    Debug.LogError($"[Olivares] TextMeshPro no pudo crear la fuente de {nombre}");
                    continue;
                }
                fa.name = nombre + " SDF";
                AssetDatabase.CreateAsset(fa, rutaSdf);

                fa.atlasTextures[0].name = nombre + " SDF Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);

                fa.material.name = nombre + " SDF Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                creadas++;
            }

            // Letras del castellano ya dentro del atlas (las demás se añaden solas al usarlas)
            fa.TryAddCharacters(Caracteres, out string faltan);
            if (!string.IsNullOrEmpty(faltan))
                Debug.LogWarning($"[Olivares] {nombre} no tiene estos caracteres: {faltan}");

            // Relieve oscuro debajo del texto, como en Figma
            Material mat = fa.material;
            mat.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            mat.SetColor(ShaderUtilities.ID_UnderlayColor, ColorRelieve);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -0.5f);
            mat.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0f);
            mat.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            EditorUtility.SetDirty(mat);
            EditorUtility.SetDirty(fa);

            if (nombre == FuentePorDefecto) porDefecto = fa;
        }

        // Fuente por defecto de los textos nuevos
        if (porDefecto != null && TMP_Settings.instance != null)
        {
            var so = new SerializedObject(TMP_Settings.instance);
            var prop = so.FindProperty("m_defaultFontAsset");
            if (prop != null)
            {
                prop.objectReferenceValue = porDefecto;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(TMP_Settings.instance);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorPrefs.SetBool(ClaveHecho, true);
        Debug.Log($"[Olivares] Fuentes listas: {creadas} nuevas, relieve aplicado, por defecto {FuentePorDefecto} SDF.");
    }
}
