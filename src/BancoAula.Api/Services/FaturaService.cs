using System;
using System.Linq;
using System.Threading.Tasks;
using BancoAula.Api.Dtos;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

// ==========================================
// RF18 - RESULTADOS DA CONSULTA
// ==========================================

public enum SituacaoConsultaFatura
{
    Consultada,
    CartaoNaoEncontrado,
    PeriodoInvalido
}

public record ResultadoConsultaFatura(
    SituacaoConsultaFatura Situacao,
    FaturaCartaoDto? Fatura = null
);

// ==========================================
// RF19 - RESULTADOS DO PAGAMENTO
// ==========================================

public enum SituacaoPagamentoFatura
{
    Paga,
    CartaoNaoEncontrado,
    ContaNaoEncontrada,
    ContaInativa,
    PeriodoInvalido,
    SemValorEmAberto,
    SaldoInsuficiente,
    LimiteInconsistente
}

// ==========================================
// INTERFACE DO SERVICE
// ==========================================

public interface IFaturaService
{
    // RF18 - Consultar fatura.
    Task<ResultadoConsultaFatura> ConsultarAsync(
        int cartaoId,
        int mes,
        int ano);

    // RF19 - Pagar fatura.
    Task<SituacaoPagamentoFatura> PagarAsync(
        int cartaoId,
        PagarFaturaDto pedido);
}

// ==========================================
// IMPLEMENTAÇÃO DO SERVICE
// ==========================================

public class FaturaService(IFaturaRepository repository)
    : IFaturaService
{
    // ==========================================
    // RF18 - CONSULTAR FATURA
    // ==========================================

    public async Task<ResultadoConsultaFatura> ConsultarAsync(
        int cartaoId,
        int mes,
        int ano)
    {
        // 1. Valida o período.
        if (!PeriodoValido(mes, ano))
        {
            return new ResultadoConsultaFatura(
                SituacaoConsultaFatura.PeriodoInvalido);
        }

        // 2. Verifica se o cartão existe.
        var cartaoExiste =
            await repository.CartaoExisteAsync(cartaoId);

        if (!cartaoExiste)
        {
            return new ResultadoConsultaFatura(
                SituacaoConsultaFatura.CartaoNaoEncontrado);
        }

        // 3. Define o período da consulta.
        var inicio = new DateTime(
            ano, mes, 1, 0, 0, 0, DateTimeKind.Utc);

        var fimExclusivo = inicio.AddMonths(1);

        // 4. Busca as compras realizadas no período.
        var compras =
            await repository.ListarComprasDoPeriodoAsync(
                cartaoId,
                inicio,
                fimExclusivo);

        // 5. Calcula o valor total da fatura.
        var totalFatura = compras
            .Sum(compra => compra.Valor);

        // 6. Calcula o valor já pago.
        var totalPago = compras
            .Where(compra => compra.Paga)
            .Sum(compra => compra.Valor);

        // 7. Converte as compras em DTOs.
        var comprasDto = compras
            .Select(compra => new CompraFaturaDto(
                compra.Id,
                compra.Descricao,
                compra.Valor,
                compra.DataCompra,
                compra.Paga
            ))
            .ToList();

        // 8. Monta a fatura completa.
        var fatura = new FaturaCartaoDto(
            cartaoId,
            mes,
            ano,
            comprasDto,
            totalFatura,
            totalPago
        );

        // 9. Retorna a fatura.
        return new ResultadoConsultaFatura(
            SituacaoConsultaFatura.Consultada,
            fatura);
    }

    // ==========================================
    // RF19 - PAGAR FATURA
    // ==========================================

    public async Task<SituacaoPagamentoFatura> PagarAsync(
        int cartaoId,
        PagarFaturaDto pedido)
    {
        // 1. Valida o mês e o ano.
        if (pedido is null ||
            !PeriodoValido(pedido.Mes, pedido.Ano))
        {
            return SituacaoPagamentoFatura.PeriodoInvalido;
        }

        // 2. Define o período da fatura.
        var inicio = new DateTime(
            pedido.Ano,
            pedido.Mes,
            1, 0, 0, 0,
            DateTimeKind.Utc);

        var fimExclusivo = inicio.AddMonths(1);

        // 3. Inicia a transação no banco de dados.
        await using var transacao =
            await repository.IniciarTransacaoAsync();

        // 4. Busca o cartão com bloqueio para atualização.
        var cartao =
            await repository.BuscarCartaoParaPagamentoAsync(
                cartaoId);

        if (cartao is null)
        {
            return SituacaoPagamentoFatura.CartaoNaoEncontrado;
        }

        // 5. Busca somente as compras pendentes.
        var comprasPendentes =
            await repository.ListarComprasPendentesAsync(
                cartaoId,
                inicio,
                fimExclusivo);

        // 6. Calcula o valor devido.
        var valorPagamento = comprasPendentes
            .Sum(compra => compra.Valor);

        // 7. Impede o pagamento de uma fatura sem dívida.
        if (valorPagamento <= 0m)
        {
            return SituacaoPagamentoFatura.SemValorEmAberto;
        }

        // 8. Busca a conta bancária vinculada ao cartão.
        var conta =
            await repository.BuscarContaParaPagamentoAsync(
                cartao.ContaId);

        if (conta is null)
        {
            return SituacaoPagamentoFatura.ContaNaoEncontrada;
        }

        // 9. Verifica se a conta está ativa.
        if (!conta.Ativa)
        {
            return SituacaoPagamentoFatura.ContaInativa;
        }

        // 10. Verifica se existe saldo suficiente.
        if (conta.Saldo < valorPagamento)
        {
            return SituacaoPagamentoFatura.SaldoInsuficiente;
        }

        // 11. Calcula o novo limite disponível.
        var novoLimite =
            cartao.LimiteDisponivel + valorPagamento;

        // Impede que o limite disponível ultrapasse o contratado.
        if (novoLimite > cartao.Limite)
        {
            return SituacaoPagamentoFatura.LimiteInconsistente;
        }

        // 12. Debita o valor da conta bancária.
        conta.Saldo -= valorPagamento;

        // 13. Restitui o limite do cartão.
        cartao.LimiteDisponivel = novoLimite;

        // 14. Marca todas as compras pendentes como pagas.
        foreach (var compra in comprasPendentes)
        {
            compra.Paga = true;
        }

        // 15. Cria a movimentação do extrato bancário.
        var pagamento = new Transacao
        {
            ContaId = conta.Id,
            Tipo = TipoTransacao.PagamentoFatura,
            Valor = valorPagamento,
            DataHora = DateTime.UtcNow,
            Descricao =
                $"Pagamento da fatura {pedido.Mes:D2}/{pedido.Ano:D4} do cartão {cartao.Id}"
        };

        // 16. Salva todas as alterações.
        await repository.SalvarPagamentoAsync(pagamento);

        // 17. Confirma definitivamente a operação.
        await transacao.CommitAsync();

        // 18. Retorna sucesso.
        return SituacaoPagamentoFatura.Paga;
    }

    // ==========================================
    // MÉTODO AUXILIAR DE VALIDAÇÃO
    // ==========================================

    private static bool PeriodoValido(int mes, int ano)
    {
        return mes >= 1 &&
               mes <= 12 &&
               ano >= 1 &&
               ano <= 9999 &&
               !(ano == 9999 && mes == 12);
    }
}