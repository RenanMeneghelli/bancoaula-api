namespace BancoAula.Api.Models;

// Resultados possíveis ao tentar pagar uma parcela.
public enum ResultadoPagamentoParcela
{
    Pago,
    EmprestimoNaoEncontrado,
    ParcelaNaoEncontrada,
    EmprestimoNaoAprovado,
    ParcelaJaPaga,
    ParcelaAnteriorPendente,
    SaldoInsuficiente,
    ContaInativa
}