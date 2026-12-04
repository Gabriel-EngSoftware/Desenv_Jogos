using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MenuLoja : MonoBehaviour
{
    static MenuLoja _i;
    public static MenuLoja I
    {
        get
        {
            if (_i == null)
            {
                var todos = Object.FindObjectsByType<MenuLoja>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (todos.Length > 0) _i = todos[0];
            }
            return _i;
        }
    }
    public static bool Aberto => EstadoUI.Atual == TelaUI.Loja;

    [SerializeField] GameObject painel;
    [SerializeField] RectTransform conteudo;
    [SerializeField] TMP_Text tituloTxt;
    [SerializeField] TMP_Text dinheiroTxt;
    [SerializeField] CardLojaUI cardPrefab;
    [SerializeField] Button botaoFechar;
    [SerializeField] Button[] abas;
    [SerializeField] AudioClip somClique;

    readonly List<CardLojaUI> cards = new List<CardLojaUI>();
    int aba;

    void Awake()
    {
        _i = this;
        if (botaoFechar != null) botaoFechar.onClick.AddListener(Fechar);
        for (int i = 0; abas != null && i < abas.Length; i++)
        {
            int idx = i;
            if (abas[i] != null) abas[i].onClick.AddListener(() => Selecionar(idx));
        }
    }

    void OnEnable() { Economia.OnMudou += Reconstruir; Reconstruir(); }

    void OnDisable()
    {
        Economia.OnMudou -= Reconstruir;
        if (EstadoUI.Atual == TelaUI.Loja) EstadoUI.Definir(TelaUI.Jogando);
    }

    public void Abrir()
    {
        if (Aberto || EstadoUI.EmModal) return;
        EstadoUI.Definir(TelaUI.Loja);
        painel.SetActive(true);
        Selecionar(0, false);
        StartCoroutine(Fofura.Pop(painel.transform, Vector3.one, 0.35f));
        SomManager.Tocar(SomTipo.UIConfirmar, 0.55f);
    }

    public void Fechar()
    {
        if (!Aberto) return;
        SomManager.Tocar(SomTipo.UICancelar, 0.50f);
        painel.SetActive(false);
        EstadoUI.Definir(TelaUI.Jogando);
    }

    void Update()
    {
        if (!Aberto) return;
        var k = Keyboard.current;
        if (k != null && k.escapeKey.wasPressedThisFrame) Fechar();
    }

    void Selecionar(int i, bool tocar = true)
    {
        aba = i;
        if (tocar) SomManager.Tocar(SomTipo.UISelecionar, 0.50f);
        if (conteudo != null) conteudo.anchoredPosition = Vector2.zero;
        Reconstruir();
    }

    List<ItemLoja> Itens()
    {
        var l = new List<ItemLoja>();
        var cat = CatalogoLoja.I;
        if (cat == null) return l;
        if (aba == 0 && cat.sementes != null) foreach (var s in cat.sementes) if (s != null) l.Add(s);
        if (aba == 1 && cat.suportes != null) foreach (var s in cat.suportes) if (s != null) l.Add(s);
        if (aba == 2 && cat.decoracoes != null) foreach (var d in cat.decoracoes) if (d != null) l.Add(d);
        return l;
    }

    void Reconstruir()
    {
        if (conteudo == null || cardPrefab == null || CatalogoLoja.I == null || Economia.I == null) return;

        var lista = Itens();
        while (cards.Count < lista.Count) cards.Add(Instantiate(cardPrefab, conteudo));
        for (int i = 0; i < cards.Count; i++)
        {
            bool usar = i < lista.Count;
            cards[i].gameObject.SetActive(usar);
            if (usar) Montar(cards[i], lista[i]);
        }

        if (dinheiroTxt != null) dinheiroTxt.text = "$ " + Economia.I.Dinheiro;
        for (int i = 0; abas != null && i < abas.Length; i++)
        {
            if (abas[i] == null) continue;
            bool ativa = i == aba;
            abas[i].image.color = ativa ? UITema.Abas[i % UITema.Abas.Length] : UITema.Cinza;
            var lbl = abas[i].GetComponentInChildren<TMP_Text>(true);
            if (lbl != null) lbl.color = ativa ? Color.white : UITema.Tinta;
        }
    }

    void Montar(CardLojaUI card, ItemLoja item)
    {
        var eco = Economia.I;
        int din = eco.Dinheiro;
        string id = item.id;
        string info, rotulo;
        bool ativo;
        Color cor;
        UnityAction acao;

        if (!eco.EstaDesbloqueado(id))
        {
            int custo = item.custoDesbloqueio;
            info = "Bloqueado\nDesbloqueie para poder comprar";
            rotulo = "DESBLOQUEAR $" + custo;
            ativo = din >= custo;
            cor = ativo ? UITema.Mel : UITema.CinzaForte;
            acao = () => { SomManager.Tocar(SomTipo.Desbloquear, 0.75f); eco.Desbloquear(id); };
        }
        else
        {
            bool ehSemente = item is SementeItem;
            ativo = din >= item.preco;
            cor = ativo ? UITema.Folha : UITema.CinzaForte;
            rotulo = "COMPRAR $" + item.preco;

            if (ehSemente)
            {
                var s = (SementeItem)item;
                info = "Vale $" + s.precoVendaFlor + " - " + Mathf.RoundToInt(s.tempoCrescimento) + "s - "
                     + FabricaVisual.NomeTipo(s.vasoRequerido) + "\nVoce tem: " + eco.QuantasSementes(id);
                acao = () => { Tocar(); eco.ComprarSemente(id); };
            }
            else
            {
                info = item.descricao + "\nEstoque: " + eco.QuantasEstoque(id);
                acao = () => { Tocar(); eco.ComprarPosicionavel(id); };
            }
        }
        card.Preencher(item, info, rotulo, ativo, cor, acao);
    }

    void Tocar()
    {
        SomManager.TocarClipe(somClique, SomTipo.Comprar, 0.68f);
    }
}
