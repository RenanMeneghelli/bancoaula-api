using BancoAula.Api.Data;
using BancoAula.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace BancoAula.Api.Repositories;

public interface IAgenciaRepository
{
    Task AdicionarAsync(Agencia agencia);
    Task<Agencia?> BuscarPorIdAsync(int id);
    Task<List<Agencia>> ListarAsync();
    Task<bool> AtualizarAsync(int id, string nome, string cidade);
    Task<bool> TentarExcluirAsync(int id);
}

public class AgenciaRepository(BancoContext context) : IAgenciaRepository
{
    public async Task AdicionarAsync(Agencia agencia)
    {
        context.Agencias.Add(agencia);
        await context.SaveChangesAsync();
    }

    public Task<Agencia?> BuscarPorIdAsync(int id)
    {
        return context.Agencias.AsNoTracking()
            .SingleOrDefaultAsync(agencia => agencia.Id == id);
    }

    public Task<List<Agencia>> ListarAsync()
    {
        return context.Agencias.AsNoTracking()
        .OrderBy(agencia => agencia.Id)
        .ToListAsync();
    }

    public async Task<bool> AtualizarAsync(int id, string nome, string cidade)
    {
    var linhasAfetadas = await context.Agencias
        .Where(agencia => agencia.Id == id)
        .ExecuteUpdateAsync(colunas => colunas
            .SetProperty(agencia => agencia.Nome, nome)
            .SetProperty(agencia => agencia.Cidade, cidade));

    return linhasAfetadas > 0;
    }

    public async Task<bool> TentarExcluirAsync(int id)
    {
    const int ConflitoDeRestricaoSqlServer = 547;

    try
    {
        var linhasExcluidas = await context.Agencias
            .Where(agencia => agencia.Id == id &&
                !context.Contas.Any(conta => conta.AgenciaId == agencia.Id))
            .ExecuteDeleteAsync();

        return linhasExcluidas > 0;
    }
    catch (SqlException ex) when (ex.Number == ConflitoDeRestricaoSqlServer)
    {
        return false;
    }
    }
}