using System;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

/// Calcula o papel do jogador local e recalcula quando alguem entra/sai.
/// Coloque 1 vez na cena 01_Estufa (objeto "Managers").
public class RoleManager : MonoBehaviourPunCallbacks
{
    public static RoleManager I { get; private set; }
    public static event Action<Papel> OnPapelMudou;

    public Papel MeuPapel { get; private set; } = Papel.Todos;

    void Awake() { I = this; }
    void Start() { Recalcular(); }

    public override void OnJoinedRoom() { Recalcular(); }
    public override void OnPlayerEnteredRoom(Player p) { Recalcular(); }
    public override void OnPlayerLeftRoom(Player p) { Recalcular(); }

    void Recalcular()
    {
        if (!PhotonNetwork.InRoom) return;
        var lista = Roles.Ordenados();
        int i = Mathf.Max(0, Array.IndexOf(lista, PhotonNetwork.LocalPlayer));
        MeuPapel = Roles.Obter(i, lista.Length);
        OnPapelMudou?.Invoke(MeuPapel);
    }
}
