using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

public interface IContaService
{
    Task<(ResultadoCriacaoConta Resultado, ContaDto? Conta)> CriarAsync(CriarContaDto dados);

    // ALTERADO: a consulta por ID agora devolve os detalhes do titular e da agência.
    Task<ContaDetalheDto?> BuscarPorIdAsync(int id);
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

    // ALTERADO: o repositório já monta o ContaDetalheDto na consulta ao banco.
    public Task<ContaDetalheDto?> BuscarPorIdAsync(int id)
    {
        return repository.BuscarDetalhePorIdAsync(id);
    }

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