using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// PAINEL DE TRAPACAS (C) - uso em desenvolvimento/apresentacao!
/// Cada acao e um RPC para o MasterClient, entao funciona no multiplayer.
/// Para o build final, desmarque "ativas" no Inspector (o painel para de
/// funcionar) ou remova o componente do objeto Managers.
public class TracasDev : MonoBehaviour
{
    /// Trava global consultada pela Economia antes de aplicar a trapaca.
    public static bool Permitidas = true;

    [SerializeField] bool ativas = true;
    [SerializeField] GameObject painel;
    [SerializeField] Button[] botoes; // mesma ordem dos rotulos no builder (ops 90, 91, 92...)

    void Awake()
    {
        #if UNITY_EDITOR || DEVELOPMENT_BUILD
        #if UNITY_EDITOR || DEVELOPMENT_BUILD
        #if UNITY_EDITOR || DEVELOPMENT_BUILD
        Permitidas = ativas;
#else
        Permitidas = false;
#endif
#else
        Permitidas = false;
#endif
#else
        Permitidas = false;
#endif
        if (painel != null) painel.SetActive(false);
        if (botoes != null)
            for (int i = 0; i < botoes.Length; i++)
            {
                int op = 90 + i; // captura do loop
                if (botoes[i] != null) botoes[i].onClick.AddListener(() => Economia.I.Trapacar(op));
            }
    }

    void Update()
    {
        if (!ativas || !Permitidas) return;
        var teclado = Keyboard.current;
        if (teclado == null || painel == null) return;
        if (teclado.cKey.wasPressedThisFrame) painel.SetActive(!painel.activeSelf);
    }
}
