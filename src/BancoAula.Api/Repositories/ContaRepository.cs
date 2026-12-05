using BancoAula.Api.Data;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Repositories;

// A interface declara o método que o serviço poderá chamar.
public interface IContaRepository
{
    Task<ResultadoCriacaoConta> CriarAsync(Conta conta);
}

// A classe implementa a gravação da conta no banco.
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
            // O banco recusou um número de conta duplicado.
            context.Entry(conta).State = EntityState.Detached;
            return ResultadoCriacaoConta.NumeroDuplicado;
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 547 })
        {
            // A gravação falhou. Verificamos se falta o cliente ou a agência.
            context.Entry(conta).State = EntityState.Detached;

            if (!await context.Clientes.AnyAsync(cliente => cliente.Id == conta.ClienteId))
            {
                return ResultadoCriacaoConta.ClienteNaoEncontrado;
            }

            if (!await context.Agencias.AnyAsync(agencia => agencia.Id == conta.AgenciaId))
            {
                return ResultadoCriacaoConta.AgenciaNaoEncontrada;
            }

            // Se ambos existem, preservamos o erro original para diagnóstico.
            throw;
        }
    }
}