/// Qualquer coisa que o jogador possa usar com a tecla E.
public interface IInteragivel
{
    AcaoTipo? AcaoAtual { get; }  // null = nada a fazer agora
    string Rotulo { get; }        // texto do prompt
    void Executar();              // chamado SO depois de checar o papel
}
