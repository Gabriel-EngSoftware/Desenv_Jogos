using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class CardLojaUI : MonoBehaviour
{
    [SerializeField] Image icone;
    [SerializeField] Image moldura;
    [SerializeField] TMP_Text nomeTxt;
    [SerializeField] TMP_Text infoTxt;
    [SerializeField] Button botao;
    [SerializeField] TMP_Text botaoTxt;

    public void Preencher(ItemLoja item, string info, string rotuloBotao, bool botaoAtivo,
                          Color corBotao, UnityAction aoClicar)
    {
        Preencher(item, info, rotuloBotao, botaoAtivo, corBotao, Color.white, aoClicar);
    }

    public void Preencher(ItemLoja item, string info, string rotuloBotao, bool botaoAtivo,
                          Color corBotao, Color corTextoBotao, UnityAction aoClicar)
    {
        if (icone != null)
        {
            icone.sprite = item.icone;
            icone.preserveAspect = true;
            icone.color = item.icone != null ? Color.white : item.cor;
        }
        if (moldura != null)
        {
            Color c = Color.Lerp(item.cor, Color.white, 0.75f);
            c.a = 0.95f;
            moldura.color = c;
        }
        if (nomeTxt != null)
        {
            nomeTxt.text = item.nome;
            nomeTxt.color = UITema.Tinta;
        }
        if (infoTxt != null)
        {
            infoTxt.text = info;
            infoTxt.color = UITema.TintaSuave;
        }

        if (botao == null) return;
        botao.interactable = botaoAtivo;
        botao.onClick.RemoveAllListeners();
        if (botaoAtivo && aoClicar != null) botao.onClick.AddListener(aoClicar);
        if (botaoTxt != null)
        {
            botaoTxt.text = rotuloBotao;
            botaoTxt.color = corTextoBotao;
            botaoTxt.enableAutoSizing = true;
            botaoTxt.fontSizeMin = 10f;
            botaoTxt.fontSizeMax = 15f;
        }
        if (botao.image != null) botao.image.color = corBotao;
    }
}
