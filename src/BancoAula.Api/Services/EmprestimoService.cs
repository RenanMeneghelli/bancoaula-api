using BancoAula.Api.Dtos;
using BancoAula.Api.Repositories;
using BancoAula.Api.Models.Entities;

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

    Task<EmprestimoDetalheDto?> BuscarPorIdAsync(int id);
    Task<List<EmprestimoResumoDto>> ListarAsync(
    int? clienteId,
    StatusEmprestimo? status);
}

public class EmprestimoService(IEmprestimoRepository repository) : IEmprestimoService
{
    private const decimal PercentualMinimoDeSaldo = 0.10m;
    private const decimal TaxaMensal = 0.02m;

    // Analisa se o cliente pode receber o empréstimo.
    public async Task<ResultadoAnaliseEmprestimo> AnalisarAsync(
        SolicitarEmprestimoDto pedido)
    {
        var contaValida = await repository.ContaAtivaDoClienteAsync(
            pedido.ContaId, pedido.ClienteId);

        if (!contaValida)
            return ResultadoAnaliseEmprestimo.ContaInvalida;

        var saldoTotal = await repository.SomarSaldosAtivosAsync(
            pedido.ClienteId);

        var saldoMinimo = pedido.ValorSolicitado * PercentualMinimoDeSaldo;

        if (saldoTotal < saldoMinimo)
            return ResultadoAnaliseEmprestimo.RecusadoPorSaldoInsuficiente;

        return ResultadoAnaliseEmprestimo.Aprovado;
    }

    // Solicita e registra o empréstimo.
    public async Task<ResultadoSolicitacaoEmprestimo> SolicitarAsync(
        SolicitarEmprestimoDto pedido)
    {
        // Inicia a transação no banco de dados.
        await using var transacao = await repository.IniciarTransacaoAsync();

        var analise = await AnalisarAsync(pedido);

        // Verifica se a conta é válida.
        if (analise == ResultadoAnaliseEmprestimo.ContaInvalida)
            return new ResultadoSolicitacaoEmprestimo(analise, null, null);

        // Registra empréstimos recusados.
        if (analise == ResultadoAnaliseEmprestimo.RecusadoPorSaldoInsuficiente)
        {
            const string motivo =
                "O saldo total das contas ativas é inferior a 10% do valor solicitado.";

            var idRecusado = await repository.RegistrarRecusaAsync(
                pedido, motivo);

            await transacao.CommitAsync();

            return new ResultadoSolicitacaoEmprestimo(
                analise, idRecusado, motivo);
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

        // Confirma a transação.
        await transacao.CommitAsync();

        return new ResultadoSolicitacaoEmprestimo(
            analise, idAprovado, null);
    }

    // Consulta o empréstimo pelo ID.
        // Consulta o empréstimo pelo ID.
    public Task<EmprestimoDetalheDto?> BuscarPorIdAsync(int id)
    {
        return repository.BuscarPorIdAsync(id);
    }

    // NOVO: lista empréstimos com filtros opcionais.
    public Task<List<EmprestimoResumoDto>> ListarAsync(
        int? clienteId,
        StatusEmprestimo? status)
    {
        return repository.ListarAsync(clienteId, status);
    }
}