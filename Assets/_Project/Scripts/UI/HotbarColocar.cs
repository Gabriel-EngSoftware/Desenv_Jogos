using System.Collections.Generic;
using UnityEngine;

public class HotbarColocar : HotbarBase<ItemLoja>
{
    static HotbarColocar _i;
    public static HotbarColocar I
    {
        get
        {
            if (_i == null)
            {
                var todos = Object.FindObjectsByType<HotbarColocar>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (todos.Length > 0) _i = todos[0];
            }
            return _i;
        }
    }

    public static ItemLoja ItemSelecionado
    {
        get
        {
            var h = I;
            if (h == null || CatalogoLoja.I == null || h.selecionadaId == null) return null;
            return CatalogoLoja.I.Posicionavel(h.selecionadaId);
        }
    }

    public static void Mostrar(bool ativo)
    {
        if (I != null && I.gameObject.activeSelf != ativo) I.gameObject.SetActive(ativo);
    }

    protected override void Awake()
    {
        _i = this;
        base.Awake();
    }

    protected override bool PodeLerInput() => ModoConstrucao.Ativo;
    protected override string PrefixoSlot() => "SlotColocar";

    protected override void ColetarIds(List<string> destino)
    {
        if (CatalogoLoja.I.suportes != null)
            foreach (var s in CatalogoLoja.I.suportes)
                if (s != null && Economia.I.QuantasEstoque(s.id) > 0) destino.Add(s.id);
        if (CatalogoLoja.I.decoracoes != null)
            foreach (var d in CatalogoLoja.I.decoracoes)
                if (d != null && Economia.I.QuantasEstoque(d.id) > 0) destino.Add(d.id);
    }

    protected override ItemLoja ObterItem(string id) => CatalogoLoja.I.Posicionavel(id);
    protected override int ObterQuantidade(string id) => Economia.I.QuantasEstoque(id);
}
