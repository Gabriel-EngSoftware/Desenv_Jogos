using UnityEngine;

/// Decoracao cosmética colocavel.
public class DecoracaoItem : ItemLoja
{
    [Header("Decoracao")]
    public FormaVisual forma = FormaVisual.Cilindro;
    public Vector3 escala = Vector3.one;
}
