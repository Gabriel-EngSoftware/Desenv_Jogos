using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// VIEW de um slot da hotbar. Inativo = creme translucido; ativo = mel, um pouco maior.
public class SlotHotbarUI : MonoBehaviour
{
    [SerializeField] Image fundo;
    [SerializeField] Image icone;
    [SerializeField] TMP_Text rotuloTxt;
    [SerializeField] TMP_Text badgeTxt;

    public void Preencher(SementeItem s, int qtd, bool ativo, int tecla)
    {
        Preencher((ItemLoja)s, qtd, ativo, tecla);
    }

    public void Preencher(ItemLoja item, int qtd, bool ativo, int tecla)
    {
        if (icone != null)
        {
            icone.sprite = item.icone;
            icone.preserveAspect = true;
            icone.color = item.icone != null ? Color.white : item.cor;
        }
        if (rotuloTxt != null)
        {
            rotuloTxt.text = item.nome + "\nx" + qtd;
            rotuloTxt.color = UITema.Tinta;
        }
        if (badgeTxt != null)
        {
            badgeTxt.text = tecla > 0 ? tecla.ToString() : "";
            badgeTxt.color = ativo ? UITema.Tinta : UITema.Amora;
        }
        if (fundo != null)
            fundo.color = ativo ? new Color(1f, 0.85f, 0.42f, 1f) : new Color(1f, 0.98f, 0.94f, 0.88f);

        transform.localScale = ativo ? Vector3.one * 1.08f : Vector3.one;
    }
}