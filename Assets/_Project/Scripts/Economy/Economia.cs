using System;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public enum EconomiaOp { ComprarSemente, Desbloquear, ComprarPosicionavel, Vender }
public enum TrapacaOp { Dinheiro100 = 90, Dinheiro1000 = 91, DesbloquearTudo = 92, Sementes5 = 93, Flores3 = 94, ForcarPronto = 95 }

public class Economia : MonoBehaviourPunCallbacks
{
    public static Economia I { get; private set; }
    public static event Action OnMudou;
    public static event Action<int> OnVendaConfirmada;
    public static event Action<string, int> OnPedidoConcluido;

    public const int DinheiroInicial = 20;
    const string KD = "Dinheiro";

    readonly EstoqueEstufa estoque = new EstoqueEstufa();
    readonly PedidosEstufa pedidos = new PedidosEstufa();

    bool espelhoPronto;
    int dinheiroMaster;

    public int VersaoMudanca { get; private set; }
    bool UsarEspelho => PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient && espelhoPronto;

    public int Dinheiro => UsarEspelho ? dinheiroMaster : LerInt(KD);
    public string PedidoFlorId => UsarEspelho ? pedidos.FlorId : LerStr(PedidosEstufa.KPedFlor);
    public int PedidoMeta => UsarEspelho ? pedidos.Meta : LerInt(PedidosEstufa.KPedMeta);
    public int PedidoProgresso => UsarEspelho ? pedidos.Progresso : LerInt(PedidosEstufa.KPedProg);
    public int PedidoBonus => UsarEspelho ? pedidos.Bonus : LerInt(PedidosEstufa.KPedBonus);
    public int PedidoNumero => UsarEspelho ? pedidos.Numero : LerInt(PedidosEstufa.KPedNum);

    void Awake() { I = this; }
    void Start() { GarantirInicial(); }

    public override void OnJoinedRoom()
    {
        espelhoPronto = false;
        GarantirInicial();
        Notificar();
    }

    public override void OnMasterClientSwitched(Player novoMaster)
    {
        espelhoPronto = false;
        GarantirInicial();
    }

    int LerInt(string chave)
    {
        if (!PhotonNetwork.InRoom) return 0;
        return PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(chave)
            ? (int)PhotonNetwork.CurrentRoom.CustomProperties[chave] : 0;
    }

    string LerStr(string chave)
    {
        if (!PhotonNetwork.InRoom) return "";
        return PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(chave, out var v) && v is string s ? s : "";
    }

    public int QuantasSementes(string id) => estoque.QtdSemente(id, UsarEspelho);
    public int QuantasFlores(string id)   => estoque.QtdFlor(id, UsarEspelho);
    public int QuantasEstoque(string id)  => estoque.QtdEstoque(id, UsarEspelho);
    public string[] Desbloqueados()       => estoque.ArrayDesbloqueados(UsarEspelho);
    public bool EstaDesbloqueado(string id) => estoque.EstaDesbloqueado(id, UsarEspelho);
    public string ResumoEstoque()         => estoque.Resumo(UsarEspelho);

    public ItemLoja PrimeiroEstoque()
    {
        if (CatalogoLoja.I == null) return null;
        if (CatalogoLoja.I.suportes != null)
            foreach (var s in CatalogoLoja.I.suportes)
                if (s != null && QuantasEstoque(s.id) > 0) return s;
        if (CatalogoLoja.I.decoracoes != null)
            foreach (var d in CatalogoLoja.I.decoracoes)
                if (d != null && QuantasEstoque(d.id) > 0) return d;
        return null;
    }

    public SementeItem PrimeiraFlor()
    {
        if (CatalogoLoja.I == null || CatalogoLoja.I.sementes == null) return null;
        string ped = PedidoFlorId;
        if (!string.IsNullOrEmpty(ped))
        {
            var sPed = CatalogoLoja.I.Semente(ped);
            if (sPed != null && QuantasFlores(sPed.id) > 0) return sPed;
        }
        foreach (var s in CatalogoLoja.I.sementes)
            if (s != null && QuantasFlores(s.id) > 0) return s;
        return null;
    }

    public int TotalSementes()
    {
        int t = 0;
        if (CatalogoLoja.I != null && CatalogoLoja.I.sementes != null)
            foreach (var s in CatalogoLoja.I.sementes) if (s != null) t += QuantasSementes(s.id);
        return t;
    }

    public int TotalFlores()
    {
        int t = 0;
        if (CatalogoLoja.I != null && CatalogoLoja.I.sementes != null)
            foreach (var s in CatalogoLoja.I.sementes) if (s != null) t += QuantasFlores(s.id);
        return t;
    }

    void GarantirInicial()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient || espelhoPronto) return;

        if (!PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(KD))
        {
            dinheiroMaster = DinheiroInicial;
            estoque.InicializarPadrao();
            pedidos.Numero = 1;
            pedidos.GerarProximo("");
            espelhoPronto = true;
            PublicarTudo();
            return;
        }

        dinheiroMaster = LerInt(KD);
        estoque.CarregarDaSala();
        pedidos.FlorId = LerStr(PedidosEstufa.KPedFlor);
        pedidos.Meta = LerInt(PedidosEstufa.KPedMeta);
        pedidos.Progresso = LerInt(PedidosEstufa.KPedProg);
        pedidos.Bonus = LerInt(PedidosEstufa.KPedBonus);
        pedidos.Numero = Mathf.Max(1, LerInt(PedidosEstufa.KPedNum));
        espelhoPronto = true;

        if (string.IsNullOrEmpty(pedidos.FlorId) || pedidos.Meta <= 0)
        {
            pedidos.GerarProximo("");
            PublicarTudo();
        }
    }

    void PublicarTudo()
    {
        var props = new Hashtable
        {
            { KD, dinheiroMaster },
            { EstoqueEstufa.KSem, EstoqueEstufa.DicParaHash(estoque.Sementes) },
            { EstoqueEstufa.KFlor, EstoqueEstufa.DicParaHash(estoque.Flores) },
            { EstoqueEstufa.KEstq, EstoqueEstufa.DicParaHash(estoque.Estoque) },
            { EstoqueEstufa.KDesb, estoque.ArrayDesbloqueados(true) }
        };
        pedidos.EscreverEm(props);
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
        Notificar();
    }

    void PublicarChave(string chave, object valor, int deltaDinheiro)
    {
        if (deltaDinheiro != 0) dinheiroMaster = Mathf.Max(0, dinheiroMaster + deltaDinheiro);
        var props = new Hashtable { { chave, valor } };
        if (deltaDinheiro != 0) props[KD] = dinheiroMaster;
        PhotonNetwork.CurrentRoom.SetCustomProperties(props);
        Notificar();
    }

    public void ComprarSemente(string id)       { photonView.RPC(nameof(RPC_Acao), RpcTarget.MasterClient, (int)EconomiaOp.ComprarSemente, id); }
    public void Desbloquear(string id)          { photonView.RPC(nameof(RPC_Acao), RpcTarget.MasterClient, (int)EconomiaOp.Desbloquear, id); }
    public void ComprarPosicionavel(string id)  { photonView.RPC(nameof(RPC_Acao), RpcTarget.MasterClient, (int)EconomiaOp.ComprarPosicionavel, id); }
    public void Vender(string idFlor)           { photonView.RPC(nameof(RPC_Acao), RpcTarget.MasterClient, (int)EconomiaOp.Vender, idFlor); }

    [PunRPC]
    void RPC_Acao(int opInt, string id, PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient || CatalogoLoja.I == null) return;
        GarantirInicial();

        var op = (EconomiaOp)opInt;
        AcaoTipo acaoReq = op == EconomiaOp.Vender ? AcaoTipo.Vender : AcaoTipo.Comprar;
        if (!Roles.JogadorPode(info.Sender, acaoReq)) return;

        switch (op)
        {
            case EconomiaOp.ComprarSemente:
                var s = CatalogoLoja.I.Semente(id);
                if (s == null || !estoque.Desbloqueados.Contains(id) || dinheiroMaster < s.preco) return;
                estoque.Sementes[id] = EstoqueEstufa.LerDic(estoque.Sementes, id) + 1;
                PublicarChave(EstoqueEstufa.KSem, EstoqueEstufa.DicParaHash(estoque.Sementes), -s.preco);
                break;

            case EconomiaOp.Desbloquear:
                if (estoque.Desbloqueados.Contains(id)) return;
                int custo = CatalogoLoja.I.CustoDesbloqueio(id);
                if (dinheiroMaster < custo) return;
                estoque.Desbloqueados.Add(id);
                PublicarChave(EstoqueEstufa.KDesb, estoque.ArrayDesbloqueados(true), -custo);
                break;

            case EconomiaOp.ComprarPosicionavel:
                var p = CatalogoLoja.I.Posicionavel(id);
                if (p == null || !estoque.Desbloqueados.Contains(id) || dinheiroMaster < p.preco) return;
                estoque.Estoque[id] = EstoqueEstufa.LerDic(estoque.Estoque, id) + 1;
                PublicarChave(EstoqueEstufa.KEstq, EstoqueEstufa.DicParaHash(estoque.Estoque), -p.preco);
                break;

            case EconomiaOp.Vender:
                var fl = CatalogoLoja.I.Semente(id);
                int qtd = EstoqueEstufa.LerDic(estoque.Flores, id);
                if (fl == null || qtd <= 0) return;

                estoque.Flores[id] = qtd - 1;
                dinheiroMaster += fl.precoVendaFlor;

                var props = new Hashtable
                {
                    { EstoqueEstufa.KFlor, EstoqueEstufa.DicParaHash(estoque.Flores) },
                    { KD, dinheiroMaster }
                };

                if (fl.id == pedidos.FlorId)
                {
                    if (pedidos.RegistrarVenda(fl.id, out int bonus))
                    {
                        dinheiroMaster += bonus;
                        props[KD] = dinheiroMaster;
                        photonView.RPC(nameof(RPC_PedidoConcluido), RpcTarget.All, fl.nome, bonus);
                    }
                    pedidos.EscreverEm(props);
                }

                PhotonNetwork.CurrentRoom.SetCustomProperties(props);
                Notificar();
                photonView.RPC(nameof(RPC_VendaConfirmada), info.Sender, fl.precoVendaFlor);
                break;
        }
    }

    [PunRPC]
    void RPC_VendaConfirmada(int valor) => OnVendaConfirmada?.Invoke(valor);

    [PunRPC]
    void RPC_PedidoConcluido(string nomeFlor, int bonus) => OnPedidoConcluido?.Invoke(nomeFlor, bonus);

    public void PedirColocar(string id, Vector3 pos, float rotY)
    {
        photonView.RPC(nameof(RPC_PedidoColocar), RpcTarget.MasterClient, id, pos, rotY);
    }

    [PunRPC]
    void RPC_PedidoColocar(string id, Vector3 pos, float rotY, PhotonMessageInfo info)
    {
        if (!PhotonNetwork.IsMasterClient || CatalogoLoja.I == null) return;
        if (!Roles.JogadorPode(info.Sender, AcaoTipo.Colocar)) return;
        GarantirInicial();
        var item = CatalogoLoja.I.Posicionavel(id);
        if (item == null || EstoqueEstufa.LerDic(estoque.Estoque, id) <= 0) return;
        if (!ModoConstrucao.PosicaoLivre(pos, ModoConstrucao.MetadeComRotacao(item, rotY))) return;
        if (!GastarEstoqueMaster(id)) return;
        PhotonNetwork.InstantiateRoomObject("Colocavel", pos, Quaternion.Euler(0f, rotY, 0f), 0, new object[] { id });
    }

    public bool GastarDinheiroMaster(int valor)
    {
        if (!PhotonNetwork.IsMasterClient) return false;
        GarantirInicial();
        if (dinheiroMaster < valor) return false;
        dinheiroMaster -= valor;
        PublicarChave(KD, dinheiroMaster, 0);
        return true;
    }

    public bool GastarSementeMaster(string id)
    {
        if (!PhotonNetwork.IsMasterClient) return false;
        GarantirInicial();
        int qtd = EstoqueEstufa.LerDic(estoque.Sementes, id);
        if (qtd <= 0) return false;
        estoque.Sementes[id] = qtd - 1;
        PublicarChave(EstoqueEstufa.KSem, EstoqueEstufa.DicParaHash(estoque.Sementes), 0);
        return true;
    }

    public bool GanharFlorMaster(string id)
    {
        if (!PhotonNetwork.IsMasterClient || string.IsNullOrEmpty(id)) return false;
        GarantirInicial();
        estoque.Flores[id] = EstoqueEstufa.LerDic(estoque.Flores, id) + 1;
        PublicarChave(EstoqueEstufa.KFlor, EstoqueEstufa.DicParaHash(estoque.Flores), 0);
        return true;
    }

    public bool GastarEstoqueMaster(string id)
    {
        if (!PhotonNetwork.IsMasterClient) return false;
        GarantirInicial();
        int qtd = EstoqueEstufa.LerDic(estoque.Estoque, id);
        if (qtd <= 0) return false;
        estoque.Estoque[id] = qtd - 1;
        PublicarChave(EstoqueEstufa.KEstq, EstoqueEstufa.DicParaHash(estoque.Estoque), 0);
        return true;
    }

    public bool GanharEstoqueMaster(string id)
    {
        if (!PhotonNetwork.IsMasterClient || CatalogoLoja.I == null || CatalogoLoja.I.Posicionavel(id) == null) return false;
        GarantirInicial();
        estoque.Estoque[id] = EstoqueEstufa.LerDic(estoque.Estoque, id) + 1;
        PublicarChave(EstoqueEstufa.KEstq, EstoqueEstufa.DicParaHash(estoque.Estoque), 0);
        return true;
    }

    public void Trapacar(int op)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        photonView.RPC(nameof(RPC_Trapaca), RpcTarget.MasterClient, op);
#endif
    }

    [PunRPC]
    void RPC_Trapaca(int op)
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!PhotonNetwork.IsMasterClient || !TracasDev.Permitidas || CatalogoLoja.I == null) return;
        GarantirInicial();

        switch ((TrapacaOp)op)
        {
            case TrapacaOp.Dinheiro100:
                dinheiroMaster += 100;
                PublicarChave(KD, dinheiroMaster, 0);
                break;
            case TrapacaOp.Dinheiro1000:
                dinheiroMaster += 1000;
                PublicarChave(KD, dinheiroMaster, 0);
                break;
            case TrapacaOp.DesbloquearTudo:
                foreach (var s in CatalogoLoja.I.sementes) if (s != null) estoque.Desbloqueados.Add(s.id);
                foreach (var p in CatalogoLoja.I.suportes) if (p != null) estoque.Desbloqueados.Add(p.id);
                foreach (var d in CatalogoLoja.I.decoracoes) if (d != null) estoque.Desbloqueados.Add(d.id);
                PublicarChave(EstoqueEstufa.KDesb, estoque.ArrayDesbloqueados(true), 0);
                break;
            case TrapacaOp.Sementes5:
                foreach (var s in CatalogoLoja.I.sementes)
                    if (s != null) estoque.Sementes[s.id] = EstoqueEstufa.LerDic(estoque.Sementes, s.id) + 5;
                PublicarChave(EstoqueEstufa.KSem, EstoqueEstufa.DicParaHash(estoque.Sementes), 0);
                break;
            case TrapacaOp.Flores3:
                foreach (var s in CatalogoLoja.I.sementes)
                    if (s != null) estoque.Flores[s.id] = EstoqueEstufa.LerDic(estoque.Flores, s.id) + 3;
                PublicarChave(EstoqueEstufa.KFlor, EstoqueEstufa.DicParaHash(estoque.Flores), 0);
                break;
            case TrapacaOp.ForcarPronto:
                foreach (var c in UnityEngine.Object.FindObjectsByType<Canteiro>(FindObjectsSortMode.None))
                    c.ForcarProntoMaster();
                break;
        }
#endif
    }

    public override void OnRoomPropertiesUpdate(Hashtable alteradas) => Notificar();

    void Notificar()
    {
        VersaoMudanca++;
        try { OnMudou?.Invoke(); }
        catch (Exception e) { Debug.LogWarning("[Economia] subscriber de OnMudou falhou: " + e.Message); }
    }
}
