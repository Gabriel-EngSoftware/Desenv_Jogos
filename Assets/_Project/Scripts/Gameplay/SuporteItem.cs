using UnityEngine;

/// Suporte plantavel (vaso pequeno, vaso grande ou canteiro de chao).
public class SuporteItem : ItemLoja
{
    [Header("Suporte")]
    public TipoSuporte tipo = TipoSuporte.VasoPequeno;
}
