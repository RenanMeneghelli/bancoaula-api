using BancoAula.Api.Models.Entities;

namespace BancoAula.Api.Dtos;

public record CartaoDto(
    int Id,
    int ContaId,
    string UltimosQuatroDigitos,
    string NomeImpresso,
    decimal Limite,
    decimal LimiteDisponivel,
    string Status,
    DateTime DataEmissao
)
{
    // Converte a entidade em uma resposta para a API.
    public static CartaoDto DeEntidade(Cartao cartao)
    {
        return new CartaoDto(
            cartao.Id,
            cartao.ContaId,
            cartao.Numero[^4..],
            cartao.NomeImpresso,
            cartao.Limite,
            cartao.LimiteDisponivel,
            cartao.Status.ToString(),
            cartao.DataEmissao
        );
    }
}