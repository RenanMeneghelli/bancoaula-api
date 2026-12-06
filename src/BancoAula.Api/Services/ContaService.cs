using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

public interface IContaService
{
    Task<(ResultadoCriacaoConta Resultado, ContaDto? Conta)> CriarAsync(CriarContaDto dados);
    Task<ContaDetalheDto?> BuscarPorIdAsync(int id);
        //Controller pode solicitar o encerramento pelo ID.
    Task<ResultadoEncerramentoConta> EncerrarAsync(int id);

    // NOVO: permite ao controller solicitar a listagem com filtros.
    Task<List<ContaDto>> ListarAsync(
        int? clienteId, int? agenciaId, TipoConta? tipo, bool? ativa);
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

    public Task<ContaDetalheDto?> BuscarPorIdAsync(int id)
    {
        return repository.BuscarDetalhePorIdAsync(id);
    }

    // repassa os quatro filtros ao repositório.
    public Task<List<ContaDto>> ListarAsync(
        int? clienteId, int? agenciaId, TipoConta? tipo, bool? ativa)
    {
        return repository.ListarAsync(clienteId, agenciaId, tipo, ativa);
    }

        // envia o ID ao repositório e devolve o resultado ao controller.
    public Task<ResultadoEncerramentoConta> EncerrarAsync(int id)
    {
        return repository.EncerrarAsync(id);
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