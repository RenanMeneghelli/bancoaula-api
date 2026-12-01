using BancoAula.Api.Dtos;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

public interface IAgenciaService
{
    Task<AgenciaDto> CriarAsync(CriarAgenciaDto dados);
    Task<AgenciaDto?> BuscarPorIdAsync(int id);
    Task<List<AgenciaDto>> ListarAsync();
}

public class AgenciaService(IAgenciaRepository repository) : IAgenciaService
{
    public async Task<AgenciaDto> CriarAsync(CriarAgenciaDto dados)
    {
        var agencia = new Agencia
        {
            Nome = dados.Nome.Trim(),
            Cidade = dados.Cidade.Trim()
        };

        await repository.AdicionarAsync(agencia);

        return new AgenciaDto(agencia.Id, agencia.Nome, agencia.Cidade);
    }

    public async Task<List<AgenciaDto>> ListarAsync()
    {
    var agencias = await repository.ListarAsync();

    return agencias
        .Select(agencia => new AgenciaDto(agencia.Id, agencia.Nome, agencia.Cidade))
        .ToList();
    }
    public async Task<AgenciaDto?> BuscarPorIdAsync(int id)
    {
        var agencia = await repository.BuscarPorIdAsync(id);

        return agencia is null
            ? null
            : new AgenciaDto(agencia.Id, agencia.Nome, agencia.Cidade);
    }
}