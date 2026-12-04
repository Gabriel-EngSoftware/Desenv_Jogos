using UnityEngine;
using UnityEngine.EventSystems;

public class BotaoTouchSegurar : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    int framePressionado = -10;
    bool consumido;
    int dedoAtivo = -1;

    public bool Pressionado
    {
        get
        {
            if (consumido || Time.frameCount - framePressionado > 1) return false;
            consumido = true;
            return true;
        }
    }

    public bool Segurando => dedoAtivo != -1;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (dedoAtivo != -1) return;
        dedoAtivo = eventData.pointerId;
        framePressionado = Time.frameCount;
        consumido = false;
        transform.localScale = Vector3.one * 0.92f;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != dedoAtivo) return;
        Soltar();
    }

    void OnDisable()
    {
        Soltar();
    }

    void Soltar()
    {
        dedoAtivo = -1;
        transform.localScale = Vector3.one;
    }
}
