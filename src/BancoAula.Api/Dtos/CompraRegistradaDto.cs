namespace BancoAula.Api.Dtos;

public record CompraRegistradaDto(
    int Id,
    int CartaoId,
    string Descricao,
    decimal Valor,
    DateTime DataCompra,
    bool Paga,
    decimal LimiteDisponivel
);