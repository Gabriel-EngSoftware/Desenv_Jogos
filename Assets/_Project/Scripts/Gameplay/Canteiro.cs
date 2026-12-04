using System;
using System.Collections;
using Photon.Pun;
using TMPro;
using UnityEngine;

public enum EstadoCanteiro { Vazio, Plantado, Regado, Pronto }

public class Canteiro : MonoBehaviourPun, IInteragivel
{
    [Header("Suporte")]
    [SerializeField] SuporteItem suporte;
    [SerializeField] bool bloqueado;

    [Header("Visual")]
    [SerializeField] Renderer terra;
    [SerializeField] Material terraSeca, terraMolhada;
    [SerializeField] Transform broto, flor, lacre;
    [SerializeField] TMP_Text timerTexto;
    [SerializeField] ParticleSystem particulas;

    [Header("Sons (opcionais)")]
    [SerializeField] AudioClip somPlantar;
    [SerializeField] AudioClip somRegar;
    [SerializeField] AudioClip somPronto;
    [SerializeField] AudioClip somColher;
    [SerializeField] AudioClip somDestrancar;

    public EstadoCanteiro Estado { get; private set; } = EstadoCanteiro.Vazio;
    public bool Bloqueado => bloqueado;
    public string IdSemente { get; private set; }

    SementeItem semente;
    double horaPronto;
    float tempoTotal = 10f;
    bool avisouPronto;
    bool removido;
    bool temObjetoColocado;
    Vector3 escalaBroto = Vector3.one, escalaFlor = Vector3.one;
    Coroutine pop;
    Camera cam;
    ParticleSystem gotasAgua;

    static Material matGotaCache;
    static MaterialPropertyBlock mpb;
    static readonly int ID_BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int ID_Color = Shader.PropertyToID("_Color");

    public AcaoTipo? AcaoAtual
    {
        get
        {
            if (bloqueado) return AcaoTipo.Comprar;
            switch (Estado)
            {
                case EstadoCanteiro.Vazio: return AcaoTipo.Plantar;
                case EstadoCanteiro.Plantado: return AcaoTipo.Regar;
                case EstadoCanteiro.Pronto: return AcaoTipo.Colher;
                default: return null;
            }
        }
    }

    public string Rotulo
    {
        get
        {
            if (bloqueado)
                return "Comprar " + (suporte != null ? suporte.nome : "suporte") + " ($" + (suporte != null ? suporte.preco : 0) + ")";
            switch (Estado)
            {
                case EstadoCanteiro.Vazio: return RotuloPlantar();
                case EstadoCanteiro.Plantado: return "Regar" + (semente != null ? " " + semente.nome : "");
                case EstadoCanteiro.Regado: return "Crescendo... " + Mathf.CeilToInt(Restante()) + "s";
                default: return "Colher" + (semente != null ? " " + semente.nome : " flor");
            }
        }
    }

    public float RestanteSegundos() => Restante();

    float Restante()
    {
        return Mathf.Max(0f, (float)(horaPronto - PhotonNetwork.Time));
    }

    string RotuloPlantar()
    {
        var sel = HotbarSementes.SementeSelecionada;
        if (sel == null) return "Sem semente selecionada";
        if (!sel.Aceita(TipoDoSuporte()))
            return sel.nome + " precisa de " + FabricaVisual.NomeTipo(sel.vasoRequerido);
        int qtd = Economia.I != null ? Economia.I.QuantasSementes(sel.id) : 0;
        if (qtd <= 0) return "Plantar " + sel.nome + " (sem sementes)";
        return "Plantar " + sel.nome + " (x" + qtd + ")";
    }

    public void Executar()
    {
        var acao = AcaoAtual;
        if (!acao.HasValue) return;

        switch (acao.Value)
        {
            case AcaoTipo.Plantar:
                var sel = HotbarSementes.SementeSelecionada;
                if (sel == null) { HUDManager.I.Toast("Selecione uma semente na hotbar (1-9)!"); SomManager.Tocar(SomTipo.UIErro, 0.55f); return; }
                if (!sel.Aceita(TipoDoSuporte())) { HUDManager.I.Toast(sel.nome + " precisa de " + FabricaVisual.NomeTipo(sel.vasoRequerido) + "!"); SomManager.Tocar(SomTipo.UIErro, 0.55f); return; }
                if (Economia.I.QuantasSementes(sel.id) <= 0) { HUDManager.I.Toast("Sem " + sel.nome + "! Compre na loja."); SomManager.Tocar(SomTipo.UIErro, 0.55f); return; }
                photonView.RPC(nameof(RPC_Pedido), RpcTarget.MasterClient, (int)AcaoTipo.Plantar, sel.id);
                break;

            case AcaoTipo.Comprar:
                if (suporte != null && Economia.I.Dinheiro < suporte.preco)
                {
                    HUDManager.I.Toast("Dinheiro insuficiente para o " + suporte.nome + "!");
                    SomManager.Tocar(SomTipo.UIErro, 0.55f);
                    return;
                }
                photonView.RPC(nameof(RPC_Pedido), RpcTarget.MasterClient, (int)AcaoTipo.Comprar, "");
                break;

            default:
                photonView.RPC(nameof(RPC_Pedido), RpcTarget.MasterClient, (int)acao.Value, IdSemente ?? "");
                break;
        }
    }

    [PunRPC]
    void RPC_Pedido(int acaoInt, string seedId, PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient || removido) return;
        var acao = (AcaoTipo)acaoInt;
        if (!Roles.JogadorPode(info.Sender, acao)) return;

        switch (acao)
        {
            case AcaoTipo.Plantar:
                if (Estado != EstadoCanteiro.Vazio || bloqueado) return;
                var s = CatalogoLoja.I != null ? CatalogoLoja.I.Semente(seedId) : null;
                if (s == null || !s.Aceita(TipoDoSuporte())) return;
                if (!Economia.I.GastarSementeMaster(seedId)) return;
                Transmitir(EstadoCanteiro.Plantado, seedId, 0.0, false, false);
                break;

            case AcaoTipo.Regar:
                if (Estado != EstadoCanteiro.Plantado) return;
                double dur = semente != null ? semente.tempoCrescimento : 10.0;
                Transmitir(EstadoCanteiro.Regado, IdSemente, PhotonNetwork.Time + dur, false, false);
                break;

            case AcaoTipo.Colher:
                if (Estado != EstadoCanteiro.Pronto) return;
                Economia.I.GanharFlorMaster(IdSemente);
                Transmitir(EstadoCanteiro.Vazio, "", 0.0, false, false);
                break;

            case AcaoTipo.Comprar:
                if (!bloqueado || suporte == null) return;
                if (!Economia.I.GastarDinheiroMaster(suporte.preco)) return;
                Transmitir(Estado, IdSemente ?? "", horaPronto, false, false, true);
                break;
        }
    }

    void Transmitir(EstadoCanteiro e, string seedId, double horaFim, bool bloq, bool rem, bool foiDestrancar = false)
    {
        PhotonNetwork.RemoveRPCs(photonView);
        photonView.RPC(nameof(RPC_Estado), RpcTarget.AllBuffered,
            (int)e, seedId ?? "", horaFim, bloq, rem, PhotonNetwork.Time, foiDestrancar);
    }

    [PunRPC]
    void RPC_Estado(int novo, string seedId, double horaFim, bool estaBloq, bool estaRem, double horaEnvio, bool foiDestrancar)
    {
        EstadoCanteiro antigo = Estado;
        Estado = (EstadoCanteiro)novo;
        IdSemente = string.IsNullOrEmpty(seedId) ? null : seedId;
        semente = (IdSemente != null && CatalogoLoja.I != null) ? CatalogoLoja.I.Semente(IdSemente) : null;
        tempoTotal = semente != null ? semente.tempoCrescimento : 10f;
        horaPronto = horaFim;
        bloqueado = estaBloq;
        removido = estaRem;

        if (Estado == EstadoCanteiro.Regado) avisouPronto = false;

        bool recente = Math.Abs(PhotonNetwork.Time - horaEnvio) < 2.0;

        if (removido)
        {
            if (recente) SomManager.Tocar(SomTipo.Pegar, 0.65f);
            gameObject.SetActive(false);
            return;
        }

        AtualizarVisual(recente && !foiDestrancar);

        if (!recente) return;
        if (foiDestrancar) SomManager.TocarClipe(somDestrancar, SomTipo.Destrancar, 0.78f);
        else TocarSomDoEstado(antigo);
    }

    void TocarSomDoEstado(EstadoCanteiro antigo)
    {
        if (Estado == EstadoCanteiro.Plantado)
            SomManager.TocarClipe(somPlantar, SomTipo.Plantar, 0.72f);
        else if (Estado == EstadoCanteiro.Regado)
            SomManager.TocarClipe(somRegar, SomTipo.Regar, 0.62f);
        else if (Estado == EstadoCanteiro.Pronto)
            SomManager.TocarClipe(somPronto, SomTipo.Pronto, 0.72f);
        else if (Estado == EstadoCanteiro.Vazio && antigo == EstadoCanteiro.Pronto)
            SomManager.TocarClipe(somColher, SomTipo.Colher, 0.75f);
    }

    public void ForcarProntoMaster()
    {
        if (!PhotonNetwork.IsMasterClient || Estado != EstadoCanteiro.Regado) return;
        avisouPronto = true;
        Transmitir(EstadoCanteiro.Pronto, IdSemente, 0.0, bloqueado, false);
    }

    public bool PodeRemover()
    {
        return !temObjetoColocado && !removido && !bloqueado && Estado == EstadoCanteiro.Vazio;
    }

    public void PedirRemover()
    {
        if (!PodeRemover()) return;
        photonView.RPC(nameof(RPC_PedidoRemoverCanteiro), RpcTarget.MasterClient);
    }

    string IdSuporte()
    {
        if (suporte != null) return suporte.id;
        if (CatalogoLoja.I != null && CatalogoLoja.I.suportes != null)
            foreach (var s in CatalogoLoja.I.suportes)
                if (s != null && s.tipo == TipoSuporte.VasoPequeno) return s.id;
        return "vasoP";
    }

    [PunRPC]
    void RPC_PedidoRemoverCanteiro(PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient || !PodeRemover()) return;
        if (!Roles.JogadorPode(info.Sender, AcaoTipo.Colocar)) return;
        if (Economia.I == null || !Economia.I.GanharEstoqueMaster(IdSuporte())) return;
        Transmitir(Estado, "", 0.0, false, true);
    }

    void Awake()
    {
        temObjetoColocado = GetComponent<ObjetoColocado>() != null;
        if (broto != null) escalaBroto = broto.localScale;
        if (flor != null) escalaFlor = flor.localScale;
        if (lacre != null) lacre.gameObject.SetActive(bloqueado);
        AtualizarVisual(false);
    }

    public void Preencher(SuporteItem s, Renderer terraR, Material seca, Material molhada,
                          Transform brotoT, Transform florT, TMP_Text timer, Transform lacreT,
                          ParticleSystem ps)
    {
        suporte = s;
        terra = terraR; terraSeca = seca; terraMolhada = molhada;
        broto = brotoT; flor = florT; timerTexto = timer; lacre = lacreT; particulas = ps;
        if (broto != null) escalaBroto = broto.localScale;
        if (flor != null) escalaFlor = flor.localScale;
        if (lacre != null) lacre.gameObject.SetActive(bloqueado);
        AtualizarVisual(false);
    }

    TipoSuporte TipoDoSuporte()
    {
        return suporte != null ? suporte.tipo : TipoSuporte.VasoPequeno;
    }

    static void Tinturar(Transform raiz, string prefixo, Color cor)
    {
        if (raiz == null) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();

        foreach (var r in raiz.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.name.StartsWith(prefixo)) continue;
            var mat = r.sharedMaterial;
            r.GetPropertyBlock(mpb);
            if (mat != null && mat.HasProperty(ID_BaseColor)) mpb.SetColor(ID_BaseColor, cor);
            else mpb.SetColor(ID_Color, cor);
            r.SetPropertyBlock(mpb);
        }
    }

    void SelecionarModeloFlor()
    {
        if (flor == null) return;
        string alvo = "FlorModelo_" + (IdSemente ?? "");
        bool achou = false;
        foreach (Transform f in flor)
        {
            if (!f.name.StartsWith("FlorModelo_")) continue;
            bool ehAlvo = f.name == alvo;
            f.gameObject.SetActive(ehAlvo);
            if (ehAlvo) achou = true;
        }
        if (!achou && semente != null)
        {
            var criado = FabricaVisual.CriarModeloFlor(semente, flor);
            if (criado != null) criado.SetActive(true);
        }
    }

    void EmitirGotas()
    {
        if (gotasAgua == null)
        {
            var go = new GameObject("GotasAgua");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = terra != null ? terra.transform.localPosition + Vector3.up * 0.25f : new Vector3(0f, 0.55f, 0f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            gotasAgua = go.AddComponent<ParticleSystem>();
            var main = gotasAgua.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.40f, 0.62f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
            main.startColor = new Color(0.42f, 0.80f, 1f, 0.92f);
            main.gravityModifier = 1.9f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var em = gotasAgua.emission;
            em.enabled = false;

            var shape = gotasAgua.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = 0.22f;

            var pr = go.GetComponent<ParticleSystemRenderer>();
            if (matGotaCache == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                matGotaCache = new Material(sh);
            }
            pr.sharedMaterial = matGotaCache;
        }

        gotasAgua.Emit(16);
    }

    void AtualizarVisual(bool animar)
    {
        if (pop != null) { StopCoroutine(pop); pop = null; }

        bool temBroto = Estado == EstadoCanteiro.Plantado || Estado == EstadoCanteiro.Regado;

        if (terra != null)
            terra.sharedMaterial = (Estado == EstadoCanteiro.Vazio || Estado == EstadoCanteiro.Plantado) ? terraSeca : terraMolhada;

        if (broto != null)
        {
            broto.gameObject.SetActive(temBroto);
            if (temBroto)
            {
                if (semente != null) Tinturar(broto, "Folha", semente.corBroto);
                broto.localScale = escalaBroto * 0.7f;
                if (animar && Estado == EstadoCanteiro.Plantado)
                    pop = StartCoroutine(RodarPop(broto, escalaBroto * 0.7f));
            }
        }

        if (flor != null)
        {
            bool pronto = Estado == EstadoCanteiro.Pronto;
            flor.gameObject.SetActive(pronto);
            if (pronto)
            {
                SelecionarModeloFlor();
                if (semente != null) Tinturar(flor, "Petala", semente.corFlor);
                flor.localScale = escalaFlor;
                if (animar) pop = StartCoroutine(RodarPop(flor, escalaFlor));
            }
        }

        if (lacre != null) lacre.gameObject.SetActive(bloqueado);
        if (timerTexto != null) timerTexto.gameObject.SetActive(Estado == EstadoCanteiro.Regado);

        if (animar)
        {
            if (Estado == EstadoCanteiro.Regado) EmitirGotas();
            else if (particulas != null) particulas.Play();
        }
    }

    IEnumerator RodarPop(Transform t, Vector3 alvo)
    {
        yield return Fofura.Pop(t, alvo, 0.55f);
        pop = null;
    }

    void Update()
    {
        if (Estado == EstadoCanteiro.Regado)
        {
            float rest = Restante();
            float prog = 1f - Mathf.Clamp01(rest / Mathf.Max(0.1f, tempoTotal));

            if (pop == null && broto != null)
                broto.localScale = Vector3.Lerp(escalaBroto * 0.7f, escalaBroto * 1.5f, prog);

            if (timerTexto != null)
            {
                int seg = Mathf.CeilToInt(rest);
                string txt = seg + "s";
                if (timerTexto.text != txt) timerTexto.text = txt;
            }

            if (rest <= 0f && !avisouPronto && PhotonNetwork.IsMasterClient)
            {
                avisouPronto = true;
                Transmitir(EstadoCanteiro.Pronto, IdSemente, 0.0, bloqueado, false);
            }
        }
        else if (Estado == EstadoCanteiro.Pronto && flor != null)
        {
            flor.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2f) * 6f);
        }
    }

    void LateUpdate()
    {
        if (timerTexto != null && timerTexto.gameObject.activeSelf)
        {
            if (cam == null) cam = Camera.main;
            if (cam != null) timerTexto.transform.rotation = cam.transform.rotation;
        }
    }
}
