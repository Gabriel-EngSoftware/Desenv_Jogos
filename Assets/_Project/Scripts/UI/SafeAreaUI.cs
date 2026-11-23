using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class SafeAreaUI : MonoBehaviour
{
    [SerializeField] RectTransform areaJoystick;
    [SerializeField] RectTransform[] gruposEscala;
    [SerializeField, Range(0.8f, 2.0f)] float escalaBaseJoystick = 1.35f;
    [SerializeField, Range(0.6f, 1.6f)] float multiplicadorTamanho = 1f;

    RectTransform rt;
    RectTransform canvasRt;
    Rect ultimaSafe;
    Vector2Int ultimaTela;
    float ultimaCanvasH;
    bool aplicando;

    void Awake()
    {
        rt = GetComponent<RectTransform>();
        canvasRt = transform.parent as RectTransform;
    }

    void OnEnable() => Aplicar();
    void Start() => Aplicar();

    void OnRectTransformDimensionsChange()
    {
        if (!aplicando && gameObject.activeInHierarchy)
            Aplicar();
    }

    void Update()
    {
        float ch = canvasRt != null ? canvasRt.rect.height : 0f;
        if (Screen.safeArea != ultimaSafe
            || Screen.width != ultimaTela.x
            || Screen.height != ultimaTela.y
            || !Mathf.Approximately(ch, ultimaCanvasH))
        {
            Aplicar();
        }
    }

    void Aplicar()
    {
        if (aplicando) return;
        if (rt == null) rt = GetComponent<RectTransform>();
        if (canvasRt == null) canvasRt = transform.parent as RectTransform;
        if (rt == null || Screen.width <= 0 || Screen.height <= 0) return;

        aplicando = true;
        try
        {
            Rect safe = Screen.safeArea;
            ultimaSafe = safe;
            ultimaTela = new Vector2Int(Screen.width, Screen.height);

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            float canvasH = canvasRt != null && canvasRt.rect.height > 10f ? canvasRt.rect.height : 1080f;
            ultimaCanvasH = canvasH;

            float escala = 1f;
            if (Screen.dpi >= 160f)
            {
                float polH = Screen.height / Screen.dpi;
                escala = Mathf.Clamp(2.80f / Mathf.Max(polH, 1.2f), 0.72f, 1.25f);
            }
            else
            {
                escala = Mathf.Clamp(canvasH / 1080f, 0.85f, 1.15f);
            }

            escala *= multiplicadorTamanho;

            if (areaJoystick != null)
            {
                float ej = escala * escalaBaseJoystick;
                areaJoystick.localScale = new Vector3(ej, ej, 1f);
            }

            if (gruposEscala != null)
            {
                Vector3 esc = new Vector3(escala, escala, 1f);
                foreach (var g in gruposEscala)
                    if (g != null) g.localScale = esc;
            }
        }
        finally
        {
            aplicando = false;
        }
    }
}
