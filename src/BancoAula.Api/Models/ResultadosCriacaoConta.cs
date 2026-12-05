namespace BancoAula.Api.Models;

// Resultados possíveis ao tentar cadastrar uma conta.
public enum ResultadoCriacaoConta
{
    Criada,
    ClienteNaoEncontrado,
    AgenciaNaoEncontrada,
    NumeroDuplicado
}