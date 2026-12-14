using BancoAula.Api.Dtos;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

// Resultados possíveis da consulta do extrato.
public enum SituacaoConsultaExtrato
{
    Consultado,
    PeriodoInvalido,
    ContaNaoEncontrada
}

// Resultado enviado ao Controller.
public record ResultadoConsultaExtrato(
    SituacaoConsultaExtrato Situacao,
    ExtratoDto? Extrato = null
);

// Contrato do serviço de extrato.
public interface IExtratoService
{
    Task<ResultadoConsultaExtrato> BuscarAsync(
        int contaId,
        DateTime? de,
        DateTime? ate,
        TipoTransacao? tipo);
}

// Implementação das regras de negócio do extrato.
public class ExtratoService(
    IExtratoRepository repository) : IExtratoService
{
    // RF10 - Consultar extrato bancário.
    public async Task<ResultadoConsultaExtrato> BuscarAsync(
        int contaId,
        DateTime? de,
        DateTime? ate,
        TipoTransacao? tipo)
    {
        // 1. Valida o período informado.
        if (de.HasValue &&
            ate.HasValue &&
            de.Value > ate.Value)
        {
            return new(
                SituacaoConsultaExtrato.PeriodoInvalido);
        }

        // 2. Consulta o extrato no Repository.
        var extrato = await repository.BuscarAsync(
            contaId,
            de,
            ate,
            tipo);

        // 3. Verifica se a conta existe.
        if (extrato is null)
        {
            return new(
                SituacaoConsultaExtrato.ContaNaoEncontrada);
        }

        // 4. Retorna o extrato consultado.
        return new(
            SituacaoConsultaExtrato.Consultado,
            extrato);
    }
}