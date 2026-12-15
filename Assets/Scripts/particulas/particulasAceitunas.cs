// Partículas de aceituna que caen del olivo. Va en la raíz del prefab del olivo.
//
//  · Golpe(kg, desde)        → con la vara y el peine: un puñado de aceitunas cae por el lado
//                               de la copa que mira al jugador. Más kg por golpe, más aceitunas.
//    Golpe(kg, desde, apertura) → igual, con el puñado más repartido (peine ≈ 1,6; vara = 1).
//  · EmpezarLluvia(kgPorSeg) → con las vareadoras: lluvia de aceituna por toda la copa, con hojas
//    PararLluvia()              que caen despacio y planeando, hasta que se pare la máquina.
//  · Lluvia(segundos, kgPorSeg) → lo mismo, pero se para sola al pasar ese tiempo.
//
// Lo crea todo por código (malla de la aceituna, sistema de partículas y plano del suelo),
// así que no hace falta prefab ni importar nada. Ver «Partículas de aceituna» en el README.
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class ParticulasAceituna : MonoBehaviour
{
    [Header("Copa del olivo (en coordenadas del olivo)")]
    [Tooltip("Centro de la copa. El de olivo_ligero_con_aceitunas.glb.")]
    public Vector3 centroCopa = new Vector3(-0.2f, 3.4f, 0f);
    [Tooltip("Semiejes de la copa: de aquí salen las aceitunas de la lluvia.")]
    public Vector3 radioCopa = new Vector3(2.6f, 1.2f, 2.6f);
    [Tooltip("Altura del suelo donde rebotan (el fardo va casi a ras de suelo).")]
    public float alturaSuelo = 0.06f;

    [Header("Golpe (vara y peine)")]
    public int aceitunasPorKg = 4;
    public int minimoPorGolpe = 8;
    public int maximoPorGolpe = 40;

    [Header("Lluvia (vareadoras)")]
    [Tooltip("Aceitunas por segundo por cada kg/s de la máquina. Eléctrica 6,7 kg/s ≈ 53/s; gasolina 13,3 kg/s ≈ 107/s.")]
    public float aceitunasPorKgSegundo = 8f;
    public float minimoPorSegundo = 15f;
    public float maximoPorSegundo = 150f;
    [Tooltip("Hojas que caen en la lluvia por cada aceituna (0 = sin hojas). Eléctrica ≈ 16/s; gasolina ≈ 32/s.")]
    [Range(0f, 1f)] public float hojasPorAceituna = 0.3f;
    [Tooltip("Largo de cada hoja en metros (las del olivo miden de 0,2 a 0,4 m).")]
    public float tamanoHoja = 0.32f;
    public Color hoja = new Color32(0x6b, 0x7a, 0x57, 0xff);      // Hoja
    public Color hojaPlata = new Color32(0xb2, 0xb8, 0xa2, 0xff); // HojaPlata
    public Color hojaMedia = new Color32(0x8a, 0x94, 0x76, 0xff); // HojaMedia

    [Header("Aspecto")]
    [Tooltip("Largo de cada aceituna en metros (las del olivo miden unos 0,2 m).")]
    public float tamano = 0.2f;
    public Color morada = new Color32(0x4a, 0x1d, 0x3b, 0xff); // AceitunaMorada de comun/paleta.mjs
    public Color verde = new Color32(0xc3, 0xe1, 0x3a, 0xff);  // AceitunaVerde
    [Range(0f, 1f)] public float partMoradas = 0.55f;          // igual que en el olivo
    [Tooltip("Material de partículas con color de vértice (URP: Particles/Simple Lit). " +
             "Si se deja vacío se busca uno, pero en una build conviene asignarlo.")]
    public Material material;

    ParticleSystem ps, psHojas;
    Transform suelo;
    float finLluvia = -1f;
    bool lluviaSinFin;

    public bool Lloviendo => lluviaSinFin || finLluvia > 0f;

    void Awake()
    {
        Crear();
        CrearHojas();
    }

    // ---------------------------------------------------------------- uso desde el juego

    /// Un golpe de vara o de peine. `desde`: posición del que varea (las aceitunas caen por ese lado).
    public void Golpe(float kg, Vector3 desde) => StartCoroutine(SoltarGolpe(kg, desde, true, 1f));

    /// Igual, con el puñado más o menos repartido por la copa: 1 = vara; el peine, más (≈ 1,6).
    public void Golpe(float kg, Vector3 desde, float apertura) => StartCoroutine(SoltarGolpe(kg, desde, true, apertura));

    /// Un golpe sin saber desde dónde: cae por un lado cualquiera de la copa.
    public void Golpe(float kg) => StartCoroutine(SoltarGolpe(kg, Vector3.zero, false, 1f));

    /// Enciende la lluvia hasta llamar a PararLluvia (mientras la vareadora está vareando este olivo).
    public void EmpezarLluvia(float kgPorSegundo)
    {
        lluviaSinFin = true;
        Ritmo(kgPorSegundo);
    }

    public void PararLluvia()
    {
        lluviaSinFin = false;
        finLluvia = -1f;
        Ritmo(0f);
    }

    /// Lluvia que se para sola a los `segundos`. Si ya llovía, alarga hasta el final más tardío.
    public void Lluvia(float segundos, float kgPorSegundo)
    {
        finLluvia = Mathf.Max(finLluvia, Time.time + segundos);
        Ritmo(kgPorSegundo);
    }

    void Update()
    {
        if (!lluviaSinFin && finLluvia > 0f && Time.time >= finLluvia) PararLluvia();
    }

    // ---------------------------------------------------------------- golpe

    IEnumerator SoltarGolpe(float kg, Vector3 desde, bool conLado, float apertura)
    {
        int n = Mathf.Clamp(Mathf.RoundToInt(kg * aceitunasPorKg) + minimoPorGolpe / 2, minimoPorGolpe, maximoPorGolpe);

        // lado de la copa que mira al jugador (en el plano horizontal del olivo)
        Vector3 lado;
        if (conLado)
        {
            lado = transform.InverseTransformPoint(desde) - centroCopa;
            lado.y = 0f;
            if (lado.sqrMagnitude < 0.01f) lado = Vector3.forward;
        }
        else
        {
            Vector2 r = Random.insideUnitCircle.normalized;
            lado = new Vector3(r.x, 0f, r.y);
        }
        lado.Normalize();
        Vector3 zona = centroCopa + Vector3.Scale(lado, radioCopa) * 0.6f + Vector3.down * radioCopa.y * 0.3f;

        // no caen todas a la vez: la mayoría en el golpe y el resto en las 0,3 s siguientes
        int primero = Mathf.CeilToInt(n * 0.6f);
        Soltar(primero, zona, lado, apertura);
        int quedan = n - primero;
        while (quedan > 0)
        {
            yield return new WaitForSeconds(Random.Range(0.05f, 0.1f));
            int k = Mathf.Min(quedan, Random.Range(1, 4));
            Soltar(k, zona, lado, apertura);
            quedan -= k;
        }
    }

    void Soltar(int n, Vector3 zona, Vector3 lado, float apertura)
    {
        var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < n; i++)
        {
            Vector3 local = zona + Vector3.Scale(Random.insideUnitSphere, new Vector3(0.9f * apertura, 0.5f, 0.9f * apertura));
            p.position = transform.TransformPoint(local);
            // un empujón hacia fuera y un poco hacia arriba, como si saltaran de la rama
            Vector3 v = lado * Random.Range(0.3f, 1.4f) + Random.insideUnitSphere * 0.5f + Vector3.up * Random.Range(0f, 1.2f);
            p.velocity = transform.TransformVector(v);
            ps.Emit(p, 1);
        }
    }

    // ---------------------------------------------------------------- lluvia

    void Ritmo(float kgPorSegundo)
    {
        var e = ps.emission;
        float porSeg = kgPorSegundo > 0f
            ? Mathf.Clamp(kgPorSegundo * aceitunasPorKgSegundo, minimoPorSegundo, maximoPorSegundo)
            : 0f;
        e.rateOverTime = porSeg;
        var eh = psHojas.emission;
        eh.rateOverTime = porSeg * hojasPorAceituna;
    }

    // ---------------------------------------------------------------- construcción

    void Crear()
    {
        var go = new GameObject("ParticulasAceituna");
        go.transform.SetParent(transform, false);
        ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 2.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.8f); // solo la lluvia; el golpe da su velocidad
        main.startSize = new ParticleSystem.MinMaxCurve(tamano * 0.85f, tamano * 1.15f);
        main.startRotation3D = true;
        var giro = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationX = giro;
        main.startRotationY = giro;
        main.startRotationZ = giro;
        main.startColor = new ParticleSystem.MinMaxGradient(Colores()) { mode = ParticleSystemGradientMode.RandomColor };
        main.gravityModifier = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 800;

        var emision = ps.emission;
        emision.rateOverTime = 0f;

        // la lluvia sale de toda la copa (una esfera aplastada)
        var forma = ps.shape;
        forma.enabled = true;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 1f;
        forma.radiusThickness = 1f;
        forma.position = centroCopa;
        forma.scale = radioCopa;

        // dan vueltas al caer y se van frenando
        var rot = ps.rotationOverLifetime;
        rot.enabled = true;
        rot.separateAxes = true;
        var frena = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.35f, 0f));
        var frenaNeg = new AnimationCurve(new Keyframe(0f, -1f), new Keyframe(0.35f, 0f));
        rot.x = new ParticleSystem.MinMaxCurve(9f, frenaNeg, frena);
        rot.y = new ParticleSystem.MinMaxCurve(9f, frenaNeg, frena);
        rot.z = new ParticleSystem.MinMaxCurve(9f, frenaNeg, frena);

        // al final de su vida encogen en el suelo (así no hace falta material transparente)
        var tam = ps.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.82f, 1f), new Keyframe(1f, 0f)));

        // rebotan en el suelo del olivo (sobre el fardo)
        suelo = new GameObject("SueloParticulas").transform;
        suelo.SetParent(transform, false);
        suelo.localPosition = new Vector3(0f, alturaSuelo, 0f);
        var col = ps.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.Planes;
        col.SetPlane(0, suelo);
        col.bounce = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
        col.dampen = new ParticleSystem.MinMaxCurve(0.4f, 0.6f);
        col.lifetimeLoss = 0f;
        col.radiusScale = 0.65f;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = MallaAceituna();
        r.alignment = ParticleSystemRenderSpace.World;
        r.material = material != null ? material : MaterialPorDefecto();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = true;

        ps.Play();
    }

    // Hojas de la lluvia: salen de toda la copa con las aceitunas, pero caen despacio,
    // planean de lado a lado y dan vueltas hasta posarse en el fardo.
    void CrearHojas()
    {
        var go = new GameObject("ParticulasHojas");
        go.transform.SetParent(transform, false);
        psHojas = go.AddComponent<ParticleSystem>();
        psHojas.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = psHojas.main;
        main.playOnAwake = false;
        main.loop = true;
        main.duration = 1f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 5.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(tamanoHoja * 0.8f, tamanoHoja * 1.2f);
        main.startRotation3D = true;
        var giro = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationX = giro;
        main.startRotationY = giro;
        main.startRotationZ = giro;
        main.startColor = new ParticleSystem.MinMaxGradient(ColoresHojas()) { mode = ParticleSystemGradientMode.RandomColor };
        main.gravityModifier = 0.3f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 400;

        var emision = psHojas.emission;
        emision.rateOverTime = 0f;

        var forma = psHojas.shape;
        forma.enabled = true;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 1f;
        forma.radiusThickness = 1f;
        forma.position = centroCopa;
        forma.scale = radioCopa;

        // el aire las frena: no pasan de 0,9 m/s (tardan unos 4 s en bajar desde lo alto de la copa)
        var limite = psHojas.limitVelocityOverLifetime;
        limite.enabled = true;
        limite.limit = 0.9f;
        limite.dampen = 0.15f;

        // planean de lado a lado mientras caen; al llegar al suelo se quedan quietas
        var enSuelo = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.55f, 1f), new Keyframe(0.75f, 0f));
        var ruido = psHojas.noise;
        ruido.enabled = true;
        ruido.strength = new ParticleSystem.MinMaxCurve(1.2f, enSuelo);
        ruido.frequency = 0.6f;
        ruido.scrollSpeed = 0.4f;
        ruido.octaveCount = 1;
        ruido.quality = ParticleSystemNoiseQuality.Medium;

        var rot = psHojas.rotationOverLifetime;
        rot.enabled = true;
        rot.separateAxes = true;
        var negEnSuelo = new AnimationCurve(new Keyframe(0f, -1f), new Keyframe(0.55f, -1f), new Keyframe(0.75f, 0f));
        rot.x = new ParticleSystem.MinMaxCurve(3.5f, negEnSuelo, enSuelo);
        rot.y = new ParticleSystem.MinMaxCurve(1.5f, negEnSuelo, enSuelo);
        rot.z = new ParticleSystem.MinMaxCurve(3.5f, negEnSuelo, enSuelo);

        var tam = psHojas.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));

        // se posan sin rebotar
        var col = psHojas.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.Planes;
        col.SetPlane(0, suelo);
        col.bounce = 0f;
        col.dampen = 1f;
        col.lifetimeLoss = 0f;
        col.radiusScale = 0.1f;

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Mesh;
        r.mesh = MallaHoja();
        r.alignment = ParticleSystemRenderSpace.World;
        r.material = ps.GetComponent<ParticleSystemRenderer>().sharedMaterial;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = true;

        psHojas.Play();
    }

    Gradient ColoresHojas()
    {
        // como en el olivo: la mitad Hoja, un cuarto HojaPlata y un cuarto HojaMedia
        var g = new Gradient { mode = GradientMode.Fixed };
        g.SetKeys(
            new[] {
                new GradientColorKey(hoja, 0.5f),
                new GradientColorKey(hojaPlata, 0.75f),
                new GradientColorKey(hojaMedia, 1f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }

    // Hoja de olivo de 1 m de largo: lanceolada y doblada por el nervio. Lleva las caras
    // por los dos lados, así se ve con cualquier material aunque no sea de doble cara.
    static Mesh mallaHoja;
    static Mesh MallaHoja()
    {
        if (mallaHoja != null) return mallaHoja;
        var b = new Vector3(0f, -0.5f, 0f);       // pecíolo
        var t = new Vector3(0f, 0.5f, 0f);        // punta
        var i = new Vector3(-0.14f, -0.08f, 0.04f);
        var d = new Vector3(0.14f, -0.08f, 0.04f);
        var v = new[] { b, t, i, b, d, t, b, i, t, b, t, d };
        var tri = new int[v.Length];
        for (int k = 0; k < tri.Length; k++) tri[k] = k;
        mallaHoja = new Mesh { name = "Hoja" };
        mallaHoja.vertices = v;
        mallaHoja.triangles = tri;
        mallaHoja.RecalculateNormals();
        mallaHoja.RecalculateBounds();
        return mallaHoja;
    }

    Gradient Colores()
    {
        // gradiente de saltos: cada aceituna sale morada o verde, nunca una mezcla de las dos
        var g = new Gradient { mode = GradientMode.Fixed };
        Color moradaOscura = morada * 0.8f; moradaOscura.a = 1f;
        Color verdeOscura = Color.Lerp(verde, new Color(0.49f, 0.55f, 0.24f), 0.5f);
        float m = partMoradas;
        g.SetKeys(
            new[] {
                new GradientColorKey(morada, m * 0.6f),
                new GradientColorKey(moradaOscura, m),
                new GradientColorKey(verde, m + (1f - m) * 0.6f),
                new GradientColorKey(verdeOscura, 1f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }

    // Aceituna low-poly de 1 m de largo (el tamaño lo pone startSize): elipsoide de 8 × 5,
    // con los vértices sin compartir para que salga con sombreado plano como el resto del juego.
    static Mesh malla;
    static Mesh MallaAceituna()
    {
        if (malla != null) return malla;
        const int lados = 8, anillos = 5;
        var anillo = new Vector3[anillos + 1, lados];
        for (int j = 0; j <= anillos; j++)
        {
            float a = Mathf.PI * j / anillos;
            float y = 0.5f * Mathf.Cos(a), rr = 0.33f * Mathf.Sin(a);
            for (int i = 0; i < lados; i++)
            {
                float b = Mathf.PI * 2f * (i + 0.5f * (j % 2)) / lados;
                anillo[j, i] = new Vector3(rr * Mathf.Cos(b), y, rr * Mathf.Sin(b));
            }
        }
        var v = new System.Collections.Generic.List<Vector3>();
        void Tri(Vector3 a, Vector3 b, Vector3 c) { v.Add(a); v.Add(b); v.Add(c); }
        for (int j = 0; j < anillos; j++)
            for (int i = 0; i < lados; i++)
            {
                int k = (i + 1) % lados;
                Vector3 a = anillo[j, i], b = anillo[j, k], c = anillo[j + 1, i], d = anillo[j + 1, k];
                if (j > 0) Tri(a, b, c);
                if (j < anillos - 1) Tri(b, d, c);
            }
        var t = new int[v.Count];
        for (int i = 0; i < t.Length; i++) t[i] = i;
        // Unity usa el orden horario para la cara visible: se le da la vuelta a cada triángulo
        for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
        malla = new Mesh { name = "Aceituna" };
        malla.SetVertices(v);
        malla.SetTriangles(t, 0);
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
            if (s == null) continue;
            var m = new Material(s) { name = "Aceituna (partículas)" };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.1f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.1f);
            return m;
        }
        Debug.LogWarning("ParticulasAceituna: no encuentro un shader de partículas; asigna un material en el inspector.");
        return new Material(Shader.Find("Sprites/Default"));
    }
}
