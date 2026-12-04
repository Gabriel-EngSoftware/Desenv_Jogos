using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SomBotaoUI : MonoBehaviour, IPointerEnterHandler
{
    Selectable sel;

    void Awake()
    {
        sel = GetComponent<Selectable>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (sel != null && !sel.IsInteractable()) return;
        SomManager.Tocar(SomTipo.UIHover, 0.22f, 0.06f);
    }
}
