using BancoAula.Api.Dtos;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

public enum ResultadoAnaliseEmprestimo
{
    ContaInvalida,
    RecusadoPorSaldoInsuficiente,
    Aprovado
}

public record ResultadoSolicitacaoEmprestimo(
    ResultadoAnaliseEmprestimo Analise,
    int? EmprestimoId,
    string? MotivoRecusa);

public interface IEmprestimoService
{
    Task<ResultadoAnaliseEmprestimo> AnalisarAsync(SolicitarEmprestimoDto pedido);
    Task<ResultadoSolicitacaoEmprestimo> SolicitarAsync(SolicitarEmprestimoDto pedido);
}

public class EmprestimoService(IEmprestimoRepository repository) : IEmprestimoService
{
    private const decimal PercentualMinimoDeSaldo = 0.10m;
    private const decimal TaxaMensal = 0.02m;

    public async Task<ResultadoAnaliseEmprestimo> AnalisarAsync(
        SolicitarEmprestimoDto pedido)
    {
        var contaValida = await repository.ContaAtivaDoClienteAsync(
            pedido.ContaId, pedido.ClienteId);

        if (!contaValida)
            return ResultadoAnaliseEmprestimo.ContaInvalida;

        var saldoTotal = await repository.SomarSaldosAtivosAsync(pedido.ClienteId);
        var saldoMinimo = pedido.ValorSolicitado * PercentualMinimoDeSaldo;

        if (saldoTotal < saldoMinimo)
            return ResultadoAnaliseEmprestimo.RecusadoPorSaldoInsuficiente;

        return ResultadoAnaliseEmprestimo.Aprovado;
    }

    public async Task<ResultadoSolicitacaoEmprestimo> SolicitarAsync(
        SolicitarEmprestimoDto pedido)
    {
        // A análise e a gravação fazem parte da mesma transação.
        await using var transacao = await repository.IniciarTransacaoAsync();

        var analise = await AnalisarAsync(pedido);

        if (analise == ResultadoAnaliseEmprestimo.ContaInvalida)
            return new ResultadoSolicitacaoEmprestimo(analise, null, null);

        if (analise == ResultadoAnaliseEmprestimo.RecusadoPorSaldoInsuficiente)
        {
            const string motivo =
                "O saldo total das contas ativas é inferior a 10% do valor solicitado.";

            var idRecusado = await repository.RegistrarRecusaAsync(pedido, motivo);
            await transacao.CommitAsync();

            return new ResultadoSolicitacaoEmprestimo(analise, idRecusado, motivo);
        }

        // Calcula a prestação fixa pela Tabela Price.
        decimal fatorAcumulado = 1m;

        for (var mes = 1; mes <= pedido.QuantidadeParcelas; mes++)
            fatorAcumulado *= 1m + TaxaMensal;

        var valorParcela = decimal.Round(
            pedido.ValorSolicitado * TaxaMensal / (1m - 1m / fatorAcumulado),
            2,
            MidpointRounding.AwayFromZero);

        // Grava o empréstimo, credita a conta e gera as parcelas.
        var idAprovado = await repository.RegistrarAprovacaoAsync(
            pedido, TaxaMensal, valorParcela);

        await transacao.CommitAsync();

        return new ResultadoSolicitacaoEmprestimo(analise, idAprovado, null);
    }
}