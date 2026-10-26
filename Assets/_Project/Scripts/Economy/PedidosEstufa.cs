using System.Collections.Generic;
using UnityEngine;

public class PedidosEstufa
{
    public string FlorId = "margarida";
    public int Meta = 2;
    public int Progresso;
    public int Bonus = 20;
    public int Numero = 1;

    public void GerarProximo(string evitarId)
    {
        SementeItem escolhida = null;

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
        Meta = Random.Range(3, 6);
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
}
