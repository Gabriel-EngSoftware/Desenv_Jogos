using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviourPun
{
    [SerializeField] float raio = 1.8f;
    [SerializeField] AudioClip somErro;

    readonly Collider[] buffer = new Collider[16];
    readonly Dictionary<Collider, IInteragivel> cacheCol = new Dictionary<Collider, IInteragivel>(32);

    IInteragivel ultimoAlvo;
    Component ultimoComp;
    ObjetoColocado ultimoColocado;
    Canteiro ultimoCanteiro;
    AcaoTipo? ultimaAcao;
    bool ultimoPode;
    bool ultimoPodeRemover;
    int ultimaEcoVersao = -1;
    int ultimoSegundoRegado = -1;
    SementeItem ultimaSemente;
    string ultimoPrompt;
    Color ultimaCor;

    void Update()
    {
        if (!photonView.IsMine) return;
        if (HUDManager.I == null || RoleManager.I == null) return;
        if (EstadoUI.Bloqueado)
        {
            LimparPrompt();
            return;
        }

        IInteragivel alvo = Procurar();
        if (alvo == null)
        {
            LimparPrompt();
            return;
        }

        if (!ReferenceEquals(alvo, ultimoAlvo))
        {
            ultimoAlvo = alvo;
            ultimoComp = alvo as Component;
            ultimoColocado = ultimoComp != null ? ultimoComp.GetComponent<ObjetoColocado>() : null;
            ultimoCanteiro = ultimoComp != null ? ultimoComp.GetComponent<Canteiro>() : null;
            ultimoPrompt = null;
        }

        Papel papel = RoleManager.I.MeuPapel;
        AcaoTipo? acao = alvo.AcaoAtual;
        bool pode = acao.HasValue && Roles.Pode(papel, acao.Value);
        bool podeRemover = (ultimoColocado != null && ultimoColocado.PodeRemover())
                        || (ultimoColocado == null && ultimoCanteiro != null && ultimoCanteiro.PodeRemover());

        if (ControlesTouch.I != null) ControlesTouch.I.AtualizarInteracao(acao, pode, podeRemover);
        if (podeRemover && ApertouRemover())
        {
            if (ultimoColocado != null) ultimoColocado.PedirRemover();
            else ultimoCanteiro.PedirRemover();
            return;
        }

        int ecoVersao = Economia.I != null ? Economia.I.VersaoMudanca : 0;
        SementeItem semSel = HotbarSementes.SementeSelecionada;
        int segRegado = (ultimoCanteiro != null && ultimoCanteiro.Estado == EstadoCanteiro.Regado)
            ? Mathf.CeilToInt(ultimoCanteiro.RestanteSegundos()) : -1;

        if (ultimoPrompt == null
            || acao != ultimaAcao
            || pode != ultimoPode
            || podeRemover != ultimoPodeRemover
            || ecoVersao != ultimaEcoVersao
            || segRegado != ultimoSegundoRegado
            || !ReferenceEquals(semSel, ultimaSemente))
        {
            ultimaAcao = acao;
            ultimoPode = pode;
            ultimoPodeRemover = podeRemover;
            ultimaEcoVersao = ecoVersao;
            ultimoSegundoRegado = segRegado;
            ultimaSemente = semSel;

            string dica = podeRemover && acao != AcaoTipo.Colocar ? "\n[R] Pegar de volta" : "";
            if (!acao.HasValue)
            {
                ultimoPrompt = alvo.Rotulo + dica;
                ultimaCor = new Color(1f, 1f, 1f, 0.6f);
            }
            else if (pode)
            {
                ultimoPrompt = "[E] " + alvo.Rotulo + dica;
                ultimaCor = Color.white;
            }
            else
            {
                ultimoPrompt = "[E] " + alvo.Rotulo + " (nao e seu papel)" + dica;
                ultimaCor = new Color(1f, 0.45f, 0.45f);
            }
        }

        HUDManager.I.MostrarPrompt(ultimoPrompt, ultimaCor);

        if (!acao.HasValue || !ApertouInteragir() || PlayerController.EstaTravado) return;

        if (!pode)
        {
            HUDManager.I.Toast("Voce nao pode " + acao.Value.ToString().ToLower() + " - nao e o seu papel!");
            SomManager.TocarClipe(somErro, SomTipo.UIErro, 0.60f);
            return;
        }

        alvo.Executar();
        ultimoPrompt = null;

        var pc = GetComponent<PlayerController>();
        if (pc != null)
        {
            PlayerController.TravarMovimento(0.28f);
            if (ultimoComp != null) pc.OlharPara(ultimoComp.transform.position, 0.22f);
            pc.DarSaltoInteracao();
        }

        var anim = GetComponentInChildren<Animator>();
        if (anim != null && anim.runtimeAnimatorController != null && acao.HasValue)
        {
            switch (acao.Value)
            {
                case AcaoTipo.Plantar: DispararTrigger(anim, "Plantar", "Plant"); break;
                case AcaoTipo.Regar:   DispararTrigger(anim, "Regar", "Water"); break;
                case AcaoTipo.Colher:  DispararTrigger(anim, "Colher", "Harvest"); break;
                default:               DispararTrigger(anim, "Interagir", "Interact"); break;
            }
        }
    }

    void LimparPrompt()
    {
        ultimoAlvo = null;
        ultimoComp = null;
        ultimoColocado = null;
        ultimoCanteiro = null;
        ultimoPrompt = null;
        HUDManager.I.EsconderPrompt();
        if (ControlesTouch.I != null) ControlesTouch.I.LimparInteracao();
    }

    static void DispararTrigger(Animator anim, string trig1, string trig2)
    {
        if (anim == null) return;
        foreach (var p in anim.parameters)
        {
            if (p.type == AnimatorControllerParameterType.Trigger && (p.name == trig1 || p.name == trig2))
            {
                anim.SetTrigger(p.name);
                return;
            }
        }
    }

    static bool ApertouRemover()
    {
        if (ControlesTouch.RemoverPressionado()) return true;
        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame) return true;
        var pad = Gamepad.current;
        return pad != null && pad.buttonEast.wasPressedThisFrame;
    }

    static bool ApertouInteragir()
    {
        if (ControlesTouch.InteragirPressionado()) return true;
        var kb = Keyboard.current;
        if (kb != null && kb.eKey.wasPressedThisFrame) return true;
        var pad = Gamepad.current;
        return pad != null && pad.buttonSouth.wasPressedThisFrame;
    }

    IInteragivel Procurar()
    {
        int n = Physics.OverlapSphereNonAlloc(transform.position, raio, buffer, ~0, QueryTriggerInteraction.Collide);
        IInteragivel melhor = null;
        float menor = float.MaxValue;

        for (int i = 0; i < n; i++)
        {
            var col = buffer[i];
            if (col == null) continue;

            if (!cacheCol.TryGetValue(col, out var it))
            {
                it = col.GetComponentInParent<IInteragivel>();
                if (cacheCol.Count > 128) cacheCol.Clear();
                cacheCol[col] = it;
            }

            var comp = it as Component;
            if (comp == null) continue;
            float d = (comp.transform.position - transform.position).sqrMagnitude;
            if (d < menor) { menor = d; melhor = it; }
        }
        return melhor;
    }
}
