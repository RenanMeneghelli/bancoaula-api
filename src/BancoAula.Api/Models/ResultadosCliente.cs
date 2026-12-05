namespace BancoAula.Api.Models;

public enum ResultadoAtualizacaoCliente
{
    Atualizado,
    NaoEncontrado,
    CpfDuplicado
}

public enum ResultadoExclusaoCliente
{
    Excluido,
    NaoEncontrado,
    PossuiVinculos
}