using UnityEngine;

public enum TipoSuporte { Qualquer, Chao, VasoPequeno, VasoGrande }
public enum FormaVisual { Cilindro, Cubo, Esfera }

/// Item vendavel da loja. Os .asset sao criados pelo EstufaSceneBuilder em
/// Resources/Dados/ (o CatalogoLoja carrega tudo de la em tempo de execucao).
/// IMPORTANTE: cada classe de ScriptableObject precisa estar no SEU PROPRIO
/// arquivo .cs (nome do arquivo = nome da classe), senao o asset nao vincula
/// o script (m_Script fica vazio) e o Resources.LoadAll nao encontra.
public abstract class ItemLoja : ScriptableObject
{
    [Header("Identidade")]
    public string id = "item";
    public string nome = "Item";
    [TextArea] public string descricao;

    [Header("Loja")]
    public int preco = 10;
    public int custoDesbloqueio = 0;   // 0 = ja vem desbloqueado

    [Header("Visual")]
    public Sprite icone;               // seu sprite 2D (opcional; sem ele usa a cor)
    public Color cor = Color.white;    // cor do placeholder
    public GameObject prefab;          // seu modelo 3D (opcional; sem ele usa forma simples)

    public bool JaDesbloqueado { get { return custoDesbloqueio <= 0; } }
}
