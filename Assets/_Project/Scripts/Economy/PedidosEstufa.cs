using System.Collections.Generic;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

public class PedidosEstufa
{
    public const string KPedFlor = "PedFlor", KPedMeta = "PedMeta", KPedProg = "PedProg", KPedBonus = "PedBonus", KPedNum = "PedNum";

    static readonly (string flor, int meta)[] PedidosIniciais =
    {
        ("margarida", 2), ("margarida", 3), ("tulipa", 2), ("tulipa", 3), ("margarida", 4),
        ("girassol", 2), ("girassol", 3), ("tulipa", 3), ("rosa", 2), ("rosa", 3),
        ("girassol", 3), ("orquidea", 2), ("orquidea", 3), ("rosa", 4), ("orquidea", 3),
        ("girassol", 4), ("rosa", 4), ("orquidea", 4)
    };

    public string FlorId = "margarida";
    public int Meta = 2;
    public int Progresso;
    public int Bonus = 20;
    public int Numero = 1;

    public void GerarProximo(string evitarId)
    {
        SementeItem escolhida = null;
        int meta = 3;

        if (Numero <= PedidosIniciais.Length)
        {
            var fixo = PedidosIniciais[Numero - 1];
            escolhida = CatalogoLoja.I != null ? CatalogoLoja.I.Semente(fixo.flor) : null;
            FlorId = escolhida != null ? escolhida.id : fixo.flor;
            meta = fixo.meta;
        }
        else
        {
            var candidatas = new List<SementeItem>();
            if (CatalogoLoja.I != null && CatalogoLoja.I.sementes != null)
                foreach (var s in CatalogoLoja.I.sementes)
                    if (s != null) candidatas.Add(s);

            if (candidatas.Count > 1 && !string.IsNullOrEmpty(evitarId))
            {
                var filtradas = candidatas.FindAll(s => s.id != evitarId);
                if (filtradas.Count > 0) candidatas = filtradas;
            }
            if (candidatas.Count > 0)
                escolhida = candidatas[Random.Range(0, candidatas.Count)];

            FlorId = escolhida != null ? escolhida.id : "margarida";
            meta = Random.Range(3, 6);
        }

        Meta = meta;
        Progresso = 0;
        int precoBase = escolhida != null ? escolhida.precoVendaFlor : 15;
        Bonus = Mathf.RoundToInt(precoBase * Meta * 0.65f) + 8;
    }

    public bool RegistrarVenda(string florId, out int bonusConcedido)
    {
        bonusConcedido = 0;
        if (florId != FlorId) return false;
        Progresso++;
        if (Progresso >= Meta)
        {
            bonusConcedido = Bonus;
            Numero++;
            GerarProximo(florId);
            return true;
        }
        return false;
    }

    public void EscreverEm(Hashtable props)
    {
        props[KPedFlor] = FlorId;
        props[KPedMeta] = Meta;
        props[KPedProg] = Progresso;
        props[KPedBonus] = Bonus;
        props[KPedNum] = Numero;
    }
}
