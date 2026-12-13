using BancoAula.Api.Data;
using BancoAula.Api.Models.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace BancoAula.Api.Repositories;

public interface ICartaoRepository
{
    Task<IDbContextTransaction> IniciarTransacaoAsync();

    Task<Conta?> BuscarContaParaEmissaoAsync(int contaId);

    Task<bool> PossuiCartaoAtivoAsync(int contaId);

    Task<bool> NumeroExisteAsync(string numero);

    Task<bool> TentarAdicionarAsync(Cartao cartao);

    // Buscar o cartão para registrar uma compra
    Task<Cartao?> BuscarCartaoParaCompraAsync(int cartaoId);

    // Salvar a compra e atualizar o limite disponível
    Task SalvarCompraAsync(CompraCartao compra);
}

public class CartaoRepository(BancoContext context) : ICartaoRepository
{   
    // Busca o cartão e protege a operação
// contra compras simultâneas.
    public async Task<Cartao?> BuscarCartaoParaCompraAsync(int cartaoId)
    {
    return await context.Set<Cartao>()
        .FromSqlInterpolated(
            $"SELECT * FROM [Cartoes] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {cartaoId}")
        .AsTracking()
        .SingleOrDefaultAsync();
    }

// Registra a compra e salva a alteração
// do limite disponível do cartão.
    public async Task SalvarCompraAsync(CompraCartao compra)
    {
    context.Set<CompraCartao>().Add(compra);

    await context.SaveChangesAsync();
    }
    // Inicia uma transação no banco de dados.
    public Task<IDbContextTransaction> IniciarTransacaoAsync()
    {
        return context.Database.BeginTransactionAsync();
    }

    // Busca a conta e reserva o registro durante a emissão.
    public Task<Conta?> BuscarContaParaEmissaoAsync(int contaId)
    {
        return context.Contas
            .FromSqlInterpolated(
                $"SELECT * FROM [Contas] WITH (UPDLOCK, HOLDLOCK) WHERE [Id] = {contaId}")
            .AsNoTracking()
            .SingleOrDefaultAsync();
    }

    // Verifica se a conta já possui um cartão ativo.
    public Task<bool> PossuiCartaoAtivoAsync(int contaId)
    {
        return context.Set<Cartao>()
            .AnyAsync(c =>
                c.ContaId == contaId &&
                c.Status == StatusCartao.Ativo);
    }

    // Verifica se o número gerado já existe.
    public Task<bool> NumeroExisteAsync(string numero)
    {
        return context.Set<Cartao>()
            .AnyAsync(c => c.Numero == numero);
    }

    // Cadastra o cartão no banco de dados.
    public async Task<bool> TentarAdicionarAsync(Cartao cartao)
    {
        context.Set<Cartao>().Add(cartao);

        try
        {
            await context.SaveChangesAsync();

            return true;
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException
                { Number: 2601 or 2627 })
        {
            // Trata conflitos de valores únicos.
            context.Entry(cartao).State = EntityState.Detached;

            return false;
        }
    }
}