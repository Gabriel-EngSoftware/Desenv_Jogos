using System.Collections;
using UnityEngine;

/// Balcao da loja: interagir abre o menu 2D da loja (MenuLoja).
/// Precisa de um Collider (trigger). NAO precisa de PhotonView (as compras
/// sao RPCs da Economia).
public class Balcao : MonoBehaviour, IInteragivel
{
    [SerializeField] Transform visual; // opcional: recebe o squash ao abrir

    public AcaoTipo? AcaoAtual { get { return AcaoTipo.Comprar; } }

    public string Rotulo { get { return "Abrir loja da estufa"; } }

    public void Executar()
    {
        if (MenuLoja.I != null) MenuLoja.I.Abrir();
        if (visual != null) StartCoroutine(Fofura.Squash(visual, visual.localScale));
    }
}
