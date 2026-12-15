// Humo del motor de la vareadora de gasolina. Lo añade Vareador al equiparla; no hace falta
// ponerlo a mano. Bocanadas grises low-poly que salen del escape, suben, crecen y se deshacen
// encogiendo (así vale un material opaco, como las aceitunas).
using UnityEngine;

[DisallowMultipleComponent]
public class HumoVareadora : MonoBehaviour
{
    [Tooltip("Salida del escape en coordenadas de la herramienta.")]
    public Vector3 salida = new Vector3(0f, -0.26f, -0.135f);
    [Tooltip("Hacia dónde sale, en coordenadas de la herramienta: hacia atrás y un poco arriba.")]
    public Vector3 direccion = new Vector3(0f, 0.4f, -1f);
    public float bocanadasPorSegundo = 18f;
    public float tamano = 0.12f;
    public Color claro = new Color(0.78f, 0.77f, 0.74f);
    public Color oscuro = new Color(0.45f, 0.44f, 0.42f);
    [Tooltip("Material de partículas opaco con color de vértice. Vacío = lo busca él.")]
    public Material material;

    ParticleSystem ps;

    void Awake() => Crear();

    /// Mueve la salida del humo (en coordenadas de la herramienta).
    public void Colocar(Vector3 escape)
    {
        salida = escape;
        if (ps != null) ps.transform.localPosition = escape;
    }

    public void Encender(bool si)
    {
        if (ps == null) return;
        var e = ps.emission;
        e.rateOverTime = si ? bocanadasPorSegundo : 0f;
    }

    void Crear()
    {
        var go = new GameObject("Humo");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = salida;
        go.transform.localRotation = Quaternion.LookRotation(direccion); // el cono sale por +Z
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.6f, tamano);
        main.startRotation3D = true;
        var giro = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationX = giro; main.startRotationY = giro; main.startRotationZ = giro;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(claro, 0f), new GradientColorKey(oscuro, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        main.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
        main.gravityModifier = -0.04f; // sube despacio
        main.simulationSpace = ParticleSystemSimulationSpace.World; // se queda atrás al moverse
        main.maxParticles = 60;

        var e = ps.emission;
        e.rateOverTime = 0f;

        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Cone;
        forma.angle = 20f;
        forma.radius = 0.015f;

        var ruido = ps.noise;
        ruido.enabled = true;
        ruido.strength = 0.3f;
        ruido.frequency = 1.5f;

        // crece al salir y se deshace encogiendo
        var tam = ps.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.4f), new Keyframe(0.35f, 1.6f), new Keyframe(1f, 0f)));

        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = Bocanada();
        r.alignment = ParticleSystemRenderSpace.World;
        r.material = material != null ? material : MaterialPorDefecto();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        ps.Play();
    }

    // Icosaedro de 1 m de diámetro con sombreado plano (vértices sin compartir).
    static Mesh malla;
    static Mesh Bocanada()
    {
        if (malla != null) return malla;
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        var p = new[] {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
        };
        int[] caras = {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
        };
        var v = new Vector3[caras.Length];
        var tri = new int[caras.Length];
        float esc = 0.5f / p[0].magnitude;
        for (int i = 0; i < caras.Length; i++) { v[i] = p[caras[i]] * esc; tri[i] = i; }
        // la lista va en sentido antihorario; Unity ve la cara por el lado horario
        for (int i = 0; i < tri.Length; i += 3) (tri[i + 1], tri[i + 2]) = (tri[i + 2], tri[i + 1]);
        malla = new Mesh { name = "Bocanada" };
        malla.vertices = v;
        malla.triangles = tri;
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        return malla;
    }

    static Material MaterialPorDefecto()
    {
        string[] nombres = {
            "Universal Render Pipeline/Particles/Simple Lit",
            "Universal Render Pipeline/Particles/Lit",
            "HDRP/Particles/Lit",
            "Particles/Standard Surface",
        };
        foreach (var n in nombres)
        {
            var s = Shader.Find(n);
            if (s != null) return new Material(s) { name = "Humo (partículas)" };
        }
        Debug.LogWarning("HumoVareadora: no encuentro un shader de partículas; asigna un material.");
        return new Material(Shader.Find("Sprites/Default"));
    }
}
