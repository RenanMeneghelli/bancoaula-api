using BancoAula.Api.Data;
using BancoAula.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Repositories;

public interface IAgenciaRepository
{
    Task AdicionarAsync(Agencia agencia);
    Task<Agencia?> BuscarPorIdAsync(int id);
    Task<List<Agencia>> ListarAsync();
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
}