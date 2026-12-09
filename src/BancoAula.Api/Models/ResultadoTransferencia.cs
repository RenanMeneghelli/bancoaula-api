namespace BancoAula.Api.Models;

public enum ResultadoTransferencia
{
    Realizada,
    ContaOrigemNaoEncontrada,
    ContaDestinoNaoEncontrada,
    ContaOrigemInativa,
    ContaDestinoInativa,
    SaldoInsuficiente,
    LimiteDeSaldoDestinoExcedido
}