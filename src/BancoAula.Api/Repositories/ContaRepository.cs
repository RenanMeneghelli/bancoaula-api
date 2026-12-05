using BancoAula.Api.Data;
using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Repositories;

public interface IContaRepository
{
    Task<ResultadoCriacaoConta> CriarAsync(Conta conta);
    Task<Conta?> BuscarPorIdAsync(int id);
    Task<ContaDetalheDto?> BuscarDetalhePorIdAsync(int id);

    // NOVO: o serviço poderá pedir uma lista usando até quatro filtros.
    Task<List<ContaDto>> ListarAsync(
        int? clienteId, int? agenciaId, TipoConta? tipo, bool? ativa);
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
    }

    public Task<Conta?> BuscarPorIdAsync(int id)
    {
        return context.Contas
            .AsNoTracking()
            .SingleOrDefaultAsync(conta => conta.Id == id);
    }

    public Task<ContaDetalheDto?> BuscarDetalhePorIdAsync(int id)
    {
        var consulta =
            from conta in context.Contas
            join cliente in context.Clientes on conta.ClienteId equals cliente.Id
            join agencia in context.Agencias on conta.AgenciaId equals agencia.Id
            where conta.Id == id
            select new ContaDetalheDto(
                conta.Id,
                conta.ClienteId,
                conta.AgenciaId,
                conta.Numero,
                conta.Tipo,
                conta.Saldo,
                conta.Ativa,
                new ClienteDto(
                    cliente.Id,
                    cliente.Nome,
                    cliente.Cpf,
                    cliente.Email,
                    cliente.Cidade),
                new AgenciaDto(
                    agencia.Id,
                    agencia.Nome,
                    agencia.Cidade));

        return consulta.SingleOrDefaultAsync();
    }

    // NOVO: monta a consulta usando somente os filtros preenchidos.
    public Task<List<ContaDto>> ListarAsync(
        int? clienteId, int? agenciaId, TipoConta? tipo, bool? ativa)
    {
        var consulta = context.Contas.AsNoTracking();

        if (clienteId.HasValue)
        {
            consulta = consulta.Where(conta => conta.ClienteId == clienteId.Value);
        }

        if (agenciaId.HasValue)
        {
            consulta = consulta.Where(conta => conta.AgenciaId == agenciaId.Value);
        }

        if (tipo.HasValue)
        {
            consulta = consulta.Where(conta => conta.Tipo == tipo.Value);
        }

        if (ativa.HasValue)
        {
            consulta = consulta.Where(conta => conta.Ativa == ativa.Value);
        }

        return consulta
            .OrderBy(conta => conta.Id)
            .Select(conta => new ContaDto(
                conta.Id,
                conta.ClienteId,
                conta.AgenciaId,
                conta.Numero,
                conta.Tipo,
                conta.Saldo,
                conta.Ativa))
            .ToListAsync();
    } // Fim de ListarAsync.
} // Fim de ContaRepository.