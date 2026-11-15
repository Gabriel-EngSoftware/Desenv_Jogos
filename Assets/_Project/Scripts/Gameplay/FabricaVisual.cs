using System.Collections.Generic;
using UnityEngine;

public static class FabricaVisual
{
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Dictionary<string, Vector3> tamanhos = new Dictionary<string, Vector3>();

    static Material ghostMat;
    static float? alturaVasoBase;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetarCache()
    {
        tamanhos.Clear();
        alturaVasoBase = null;
    }

    public static string NomeTipo(TipoSuporte t)
    {
        switch (t)
        {
            case TipoSuporte.Chao: return "Canteiro de Chao";
            case TipoSuporte.VasoPequeno: return "Vaso Pequeno";
            case TipoSuporte.VasoGrande: return "Vaso Grande";
            default: return "Qualquer vaso";
        }
    }

    static Material Mat(string chave, Color cor)
    {
        if (!mats.TryGetValue(chave, out var m) || m == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.15f);
            mats[chave] = m;
        }
        m.color = cor;
        return m;
    }

    static GameObject Prim(Transform pai, string nome, PrimitiveType tipo, Vector3 pos, Vector3 esc, Material mat)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nome;
        go.transform.SetParent(pai, false);
        go.transform.localPosition = pos;
        go.transform.localScale = esc;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    public struct PartesSuporte
    {
        public Renderer terra;
        public Material terraSeca, terraMolhada;
        public Transform broto, flor;
        public TMPro.TMP_Text timer;
    }

    public static float AlturaAlvoDoTipo(TipoSuporte t)
    {
        if (!alturaVasoBase.HasValue)
        {
            float achada = 0f;
            foreach (var c in Object.FindObjectsByType<Canteiro>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (c.GetComponent<ObjetoColocado>() != null) continue;
                var vaso = c.transform.Find("Vaso");
                if (vaso == null) continue;

                var r = vaso.GetComponent<Renderer>();
                if (r != null && r.gameObject.activeInHierarchy && r.bounds.size.y > 0.05f)
                {
                    achada = r.bounds.size.y;
                    break;
                }
                var mf = vaso.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    float h = mf.sharedMesh.bounds.size.y * Mathf.Abs(vaso.lossyScale.y);
                    if (h > 0.05f) { achada = h; break; }
                }
            }
            if (achada > 0f) alturaVasoBase = achada;
        }

        float baseP = alturaVasoBase ?? 0.40f;
        switch (t)
        {
            case TipoSuporte.VasoGrande: return baseP * 1.45f;
            case TipoSuporte.Chao: return baseP * 0.70f;
            default: return baseP;
        }
    }

    public static PartesSuporte MontarSuporte(SuporteItem s, Transform raiz)
    {
        PartesSuporte p = default(PartesSuporte);
        Quaternion rotOrig = raiz.rotation;
        raiz.rotation = Quaternion.identity;

        Material matTerra = null;
        Vector3 escTerra = Vector3.one, posTerra = Vector3.zero;
        GameObject terra = null;

        if (s.prefab != null)
        {
            var modelo = Object.Instantiate(s.prefab, raiz);
            modelo.name = "Vaso";
            foreach (var c in modelo.GetComponentsInChildren<Collider>(true))
                if (Application.isPlaying) Object.Destroy(c); else Object.DestroyImmediate(c);
            NormalizarPorAltura(modelo, AlturaAlvoDoTipo(s.tipo));

            var terraExistente = EncontrarFilho(modelo.transform, "Terra");
            if (terraExistente != null)
            {
                terra = terraExistente.gameObject;
                var bt = BoundsDe(terra);
                posTerra = new Vector3(0f, bt.max.y - raiz.position.y, 0f);
            }
            else
            {
                var b = BoundsDe(modelo);
                float topo = b.max.y - raiz.position.y;
                posTerra = new Vector3(0f, topo - 0.05f, 0f);
                matTerra = Mat("terraEscura", new Color(0.38f, 0.26f, 0.17f));
                escTerra = new Vector3(b.size.x * 0.72f, 0.03f, b.size.z * 0.72f);
            }
        }
        else
        {
            float alt = AlturaAlvoDoTipo(s.tipo);
            Material matVaso;
            Vector3 escVaso;
            switch (s.tipo)
            {
                case TipoSuporte.Chao:
                    matVaso = Mat("chaoMadeira", new Color(0.75f, 0.6f, 0.42f));
                    escVaso = new Vector3(1.2f, alt, 0.7f);
                    matTerra = Mat("terraEscura", new Color(0.38f, 0.26f, 0.17f));
                    escTerra = new Vector3(1.0f, 0.03f, 0.55f);
                    posTerra = new Vector3(0, alt, 0);
                    Prim(raiz, "Chao", PrimitiveType.Cube, new Vector3(0, alt * 0.5f, 0), escVaso, matVaso);
                    break;
                case TipoSuporte.VasoGrande:
                    matVaso = Mat("vasoG", new Color(0.82f, 0.55f, 0.38f));
                    escVaso = new Vector3(0.95f, alt * 0.5f, 0.95f);
                    matTerra = Mat("terraEscura", new Color(0.38f, 0.26f, 0.17f));
                    escTerra = new Vector3(0.72f, 0.03f, 0.72f);
                    posTerra = new Vector3(0, alt, 0);
                    Prim(raiz, "Vaso", PrimitiveType.Cylinder, new Vector3(0, alt * 0.5f, 0), escVaso, matVaso);
                    break;
                default:
                    matVaso = Mat("vasoP", new Color(0.88f, 0.68f, 0.48f));
                    escVaso = new Vector3(0.65f, alt * 0.5f, 0.65f);
                    matTerra = Mat("terraEscura", new Color(0.38f, 0.26f, 0.17f));
                    escTerra = new Vector3(0.48f, 0.03f, 0.48f);
                    posTerra = new Vector3(0, alt, 0);
                    Prim(raiz, "Vaso", PrimitiveType.Cylinder, new Vector3(0, alt * 0.5f, 0), escVaso, matVaso);
                    break;
            }
        }

        if (terra == null)
            terra = Prim(raiz, "Terra", PrimitiveType.Cylinder, posTerra - new Vector3(0f, 0.02f, 0f), escTerra, matTerra);

        var broto = new GameObject("Broto").transform;
        broto.SetParent(raiz, false);
        broto.localPosition = posTerra;
        Prim(broto, "Caule", PrimitiveType.Cylinder, new Vector3(0, 0.18f, 0), new Vector3(0.06f, 0.18f, 0.06f), Mat("caule", new Color(0.3f, 0.65f, 0.35f)));
        Prim(broto, "FolhaE", PrimitiveType.Sphere, new Vector3(-0.15f, 0.38f, 0), new Vector3(0.3f, 0.08f, 0.17f), Mat("folha", new Color(0.35f, 0.8f, 0.4f)));
        Prim(broto, "FolhaD", PrimitiveType.Sphere, new Vector3(0.15f, 0.38f, 0), new Vector3(0.3f, 0.08f, 0.17f), Mat("folha", new Color(0.35f, 0.8f, 0.4f)));

        // O modelo da flor agora e criado sob demanda em CriarModeloFlor() quando a planta fica pronta
        var flor = new GameObject("Flor").transform;
        flor.SetParent(raiz, false);
        flor.localPosition = posTerra;

        var timerGO = new GameObject("Timer");
        timerGO.transform.SetParent(raiz, false);
        timerGO.transform.localPosition = posTerra + new Vector3(0, 1.10f, 0);
        timerGO.transform.localRotation = Quaternion.Euler(30f, 0, 0);
        var timer = timerGO.AddComponent<TMPro.TextMeshPro>();
        timer.text = "10s";
        timer.fontSize = 4f;
        timer.alignment = TMPro.TextAlignmentOptions.Center;
        timer.color = Color.white;
        timer.fontStyle = TMPro.FontStyles.Bold;
        timer.rectTransform.sizeDelta = new Vector2(6f, 2f);

        broto.gameObject.SetActive(false);
        flor.gameObject.SetActive(false);
        timerGO.SetActive(false);

        raiz.rotation = rotOrig;

        p.terra = terra.GetComponent<Renderer>();
        p.terraSeca = Mat("terraSeca", new Color(0.62f, 0.43f, 0.28f));
        p.terraMolhada = Mat("terraMolhada", new Color(0.3f, 0.19f, 0.13f));
        p.broto = broto;
        p.flor = flor;
        p.timer = timer;
        return p;
    }

    public static GameObject CriarModeloFlor(SementeItem sem, Transform florPai)
    {
        if (sem == null || florPai == null) return null;
        string nome = "FlorModelo_" + sem.id;
        var existente = florPai.Find(nome);
        if (existente != null) return existente.gameObject;

        if (sem.prefab != null)
        {
            var mf = Object.Instantiate(sem.prefab, florPai, false);
            mf.name = nome;
            foreach (var c in mf.GetComponentsInChildren<Collider>(true))
                if (Application.isPlaying) Object.Destroy(c); else Object.DestroyImmediate(c);
            NormalizarAltura(mf, 1.45f);
            return mf;
        }

        var proc = new GameObject(nome);
        proc.transform.SetParent(florPai, false);
        Prim(proc.transform, "Caule", PrimitiveType.Cylinder, new Vector3(0, 0.33f, 0), new Vector3(0.07f, 0.33f, 0.07f), Mat("caule", new Color(0.3f, 0.65f, 0.35f)));
        for (int k = 0; k < 6; k++)
        {
            float a = k * 60f * Mathf.Deg2Rad;
            Prim(proc.transform, "Petala" + (k + 1), PrimitiveType.Sphere,
                 new Vector3(Mathf.Cos(a) * 0.2f, 0.75f + Mathf.Sin(a) * 0.2f, 0f),
                 new Vector3(0.18f, 0.18f, 0.1f), Mat("petala", sem.corFlor));
        }
        Prim(proc.transform, "Miolo", PrimitiveType.Sphere, new Vector3(0, 0.75f, -0.05f), new Vector3(0.2f, 0.2f, 0.12f), Mat("miolo", new Color(1f, 0.86f, 0.3f)));
        return proc;
    }

    public static GameObject CriarDecoracao(DecoracaoItem d, Transform pai)
    {
        var root = new GameObject("Decor_" + d.id);
        root.transform.SetParent(pai, false);

        if (d.prefab != null)
        {
            var modelo = Object.Instantiate(d.prefab, root.transform, false);
            modelo.name = d.id;
            foreach (var c in modelo.GetComponentsInChildren<Collider>(true))
                if (Application.isPlaying) Object.Destroy(c); else Object.DestroyImmediate(c);
            NormalizarAltura(modelo, d.escala.y);
            return root;
        }

        PrimitiveType tipo;
        switch (d.forma)
        {
            case FormaVisual.Cubo: tipo = PrimitiveType.Cube; break;
            case FormaVisual.Esfera: tipo = PrimitiveType.Sphere; break;
            default: tipo = PrimitiveType.Cylinder; break;
        }
        Prim(root.transform, d.id, tipo, new Vector3(0, d.escala.y * 0.5f, 0), d.escala, Mat("decor_" + d.id, d.cor));
        return root;
    }

    static void NormalizarAltura(GameObject go, float tamanhoAlvo)
    {
        var b = BoundsDe(go);
        float maior = Mathf.Max(b.size.x, b.size.y, b.size.z);
        if (maior <= 0.001f) return;
        go.transform.localScale *= tamanhoAlvo / maior;
        b = BoundsDe(go);
        var pai = go.transform.parent;
        var px = pai != null ? pai.position.x : 0f;
        var py = pai != null ? pai.position.y : 0f;
        var pz = pai != null ? pai.position.z : 0f;
        go.transform.position += new Vector3(px - b.center.x, py - b.min.y, pz - b.center.z);
    }

    static void NormalizarPorAltura(GameObject go, float alturaAlvo)
    {
        var b = BoundsDe(go);
        if (b.size.y <= 0.001f) return;
        go.transform.localScale *= alturaAlvo / b.size.y;
        b = BoundsDe(go);
        var pai = go.transform.parent;
        var px = pai != null ? pai.position.x : 0f;
        var py = pai != null ? pai.position.y : 0f;
        var pz = pai != null ? pai.position.z : 0f;
        go.transform.position += new Vector3(px - b.center.x, py - b.min.y, pz - b.center.z);
    }

    static Transform EncontrarFilho(Transform pai, string nome)
    {
        foreach (Transform t in pai.GetComponentsInChildren<Transform>(true))
            if (t.name == nome) return t;
        return null;
    }

    static Bounds BoundsDe(GameObject go)
    {
        var b = new Bounds(go.transform.position, Vector3.zero);
        bool tem = false;
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            if (!tem) { b = r.bounds; tem = true; }
            else b.Encapsulate(r.bounds);
        }
        return b;
    }

    public static Vector3 TamanhoDe(ItemLoja item)
    {
        if (item == null) return Vector3.one * 0.5f;
        if (tamanhos.TryGetValue(item.id, out var cached)) return cached;

        var tmp = new GameObject("_Medida_" + item.id);
        tmp.hideFlags = HideFlags.HideAndDontSave;
        if (item is SuporteItem s) MontarSuporte(s, tmp.transform);
        else CriarDecoracao((DecoracaoItem)item, tmp.transform);

        var b = new Bounds(tmp.transform.position, Vector3.zero);
        bool tem = false;
        foreach (var r in tmp.GetComponentsInChildren<Renderer>(false))
        {
            if (!tem) { b = r.bounds; tem = true; }
            else b.Encapsulate(r.bounds);
        }
        Object.DestroyImmediate(tmp);

        Vector3 sz = tem ? b.size : Vector3.one * 0.5f;
        tamanhos[item.id] = sz;
        return sz;
    }

    public static Vector2 MeiaPegada(ItemLoja item)
    {
        var sz = TamanhoDe(item);
        return new Vector2(sz.x * 0.5f + 0.04f, sz.z * 0.5f + 0.04f);
    }

    public static float AlturaSolida(ItemLoja item) => TamanhoDe(item).y;

    public static GameObject CriarGhost(ItemLoja item, Color cor)
    {
        if (item == null) return null;

        GameObject root = new GameObject("Ghost");
        if (item is SuporteItem s)
        {
            var p = MontarSuporte(s, root.transform);
            if (p.timer != null) p.timer.gameObject.SetActive(false);
        }
        else
        {
            CriarDecoracao((DecoracaoItem)item, root.transform);
        }

        TinturarGhost(root, cor);
        return root;
    }

    public static void TinturarGhost(GameObject ghost, Color cor)
    {
        if (ghost == null) return;
        if (ghostMat == null)
        {
            var baseMat = Resources.Load<Material>("GhostMat");
            ghostMat = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Sprites/Default"));
        }
        ghostMat.color = cor;
        foreach (var r in ghost.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterial = ghostMat;
    }
}
