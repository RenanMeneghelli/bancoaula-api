using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

public interface IContaService
{
    Task<(ResultadoCriacaoConta Resultado, ContaDto? Conta)> CriarAsync(CriarContaDto dados);

    // NOVO: permite ao controller consultar uma conta pelo ID.
    Task<ContaDto?> BuscarPorIdAsync(int id);
}

public class ContaService(IContaRepository repository) : IContaService
{
    public async Task<(ResultadoCriacaoConta Resultado, ContaDto? Conta)> CriarAsync(
        CriarContaDto dados)
    {
        var tipo = dados.Tipo ?? throw new ArgumentException(
            "Informe o tipo da conta.", nameof(dados));

        var conta = new Conta
        {
            ClienteId = dados.ClienteId,
            AgenciaId = dados.AgenciaId,
            Numero = dados.Numero.Trim(),
            Tipo = tipo,
            Saldo = 0m,
            Ativa = true
        };

        var resultado = await repository.CriarAsync(conta);

        if (resultado != ResultadoCriacaoConta.Criada)
        {
            return (resultado, null);
        }

        return (resultado, ParaDto(conta));
    }

    // NOVO: busca a conta e verifica se ela existe antes de montar a resposta.
    public async Task<ContaDto?> BuscarPorIdAsync(int id)
    {
        var conta = await repository.BuscarPorIdAsync(id);

        if (conta is null)
        {
            return null;
        }

        return ParaDto(conta);
    }

    // NOVO: a criação e a consulta usam a mesma conversão de Conta para ContaDto.
    private static ContaDto ParaDto(Conta conta)
    {
        return new ContaDto(
            conta.Id,
            conta.ClienteId,
            conta.AgenciaId,
            conta.Numero,
            conta.Tipo,
            conta.Saldo,
            conta.Ativa);
    }
}