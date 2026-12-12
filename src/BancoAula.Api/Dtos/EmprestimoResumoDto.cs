using BancoAula.Api.Models.Entities;

namespace BancoAula.Api.Dtos;

public record EmprestimoResumoDto(
    int Id,
    int ClienteId,
    int ContaId,
    decimal ValorSolicitado,
    int QuantidadeParcelas,
    StatusEmprestimo Status,
    string? MotivoRecusa,
    DateTime DataSolicitacao
);