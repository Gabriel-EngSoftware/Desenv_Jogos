using UnityEngine;

/// Catalogo de tudo que a loja vende. Os .asset ficam em Resources/Dados/ e
/// sao carregados automaticamente. Coloque 1x no objeto "Managers".
public class CatalogoLoja : MonoBehaviour
{
    public static CatalogoLoja I { get; private set; }

    public SementeItem[] sementes;
    public SuporteItem[] suportes;
    public DecoracaoItem[] decoracoes;

    void Awake()
    {
        I = this;
        if (sementes == null || sementes.Length == 0)
            sementes = Resources.LoadAll<SementeItem>("Dados/Sementes");
        if (suportes == null || suportes.Length == 0)
            suportes = Resources.LoadAll<SuporteItem>("Dados/Suportes");
        if (decoracoes == null || decoracoes.Length == 0)
            decoracoes = Resources.LoadAll<DecoracaoItem>("Dados/Decoracoes");
    }

    public SementeItem Semente(string id)
    {
        if (sementes == null || id == null) return null;
        foreach (var s in sementes) if (s != null && s.id == id) return s;
        return null;
    }

    /// Suportes + decoracoes (tudo que ocupa um slot).
    public ItemLoja Posicionavel(string id)
    {
        if (suportes != null) foreach (var s in suportes) if (s != null && s.id == id) return s;
        if (decoracoes != null) foreach (var d in decoracoes) if (d != null && d.id == id) return d;
        return null;
    }

    public ItemLoja Qualquer(string id)
    {
        var s = Semente(id);
        if (s != null) return s;
        return Posicionavel(id);
    }

    public int CustoDesbloqueio(string id)
    {
        var it = Qualquer(id);
        return it != null ? it.custoDesbloqueio : int.MaxValue;
    }
}
