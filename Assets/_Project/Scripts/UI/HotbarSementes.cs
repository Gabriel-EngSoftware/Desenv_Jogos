using System.Collections.Generic;

public class HotbarSementes : HotbarBase<SementeItem>
{
    public static HotbarSementes I { get; private set; }

    public static SementeItem SementeSelecionada
    {
        get
        {
            var h = I;
            if (h == null || CatalogoLoja.I == null || h.selecionadaId == null) return null;
            return CatalogoLoja.I.Semente(h.selecionadaId);
        }
    }

    protected override void Awake()
    {
        I = this;
        base.Awake();
    }

    void Start() => Reconstruir();

    protected override bool PodeLerInput() => !EstadoUI.Bloqueado;
    protected override bool ManterSeVazio() => true;

    protected override void ColetarIds(List<string> destino)
    {
        if (CatalogoLoja.I.sementes == null) return;
        foreach (var s in CatalogoLoja.I.sementes)
            if (s != null && (Economia.I.EstaDesbloqueado(s.id) || Economia.I.QuantasSementes(s.id) > 0))
                destino.Add(s.id);
    }

    protected override SementeItem ObterItem(string id) => CatalogoLoja.I.Semente(id);
    protected override int ObterQuantidade(string id) => Economia.I.QuantasSementes(id);
}
