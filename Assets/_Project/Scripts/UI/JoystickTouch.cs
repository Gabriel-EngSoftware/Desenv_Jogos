using UnityEngine;
using UnityEngine.EventSystems;

public class JoystickTouch : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    [SerializeField] RectTransform fundo;
    [SerializeField] RectTransform knob;
    [SerializeField] float raio = 54f;
    [SerializeField] float zonaMorta = 0.12f;

    int dedoAtivo = -1;

    public Vector2 Direcao { get; private set; }
    public bool EmUso => dedoAtivo != -1;

    void OnDisable()
    {
        Resetar();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (dedoAtivo != -1 || fundo == null) return;
        dedoAtivo = eventData.pointerId;
        Atualizar(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId != dedoAtivo) return;
        Atualizar(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != dedoAtivo) return;
        Resetar();
    }

    void Atualizar(PointerEventData eventData)
    {
        if (fundo == null || knob == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(fundo, eventData.position, eventData.pressEventCamera, out var offset))
            return;

        Vector2 limitado = Vector2.ClampMagnitude(offset, raio);
        knob.anchoredPosition = limitado;

        Vector2 bruto = limitado / raio;
        float mag = bruto.magnitude;
        if (mag < zonaMorta)
        {
            Direcao = Vector2.zero;
        }
        else
        {
            float normalizado = (mag - zonaMorta) / (1f - zonaMorta);
            Direcao = bruto.normalized * Mathf.Clamp01(normalizado);
        }
    }

    void Resetar()
    {
        dedoAtivo = -1;
        Direcao = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
    }
}
