using BancoAula.Api.Data;
using BancoAula.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Repositories;

public interface IAgenciaRepository
{
    Task AdicionarAsync(Agencia agencia);
    Task<Agencia?> BuscarPorIdAsync(int id);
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
}