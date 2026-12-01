using BancoAula.Api.Dtos;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

public enum ResultadoExclusaoAgencia
{
    Excluida,
    NaoEncontrada,
    PossuiContas
}
public interface IAgenciaService
{
    Task<AgenciaDto> CriarAsync(SalvarAgenciaDto dados);
    Task<AgenciaDto?> BuscarPorIdAsync(int id);
    Task<List<AgenciaDto>> ListarAsync();
    Task<bool> AtualizarAsync(int id, SalvarAgenciaDto dados);
    Task<ResultadoExclusaoAgencia> ExcluirAsync(int id);
}

public class AgenciaService(IAgenciaRepository repository) : IAgenciaService
{
    public async Task<AgenciaDto> CriarAsync(SalvarAgenciaDto dados)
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

    public Task<bool> AtualizarAsync(int id, SalvarAgenciaDto dados)
    {
    return repository.AtualizarAsync(id, dados.Nome.Trim(), dados.Cidade.Trim());
    }

    public async Task<ResultadoExclusaoAgencia> ExcluirAsync(int id)
    {
    if (await repository.TentarExcluirAsync(id))
    {
        return ResultadoExclusaoAgencia.Excluida;
    }

    var agencia = await repository.BuscarPorIdAsync(id);

    return agencia is null
        ? ResultadoExclusaoAgencia.NaoEncontrada
        : ResultadoExclusaoAgencia.PossuiContas;
    }
}