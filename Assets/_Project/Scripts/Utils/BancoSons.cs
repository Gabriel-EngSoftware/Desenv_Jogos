using UnityEngine;

public enum SomTipo
{
    Plantar,
    Regar,
    Pronto,
    Colher,
    Destrancar,
    Vender,
    Comprar,
    Desbloquear,
    Colocar,
    Pegar,
    Girar,
    ConstrucaoAbrir,
    ConstrucaoFechar,
    ConstrucaoErro,
    UIConfirmar,
    UICancelar,
    UISelecionar,
    UIHover,
    UIErro,
    UINotificacao,
    SalaEntrar,
    Pulo,
    AmbientePassaro
}

public class BancoSons : ScriptableObject
{
    public AudioClip[] plantar;
    public AudioClip[] regar;
    public AudioClip[] pronto;
    public AudioClip[] colher;
    public AudioClip[] destrancar;
    public AudioClip[] vender;
    public AudioClip[] comprar;
    public AudioClip[] desbloquear;
    public AudioClip[] colocar;
    public AudioClip[] pegar;
    public AudioClip[] girar;
    public AudioClip[] construcaoAbrir;
    public AudioClip[] construcaoFechar;
    public AudioClip[] construcaoErro;
    public AudioClip[] uiConfirmar;
    public AudioClip[] uiCancelar;
    public AudioClip[] uiSelecionar;
    public AudioClip[] uiHover;
    public AudioClip[] uiErro;
    public AudioClip[] uiNotificacao;
    public AudioClip[] salaEntrar;
    public AudioClip[] pulo;
    public AudioClip[] ambientePassaro;

    public AudioClip Sorteio(SomTipo tipo)
    {
        AudioClip[] lista = Lista(tipo);
        if (lista == null || lista.Length == 0) return null;
        return lista[Random.Range(0, lista.Length)];
    }

    AudioClip[] Lista(SomTipo tipo)
    {
        switch (tipo)
        {
            case SomTipo.Plantar:          return plantar;
            case SomTipo.Regar:            return regar;
            case SomTipo.Pronto:           return pronto;
            case SomTipo.Colher:           return colher;
            case SomTipo.Destrancar:       return destrancar;
            case SomTipo.Vender:           return vender;
            case SomTipo.Comprar:          return comprar;
            case SomTipo.Desbloquear:      return desbloquear;
            case SomTipo.Colocar:          return colocar;
            case SomTipo.Pegar:            return pegar;
            case SomTipo.Girar:            return girar;
            case SomTipo.ConstrucaoAbrir:  return construcaoAbrir;
            case SomTipo.ConstrucaoFechar: return construcaoFechar;
            case SomTipo.ConstrucaoErro:   return construcaoErro;
            case SomTipo.UIConfirmar:      return uiConfirmar;
            case SomTipo.UICancelar:       return uiCancelar;
            case SomTipo.UISelecionar:     return uiSelecionar;
            case SomTipo.UIHover:          return uiHover;
            case SomTipo.UIErro:           return uiErro;
            case SomTipo.UINotificacao:    return uiNotificacao;
            case SomTipo.SalaEntrar:       return salaEntrar;
            case SomTipo.Pulo:             return pulo;
            case SomTipo.AmbientePassaro:  return ambientePassaro;
            default:                       return null;
        }
    }
}
