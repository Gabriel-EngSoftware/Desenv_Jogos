using UnityEngine;

/// Semente: define o cultivo e o que a flor vale na caixa.
public class SementeItem : ItemLoja
{
    [Header("Cultivo")]
    public int precoVendaFlor = 15;
    public float tempoCrescimento = 10f;
    public TipoSuporte vasoRequerido = TipoSuporte.Qualquer;
    public Color corFlor = new Color(1f, 0.6f, 0.75f);
    public Color corBroto = new Color(0.35f, 0.8f, 0.4f);

    /// Esta semente cresce neste tipo de suporte?
    public bool Aceita(TipoSuporte tipo)
    {
        return vasoRequerido == TipoSuporte.Qualquer || vasoRequerido == tipo;
    }
}
