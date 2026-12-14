namespace BancoAula.Api.Dtos;

// Representa a resposta da solicitação de empréstimo.
public record EmprestimoSolicitadoDto(
    int Id,
    string Status,
    string? MotivoRecusa
);