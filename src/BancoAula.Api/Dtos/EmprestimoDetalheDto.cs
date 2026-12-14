using BancoAula.Api.Models.Entities;

namespace BancoAula.Api.Dtos;

public record EmprestimoDetalheDto(
    int Id,
    int ClienteId,
    int ContaId,
    decimal ValorSolicitado,
    decimal TaxaJurosMensal,
    int QuantidadeParcelas,
    StatusEmprestimo Status,
    string? MotivoRecusa,
    DateTime DataSolicitacao,
    decimal ValorTotalAPagar,
    List<ParcelaDto> Parcelas
);

public record ParcelaDto(
    int Numero,
    decimal Valor,
    DateTime DataVencimento,
    StatusParcela Status,
    DateTime? DataPagamento
);