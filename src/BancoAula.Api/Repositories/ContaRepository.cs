using BancoAula.Api.Data;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Repositories;

public interface IContaRepository
{
    Task<ResultadoCriacaoConta> CriarAsync(Conta conta);
    Task<Conta?> BuscarPorIdAsync(int id);
}

public class ContaRepository(BancoContext context) : IContaRepository
{
    public async Task<ResultadoCriacaoConta> CriarAsync(Conta conta)
    {
        context.Contas.Add(conta);

        try
        {
            await context.SaveChangesAsync();
            return ResultadoCriacaoConta.Criada;
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            context.Entry(conta).State = EntityState.Detached;
            return ResultadoCriacaoConta.NumeroDuplicado;
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 547 })
        {
            context.Entry(conta).State = EntityState.Detached;

            if (!await context.Clientes.AnyAsync(cliente => cliente.Id == conta.ClienteId))
            {
                return ResultadoCriacaoConta.ClienteNaoEncontrado;
            }

            if (!await context.Agencias.AnyAsync(agencia => agencia.Id == conta.AgenciaId))
            {
                return ResultadoCriacaoConta.AgenciaNaoEncontrada;
            }

            throw;
        } 
    } // Fecha CriarAsync. O próximo método começa abaixo.

    public Task<Conta?> BuscarPorIdAsync(int id)
    {
        return context.Contas
            .AsNoTracking()
            .SingleOrDefaultAsync(conta => conta.Id == id);
    } 
} 