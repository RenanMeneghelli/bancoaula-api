using System;
using System.Linq;
using System.Threading.Tasks;
using BancoAula.Api.Dtos;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

// Resultados possíveis da consulta da fatura.
public enum SituacaoConsultaFatura
{
    Consultada,
    CartaoNaoEncontrado,
    PeriodoInvalido
}

// Resultado que será enviado ao Controller.
public record ResultadoConsultaFatura(
    SituacaoConsultaFatura Situacao,
    FaturaCartaoDto? Fatura = null
);

// Interface do serviço de faturas.
public interface IFaturaService
{
    Task<ResultadoConsultaFatura> ConsultarAsync(
        int cartaoId,
        int mes,
        int ano);
}

// Implementação das regras de negócio da fatura.
public class FaturaService(IFaturaRepository repository)
    : IFaturaService
{
    public async Task<ResultadoConsultaFatura> ConsultarAsync(
        int cartaoId,
        int mes,
        int ano)
    {
        // 1. Valida o mês e o ano informados.
        // O período precisa permitir o cálculo do mês seguinte.
        if (mes < 1 || mes > 12 ||
            ano < 1 || ano > 9999 ||
            (ano == 9999 && mes == 12))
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

        // 3. Define o primeiro dia do mês consultado.
        var inicio = new DateTime(
            ano, mes, 1, 0, 0, 0, DateTimeKind.Utc);

        // 4. Define o primeiro dia do mês seguinte.
        var fimExclusivo = inicio.AddMonths(1);

        // 5. Busca as compras realizadas no período.
        var compras =
            await repository.ListarComprasDoPeriodoAsync(
                cartaoId,
                inicio,
                fimExclusivo);

        // 6. Calcula o valor total da fatura.
        var totalFatura = compras
            .Sum(compra => compra.Valor);

        // 7. Calcula o valor das compras já pagas.
        var totalPago = compras
            .Where(compra => compra.Paga)
            .Sum(compra => compra.Valor);

        // 8. Converte as compras em DTOs.
        var comprasDto = compras
            .Select(compra => new CompraFaturaDto(
                compra.Id,
                compra.Descricao,
                compra.Valor,
                compra.DataCompra,
                compra.Paga
            ))
            .ToList();

        // 9. Monta a fatura completa.
        var fatura = new FaturaCartaoDto(
            cartaoId,
            mes,
            ano,
            comprasDto,
            totalFatura,
            totalPago
        );

        // 10. Retorna a fatura com sucesso.
        return new ResultadoConsultaFatura(
            SituacaoConsultaFatura.Consultada,
            fatura);
    }
}