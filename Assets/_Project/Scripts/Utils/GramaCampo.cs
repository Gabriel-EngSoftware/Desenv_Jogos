using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GramaCampo : MonoBehaviour
{
    [Header("Area da Grama")]
    public Vector2 areaCentro = new Vector2(0f, 0.5f);
    public Vector2 areaTamanho = new Vector2(17.0f, 12.4f);

    [Header("Densidade (laminas triangulares opacas)")]
    [Range(0.20f, 0.80f)] public float espacamento = 0.34f;
    [Range(2, 10)]        public int laminas = 6;
    [Range(0.10f, 1.00f)] public float cobertura = 0.92f;

    [Header("Tamanho das Laminas")]
    [Range(0.12f, 0.50f)] public float altura = 0.28f;
    [Range(0.08f, 0.40f)] public float larguraLamina = 0.20f;
    [Range(0f, 0.60f)]    public float inclinacao = 0.30f;

    [Header("Referencias de Cena")]
    [SerializeField] Renderer chao;
    [SerializeField] Transform detalhesInternos;

    [HideInInspector] [SerializeField] float bakedEsp, bakedCob, bakedAlt, bakedLarg, bakedIncl;
    [HideInInspector] [SerializeField] int bakedLam, bakedVersao;
    [HideInInspector] [SerializeField] Vector2 bakedCentro, bakedTamanho;

    const int Versao = 2;
    const int MaxVertsPorChunk = 54000;

    static readonly int ID_Jogadores = Shader.PropertyToID("_GramaJogadores");
    static readonly int ID_Qtd = Shader.PropertyToID("_GramaQtd");
    static readonly int ID_Obstaculos = Shader.PropertyToID("_GramaObstaculos");
    static readonly int ID_ObsQtd = Shader.PropertyToID("_GramaObsQtd");

    static readonly List<PlayerController> jogadores = new List<PlayerController>(4);
    static readonly List<Vector4> obsLista = new List<Vector4>(24);
    static readonly Vector4[] obsArray = new Vector4[24];
    static bool obsSujos = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetarEstaticos()
    {
        jogadores.Clear();
        obsLista.Clear();
        obsSujos = true;
    }

    public static void RegistrarJogador(PlayerController p)
    {
        if (p != null && !jogadores.Contains(p)) jogadores.Add(p);
    }

    public static void RemoverJogador(PlayerController p)
    {
        jogadores.Remove(p);
    }

    public static void RegistrarObstaculo(Vector3 pos, float raio)
    {
        float r2 = raio * raio;
        for (int i = 0; i < obsLista.Count; i++)
        {
            if ((new Vector2(obsLista[i].x - pos.x, obsLista[i].z - pos.z)).sqrMagnitude < 0.04f)
                return;
        }
        if (obsLista.Count < 24)
        {
            obsLista.Add(new Vector4(pos.x, pos.y, pos.z, r2));
            obsSujos = true;
        }
    }

    public static void RemoverObstaculo(Vector3 pos)
    {
        for (int i = obsLista.Count - 1; i >= 0; i--)
        {
            if ((new Vector2(obsLista[i].x - pos.x, obsLista[i].z - pos.z)).sqrMagnitude < 0.09f)
            {
                obsLista.RemoveAt(i);
                obsSujos = true;
            }
        }
    }

    void ColetarRecortesCena(List<Vector3> circulos)
    {
        Transform detalhes = detalhesInternos;
        if (detalhes == null)
        {
            var go = GameObject.Find("Ambiente/FinalMapDecor/DetalhesInternos");
            if (go != null) detalhes = go.transform;
        }
        if (detalhes == null) return;

        foreach (Transform t in detalhes)
        {
            if (!t.gameObject.activeInHierarchy || !t.name.StartsWith("Stone_Slab")) continue;
            if (TentarBoundsRenderers(t.gameObject, out var b))
            {
                float r = Mathf.Max(0.45f, Mathf.Max(b.extents.x, b.extents.z) + 0.08f);
                circulos.Add(new Vector3(b.center.x, b.center.z, r * r));
            }
            else
            {
                circulos.Add(new Vector3(t.position.x, t.position.z, 0.56f * 0.56f));
            }
        }
    }

    static bool TentarBoundsRenderers(GameObject go, out Bounds bounds)
    {
        bounds = default;
        bool tem = false;
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(false))
        {
            if (r.GetComponent<TMPro.TMP_Text>() != null) continue;
            if (!tem) { bounds = r.bounds; tem = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return tem;
    }

    readonly Vector4[] posicoes = new Vector4[4];
    readonly Vector4[] ultimasPos = new Vector4[4];
    readonly List<Mesh> meshesCriados = new List<Mesh>();
    int ultimaQtd = -1;

    void Awake()
    {
        obsSujos = true;
        bool precisaRegerar = transform.childCount == 0
            || bakedVersao != Versao
            || !Mathf.Approximately(bakedEsp, espacamento)
            || bakedLam != laminas
            || !Mathf.Approximately(bakedCob, cobertura)
            || !Mathf.Approximately(bakedAlt, altura)
            || !Mathf.Approximately(bakedLarg, larguraLamina)
            || !Mathf.Approximately(bakedIncl, inclinacao)
            || bakedCentro != areaCentro
            || bakedTamanho != areaTamanho;

        if (precisaRegerar)
            AtualizarGrama();
    }

    void OnValidate()
    {
        areaTamanho.x = Mathf.Max(0.5f, areaTamanho.x);
        areaTamanho.y = Mathf.Max(0.5f, areaTamanho.y);
        if (Application.isPlaying && meshesCriados.Count > 0)
            AtualizarGrama();
    }

    void OnDestroy()
    {
        LimparMeshes();
    }

    void LimparMeshes()
    {
        foreach (var m in meshesCriados)
            if (m != null) Destroy(m);
        meshesCriados.Clear();
    }

    [ContextMenu("Atualizar Grama")]
    public void AtualizarGrama()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            var ch = transform.GetChild(i).gameObject;
            if (Application.isPlaying) Destroy(ch);
            else DestroyImmediate(ch);
        }
        if (Application.isPlaying) LimparMeshes();

        var mfPai = GetComponent<MeshFilter>();
        if (mfPai != null) mfPai.sharedMesh = null;

        var mrPai = GetComponent<MeshRenderer>();
        Material mat = mrPai != null ? mrPai.sharedMaterial : null;

        float baseY = -0.16f;
        Renderer chaoRef = chao;
        if (chaoRef == null)
        {
            var go = GameObject.Find("Ambiente/Chao");
            if (go != null) chaoRef = go.GetComponent<Renderer>();
        }
        if (chaoRef != null) baseY = chaoRef.bounds.max.y - 0.02f;

        var verts = new List<Vector3>(MaxVertsPorChunk);
        var norms = new List<Vector3>(MaxVertsPorChunk);
        var uvs = new List<Vector2>(MaxVertsPorChunk);
        var cols = new List<Color32>(MaxVertsPorChunk);
        var tris = new List<int>(MaxVertsPorChunk);

        var circulos = new List<Vector3>();
        ColetarRecortesCena(circulos);

        var rng = new System.Random(42);
        float corte = 1f - cobertura;
        int chunkIdx = 0;

        float minX = areaCentro.x - areaTamanho.x * 0.5f;
        float maxX = areaCentro.x + areaTamanho.x * 0.5f;
        float minZ = areaCentro.y - areaTamanho.y * 0.5f;
        float maxZ = areaCentro.y + areaTamanho.y * 0.5f;
        int nLam = Mathf.Max(1, laminas);

        for (float z = minZ; z <= maxZ; z += espacamento)
        for (float x = minX; x <= maxX; x += espacamento)
        {
            float px = x + ((float)rng.NextDouble() - 0.5f) * espacamento * 0.85f;
            float pz = z + ((float)rng.NextDouble() - 0.5f) * espacamento * 0.85f;

            if (cobertura < 0.99f && Mathf.PerlinNoise(px * 0.36f + 11.3f, pz * 0.36f + 5.7f) < corte)
                continue;

            bool bloqueado = false;
            for (int k = 0; k < circulos.Count; k++)
            {
                float dx = px - circulos[k].x, dz = pz - circulos[k].y;
                if (dx * dx + dz * dz < circulos[k].z) { bloqueado = true; break; }
            }
            if (bloqueado) continue;

            float tom = (float)rng.NextDouble();
            Color32 cor = new Color32((byte)(tom * 255f), 255, 255, 255);

            for (int c = 0; c < nLam; c++)
            {
                if (verts.Count + 3 > MaxVertsPorChunk)
                {
                    CriarChunk(chunkIdx++, verts, norms, uvs, cols, tris, mat);
                    verts.Clear(); norms.Clear(); uvs.Clear(); cols.Clear(); tris.Clear();
                }

                float aPos = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float off = 0.03f + (float)rng.NextDouble() * 0.15f;
                Vector3 baseP = new Vector3(px + Mathf.Cos(aPos) * off, baseY, pz + Mathf.Sin(aPos) * off);
                Vector3 fora = new Vector3(Mathf.Cos(aPos), 0f, Mathf.Sin(aPos));

                float aFace = (float)(rng.NextDouble() * Mathf.PI);
                float meiaL = larguraLamina * 0.5f * (0.8f + 0.4f * (float)rng.NextDouble());
                Vector3 right = new Vector3(Mathf.Cos(aFace), 0f, Mathf.Sin(aFace)) * meiaL;

                float bh = altura * (0.78f + 0.44f * (float)rng.NextDouble());
                Vector3 tip = baseP + Vector3.up * bh + fora * (bh * inclinacao * (float)rng.NextDouble());
                Vector3 nrm = (Vector3.up * 0.75f + fora * 0.25f).normalized;

                int vi = verts.Count;
                verts.Add(baseP - right); norms.Add(nrm); uvs.Add(new Vector2(0f, 0f));   cols.Add(cor);
                verts.Add(baseP + right); norms.Add(nrm); uvs.Add(new Vector2(1f, 0f));   cols.Add(cor);
                verts.Add(tip);           norms.Add(nrm); uvs.Add(new Vector2(0.5f, 1f)); cols.Add(cor);
                tris.Add(vi); tris.Add(vi + 2); tris.Add(vi + 1);
            }
        }

        if (verts.Count > 0)
            CriarChunk(chunkIdx, verts, norms, uvs, cols, tris, mat);

        bakedVersao = Versao;
        bakedEsp = espacamento;
        bakedLam = laminas;
        bakedCob = cobertura;
        bakedAlt = altura;
        bakedLarg = larguraLamina;
        bakedIncl = inclinacao;
        bakedCentro = areaCentro;
        bakedTamanho = areaTamanho;
    }

    void CriarChunk(int idx, List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<Color32> cols, List<int> tris, Material mat)
    {
        var m = new Mesh { name = "GramaChunk_" + idx, indexFormat = IndexFormat.UInt16 };
        m.SetVertices(verts);
        m.SetNormals(norms);
        m.SetUVs(0, uvs);
        m.SetColors(cols);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        var b = m.bounds;
        b.Expand(new Vector3(0.6f, 0.6f, 0.6f));
        m.bounds = b;

        if (Application.isPlaying) meshesCriados.Add(m);

        var go = new GameObject("_GramaChunk_" + idx, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = m;
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    void Update()
    {
        if (obsSujos)
        {
            obsSujos = false;
            int nObs = Mathf.Min(obsLista.Count, 24);
            for (int i = 0; i < nObs; i++) obsArray[i] = obsLista[i];
            Shader.SetGlobalVectorArray(ID_Obstaculos, obsArray);
            Shader.SetGlobalInt(ID_ObsQtd, nObs);
        }

        int qtd = 0;
        bool mudou = false;
        for (int i = jogadores.Count - 1; i >= 0; i--)
        {
            var p = jogadores[i];
            if (p == null) { jogadores.RemoveAt(i); continue; }
            if (!p.gameObject.activeInHierarchy || qtd >= 4) continue;
            Vector3 v = p.transform.position;
            Vector4 novo = new Vector4(v.x, v.y, v.z, 1f);
            if ((novo - ultimasPos[qtd]).sqrMagnitude > 0.0001f) mudou = true;
            posicoes[qtd++] = novo;
        }

        if (mudou || qtd != ultimaQtd)
        {
            ultimaQtd = qtd;
            for (int i = 0; i < qtd; i++) ultimasPos[i] = posicoes[i];
            Shader.SetGlobalVectorArray(ID_Jogadores, posicoes);
            Shader.SetGlobalInt(ID_Qtd, qtd);
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.45f, 0.95f, 0.35f, 0.9f);
        float y = chao != null ? chao.bounds.max.y + 0.05f : 0.05f;
        Gizmos.DrawWireCube(new Vector3(areaCentro.x, y, areaCentro.y), new Vector3(areaTamanho.x, 0.1f, areaTamanho.y));
    }
}
