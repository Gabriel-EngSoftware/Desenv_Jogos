using System;
using System.Linq;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

public enum AcaoTipo { Plantar, Regar, Colher, Vender, Comprar, Colocar }

public enum Papel
{
    Todos,
    Semeador, Regador, Colhedor, Vendedor,
    SemeadorColhedor,
    RegadorVendedor,
    ColhedorVendedor
}

public static class Roles
{
    public static Player[] Ordenados()
    {
        return PhotonNetwork.PlayerList.OrderBy(p => p.ActorNumber).ToArray();
    }

    public static Papel Obter(int indice, int total)
    {
        switch (total)
        {
            case 1: return Papel.Todos;
            case 2: return indice == 0 ? Papel.SemeadorColhedor : Papel.RegadorVendedor;
            case 3:
                if (indice == 0) return Papel.Semeador;
                if (indice == 1) return Papel.Regador;
                return Papel.ColhedorVendedor;
            default:
                switch (indice)
                {
                    case 0: return Papel.Semeador;
                    case 1: return Papel.Regador;
                    case 2: return Papel.Colhedor;
                    default: return Papel.Vendedor;
                }
        }
    }

    public static bool JogadorPode(Player jogador, AcaoTipo acao)
    {
        if (!PhotonNetwork.InRoom) return false;
        if (jogador == null)
        {
            if (PhotonNetwork.OfflineMode) jogador = PhotonNetwork.LocalPlayer;
            else return false;
        }
        var lista = Ordenados();
        int idx = Array.IndexOf(lista, jogador);
        if (idx < 0) return false;
        return Pode(Obter(idx, lista.Length), acao);
    }

    public static bool Pode(Papel p, AcaoTipo a)
    {
        if (a == AcaoTipo.Colocar) return true;
        switch (p)
        {
            case Papel.Todos: return true;
            case Papel.Semeador: return a == AcaoTipo.Plantar;
            case Papel.Regador: return a == AcaoTipo.Regar;
            case Papel.Colhedor: return a == AcaoTipo.Colher;
            case Papel.Vendedor: return a == AcaoTipo.Vender || a == AcaoTipo.Comprar;
            case Papel.SemeadorColhedor: return a == AcaoTipo.Plantar || a == AcaoTipo.Colher;
            case Papel.RegadorVendedor: return a == AcaoTipo.Regar || a == AcaoTipo.Vender || a == AcaoTipo.Comprar;
            case Papel.ColhedorVendedor: return a == AcaoTipo.Colher || a == AcaoTipo.Vender || a == AcaoTipo.Comprar;
        }
        return false;
    }

    public static string Nome(Papel p)
    {
        switch (p)
        {
            case Papel.Todos: return "TODOS (teste)";
            case Papel.Semeador: return "SEMEADOR";
            case Papel.Regador: return "REGADOR";
            case Papel.Colhedor: return "COLHEDOR";
            case Papel.Vendedor: return "VENDEDOR";
            case Papel.SemeadorColhedor: return "SEMEADOR & COLHEDOR";
            case Papel.RegadorVendedor: return "REGADOR & VENDEDOR";
            case Papel.ColhedorVendedor: return "COLHEDOR & VENDEDOR";
        }
        return p.ToString();
    }

    public static Color Cor(Papel p)
    {
        switch (p)
        {
            case Papel.Semeador:
            case Papel.SemeadorColhedor: return new Color(0.45f, 0.85f, 0.45f);
            case Papel.Regador:
            case Papel.RegadorVendedor: return new Color(0.45f, 0.75f, 1f);
            case Papel.Colhedor:
            case Papel.ColhedorVendedor: return new Color(1f, 0.72f, 0.35f);
            case Papel.Vendedor: return new Color(1f, 0.55f, 0.75f);
        }
        return new Color(1f, 0.95f, 0.6f);
    }
}
