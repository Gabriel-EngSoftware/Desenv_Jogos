using System;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public class PlayerCor : MonoBehaviourPunCallbacks
{
    [SerializeField] Material[] materiaisPorJogador;
    [SerializeField] Renderer[] renderersPelo;

    void Awake()
    {
        if (renderersPelo == null || renderersPelo.Length == 0)
        {
            var lista = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial != null && r.sharedMaterial.name.Contains("Face")) continue;
                lista.Add(r);
            }
            renderersPelo = lista.ToArray();
        }
    }

    void Start() { Aplicar(); }

    public override void OnJoinedRoom() { Aplicar(); }
    public override void OnPlayerEnteredRoom(Player newPlayer) { Aplicar(); }
    public override void OnPlayerLeftRoom(Player otherPlayer) { Aplicar(); }

    void Aplicar()
    {
        if (materiaisPorJogador == null || materiaisPorJogador.Length == 0 || renderersPelo == null) return;

        int idx = 0;
        if (PhotonNetwork.InRoom && photonView != null && photonView.Owner != null)
        {
            var ordenados = Roles.Ordenados();
            int pos = Array.IndexOf(ordenados, photonView.Owner);
            idx = pos >= 0 ? pos : Mathf.Max(0, photonView.Owner.ActorNumber - 1);
        }

        Material mat = materiaisPorJogador[idx % materiaisPorJogador.Length];
        if (mat == null) return;

        foreach (var r in renderersPelo)
            if (r != null) r.sharedMaterial = mat;
    }
}
