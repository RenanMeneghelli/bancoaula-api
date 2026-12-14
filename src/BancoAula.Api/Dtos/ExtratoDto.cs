using BancoAula.Api.Models.Entities;

namespace BancoAula.Api.Dtos;

public record ExtratoDto(
    int ContaId,
    decimal SaldoAtual,
    List<MovimentacaoExtratoDto> Movimentacoes
);

public record MovimentacaoExtratoDto(
    int Id,
    DateTime DataHora,
    TipoTransacao Tipo,
    decimal Valor,
    string Descricao
);