using Photon.Pun;
using UnityEngine;

public class ObjetoColocado : MonoBehaviourPun, IInteragivel
{
    SuporteItem suporte;
    Canteiro canteiro;
    string idAtual;

    bool Montado => suporte != null || idAtual != null;

    public bool PodeRemover()
    {
        return canteiro == null || canteiro.Estado == EstadoCanteiro.Vazio;
    }

    public void PedirRemover()
    {
        SomManager.Tocar(SomTipo.Pegar, 0.68f);
        photonView.RPC(nameof(RPC_PedidoRemover), RpcTarget.MasterClient);
    }

    public AcaoTipo? AcaoAtual
    {
        get
        {
            if (!Montado) return null;
            if (suporte != null) return canteiro != null ? canteiro.AcaoAtual : null;
            return PodeRemover() ? AcaoTipo.Colocar : (AcaoTipo?)null;
        }
    }

    public string Rotulo
    {
        get
        {
            if (suporte != null) return canteiro != null ? canteiro.Rotulo : "...";
            var it = CatalogoLoja.I != null ? CatalogoLoja.I.Posicionavel(idAtual) : null;
            return "Pegar " + (it != null ? it.nome : "item") + " de volta";
        }
    }

    public void Executar()
    {
        if (!Montado) return;
        if (suporte != null)
        {
            if (canteiro != null) canteiro.Executar();
            return;
        }
        PedirRemover();
    }

    void Start()
    {
        canteiro = GetComponent<Canteiro>();

        var dados = photonView.InstantiationData;
        idAtual = (dados != null && dados.Length > 0) ? dados[0] as string : null;
        var item = (idAtual != null && CatalogoLoja.I != null) ? CatalogoLoja.I.Posicionavel(idAtual) : null;
        if (item == null)
        {
            Debug.LogWarning("[ObjetoColocado] id invalido na InstantiationData: " + idAtual, this);
            return;
        }

        gameObject.name = "Colocado_" + item.id;

        if (item is SuporteItem s)
        {
            suporte = s;
            var p = FabricaVisual.MontarSuporte(s, transform);
            if (canteiro != null)
                canteiro.Preencher(s, p.terra, p.terraSeca, p.terraMolhada, p.broto, p.flor, p.timer, null, null);
        }
        else
        {
            FabricaVisual.CriarDecoracao((DecoracaoItem)item, transform);
        }

        AjustarColisores(item);
    }

    void AjustarColisores(ItemLoja item)
    {
        var colisores = GetComponents<BoxCollider>();
        if (colisores.Length < 2) return;

        var meia = FabricaVisual.MeiaPegada(item);
        float altura = FabricaVisual.AlturaSolida(item);

        var solido = colisores[0];
        solido.isTrigger = false;
        solido.size = new Vector3(meia.x * 2f, altura, meia.y * 2f);
        solido.center = new Vector3(0f, altura * 0.5f, 0f);

        var trigger = colisores[1];
        trigger.isTrigger = true;
        trigger.size = new Vector3(meia.x * 2f + 0.8f, Mathf.Max(1.4f, altura + 0.6f), meia.y * 2f + 0.8f);
        trigger.center = new Vector3(0f, (altura + 0.6f) * 0.5f, 0f);
        GramaCampo.RegistrarObstaculo(transform.position, Mathf.Max(meia.x, meia.y));
    }

    void OnDestroy()
    {
        if (idAtual != null) GramaCampo.RemoverObstaculo(transform.position);
    }

    [PunRPC]
    void RPC_PedidoRemover(PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient || !PodeRemover()) return;
        if (!Roles.JogadorPode(info.Sender, AcaoTipo.Colocar)) return;
        var item = CatalogoLoja.I != null ? CatalogoLoja.I.Posicionavel(idAtual) : null;
        if (item == null) return;
        if (!Economia.I.GanharEstoqueMaster(item.id)) return;
        PhotonNetwork.Destroy(photonView);
    }
}
