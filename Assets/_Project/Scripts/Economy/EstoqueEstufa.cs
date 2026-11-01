using System.Collections.Generic;
using System.Text;
using Photon.Pun;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class EstoqueEstufa
{
    public const string KSem = "Sementes", KFlor = "Flores", KEstq = "Estoque", KDesb = "Desbloqueados";

    public readonly Dictionary<string, int> Sementes = new Dictionary<string, int>();
    public readonly Dictionary<string, int> Flores = new Dictionary<string, int>();
    public readonly Dictionary<string, int> Estoque = new Dictionary<string, int>();
    public readonly HashSet<string> Desbloqueados = new HashSet<string>();

    public void InicializarPadrao()
    {
        Sementes.Clear(); Sementes["margarida"] = 3;
        Flores.Clear();
        Estoque.Clear();
        Desbloqueados.Clear();
        Desbloqueados.Add("margarida");
        Desbloqueados.Add("vasoP");
        Desbloqueados.Add("vasinho");
    }

    public void CarregarDaSala()
    {
        CopiarParaDic(PropHash(KSem), Sementes);
        CopiarParaDic(PropHash(KFlor), Flores);
        CopiarParaDic(PropHash(KEstq), Estoque);
        Desbloqueados.Clear();
        if (PhotonNetwork.InRoom
            && PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(KDesb, out var v)
            && v is string[] lista)
        {
            foreach (var id in lista)
                if (!string.IsNullOrEmpty(id)) Desbloqueados.Add(id);
        }
    }

    public string[] ArrayDesbloqueados(bool usarEspelho)
    {
        if (usarEspelho)
        {
            var arr = new string[Desbloqueados.Count];
            Desbloqueados.CopyTo(arr);
            return arr;
        }
        if (PhotonNetwork.InRoom
            && PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(KDesb, out var v)
            && v is string[] lista) return lista;
        return new string[0];
    }

    public bool EstaDesbloqueado(string id, bool usarEspelho)
    {
        if (id == null) return false;
        if (usarEspelho) return Desbloqueados.Contains(id);
        foreach (var d in ArrayDesbloqueados(false)) if (d == id) return true;
        return false;
    }

    public int QtdSemente(string id, bool usarEspelho) => usarEspelho ? LerDic(Sementes, id) : LerPropQtd(KSem, id);
    public int QtdFlor(string id, bool usarEspelho)    => usarEspelho ? LerDic(Flores, id)   : LerPropQtd(KFlor, id);
    public int QtdEstoque(string id, bool usarEspelho) => usarEspelho ? LerDic(Estoque, id)  : LerPropQtd(KEstq, id);

    public static int LerDic(Dictionary<string, int> d, string id)
        => (id != null && d.TryGetValue(id, out int v)) ? v : 0;

    public static Hashtable DicParaHash(Dictionary<string, int> dic)
    {
        var h = new Hashtable();
        foreach (var kv in dic) if (kv.Value > 0) h[kv.Key] = kv.Value;
        return h;
    }

    static Hashtable PropHash(string chave)
    {
        if (PhotonNetwork.InRoom
            && PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(chave, out var v)
            && v is Hashtable h) return h;
        return new Hashtable();
    }

    static int LerPropQtd(string chave, string id)
    {
        if (id == null) return 0;
        var h = PropHash(chave);
        return h.ContainsKey(id) ? (int)h[id] : 0;
    }

    static void CopiarParaDic(Hashtable h, Dictionary<string, int> destino)
    {
        destino.Clear();
        foreach (var k in h.Keys)
            if (k is string s && h[k] is int n && n > 0) destino[s] = n;
    }

    public string Resumo(bool usarEspelho)
    {
        if (CatalogoLoja.I == null) return "vazio";
        var sb = new StringBuilder();
        if (CatalogoLoja.I.suportes != null)
            foreach (var p in CatalogoLoja.I.suportes)
            {
                int n = QtdEstoque(p.id, usarEspelho);
                if (n > 0) sb.Append(p.nome).Append(" x").Append(n).Append("  ");
            }
        if (CatalogoLoja.I.decoracoes != null)
            foreach (var d in CatalogoLoja.I.decoracoes)
            {
                int n = QtdEstoque(d.id, usarEspelho);
                if (n > 0) sb.Append(d.nome).Append(" x").Append(n).Append("  ");
            }
        return sb.Length == 0 ? "vazio" : sb.ToString().TrimEnd();
    }
}
