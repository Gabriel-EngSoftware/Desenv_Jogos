using UnityEngine;

public enum TelaUI { Jogando, Construindo, Loja, Pausa }

public static class EstadoUI
{
    public static TelaUI Atual { get; private set; } = TelaUI.Jogando;
    public static int FrameMudanca { get; private set; } = -1;

    public static bool EmModal => Atual == TelaUI.Loja || Atual == TelaUI.Pausa;
    public static bool Bloqueado => EmModal || Atual == TelaUI.Construindo;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Resetar()
    {
        Atual = TelaUI.Jogando;
        FrameMudanca = -1;
    }

    public static void Definir(TelaUI nova)
    {
        if (Atual == nova) return;
        Atual = nova;
        FrameMudanca = Time.frameCount;

        if (HotbarSementes.I != null)
            HotbarSementes.I.gameObject.SetActive(nova == TelaUI.Jogando);

        HotbarColocar.Mostrar(nova == TelaUI.Construindo);

        if (HUDManager.I != null)
        {
            HUDManager.I.DefinirPapelVisivel(!EmModal);
            if (EmModal || nova == TelaUI.Jogando) HUDManager.I.EsconderPrompt();
        }
    }
}
