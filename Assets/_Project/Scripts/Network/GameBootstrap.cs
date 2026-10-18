using Photon.Pun;
using UnityEngine;

/// Cena 01_Estufa: instancia o Player no spawn certo.
/// Se a cena for aberta direto (sem lobby), entra em modo OFFLINE para voce testar sozinho.
public class GameBootstrap : MonoBehaviourPunCallbacks
{
    [SerializeField] Transform[] spawns;
    [SerializeField] string prefabPlayer = "Player"; // Resources/Player.prefab
    bool spawnou;

    void Start()
    {
        if (PhotonNetwork.InRoom) Spawnar();
        else
        {
            PhotonNetwork.OfflineMode = true;
            PhotonNetwork.CreateRoom("offline");
        }
    }

    public override void OnJoinedRoom()
    {
        if (!spawnou) StartCoroutine(SpawnarProximoFrame());
    }

    System.Collections.IEnumerator SpawnarProximoFrame()
    {
        yield return null;
        Spawnar();
    }

    void Spawnar()
    {
        if (spawnou) return;
        spawnou = true;

        var lista = Roles.Ordenados();
        int i = Mathf.Max(0, System.Array.IndexOf(lista, PhotonNetwork.LocalPlayer));
        Transform s = (spawns != null && spawns.Length > 0) ? spawns[i % spawns.Length] : transform;
        PhotonNetwork.Instantiate(prefabPlayer, s.position, s.rotation);
    }
}
