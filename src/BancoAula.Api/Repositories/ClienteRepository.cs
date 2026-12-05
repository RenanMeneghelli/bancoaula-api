using BancoAula.Api.Data;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Repositories;

public interface IClienteRepository
{
    Task<bool> TentarAdicionarAsync(Cliente cliente);
    Task<Cliente?> BuscarPorIdAsync(int id);
    Task<List<Cliente>> ListarAsync();
    Task<ResultadoAtualizacaoCliente> AtualizarAsync(Cliente cliente);
    Task<ResultadoExclusaoCliente> ExcluirAsync(int id);
}

public class ClienteRepository(BancoContext context) : IClienteRepository
{
    public async Task<bool> TentarAdicionarAsync(Cliente cliente)
    {
        context.Clientes.Add(cliente);

        try
        {
            await context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            context.Entry(cliente).State = EntityState.Detached;
            return false;
        }
    }

    public Task<Cliente?> BuscarPorIdAsync(int id)
    {
        return context.Clientes.AsNoTracking()
            .SingleOrDefaultAsync(cliente => cliente.Id == id);
    }

    public Task<List<Cliente>> ListarAsync()
    {
        return context.Clientes.AsNoTracking()
            .OrderBy(cliente => cliente.Id)
            .ToListAsync();
    }

    public async Task<ResultadoAtualizacaoCliente> AtualizarAsync(Cliente cliente)
    {
        try
        {
            var linhasAfetadas = await context.Clientes
                .Where(c => c.Id == cliente.Id)
                .ExecuteUpdateAsync(colunas => colunas
                    .SetProperty(c => c.Nome, cliente.Nome)
                    .SetProperty(c => c.Cpf, cliente.Cpf)
                    .SetProperty(c => c.Email, cliente.Email)
                    .SetProperty(c => c.Cidade, cliente.Cidade));

            return linhasAfetadas > 0
                ? ResultadoAtualizacaoCliente.Atualizado
                : ResultadoAtualizacaoCliente.NaoEncontrado;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return ResultadoAtualizacaoCliente.CpfDuplicado;
        }
    } // Aqui termina o método AtualizarAsync.

    public async Task<ResultadoExclusaoCliente> ExcluirAsync(int id)
    {
        try
        {
            var linhasAfetadas = await context.Clientes
                .Where(cliente => cliente.Id == id)
                .Where(cliente => !context.Contas.Any(conta => conta.ClienteId == cliente.Id))
                .ExecuteDeleteAsync();

            if (linhasAfetadas > 0)
            {
                return ResultadoExclusaoCliente.Excluido;
            }

            var clienteExiste = await context.Clientes
                .AnyAsync(cliente => cliente.Id == id);

            return clienteExiste
                ? ResultadoExclusaoCliente.PossuiVinculos
                : ResultadoExclusaoCliente.NaoEncontrado;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return ResultadoExclusaoCliente.PossuiVinculos;
        }
    } // Aqui termina o método ExcluirAsync.
} // Aqui termina a classe ClienteRepository.