using BancoAula.Api.Dtos;
using BancoAula.Api.Repositories;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Models;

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

    // RF14 - Pagamento de parcela.
    Task<ResultadoPagamentoParcela> PagarParcelaAsync(
        int emprestimoId,
        int numero);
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

    // RF14 - Realizar pagamento de parcela.
public async Task<ResultadoPagamentoParcela> PagarParcelaAsync(
    int emprestimoId,
    int numero)
{
    // Inicia uma transação para garantir a integridade da operação.
    await using var transacao =
        await repository.IniciarTransacaoAsync();

    // 1. Busca o empréstimo.
    var emprestimo =
        await repository.BuscarParaPagamentoAsync(emprestimoId);

    if (emprestimo is null)
        return ResultadoPagamentoParcela.EmprestimoNaoEncontrado;

    // 2. Verifica se o empréstimo foi aprovado.
    if (emprestimo.Status != StatusEmprestimo.Aprovado)
        return ResultadoPagamentoParcela.EmprestimoNaoAprovado;

    // 3. Busca todas as parcelas.
    var parcelas =
        await repository.BuscarParcelasAsync(emprestimoId);

    // 4. Localiza a parcela solicitada.
    var parcela = parcelas.SingleOrDefault(
        p => p.Numero == numero);

    if (parcela is null)
        return ResultadoPagamentoParcela.ParcelaNaoEncontrada;

    // 5. Impede pagamento duplicado.
    if (parcela.Status == StatusParcela.Paga)
        return ResultadoPagamentoParcela.ParcelaJaPaga;

    // 6. Verifica se existem parcelas anteriores pendentes.
    var anteriorPendente = parcelas.Any(p =>
        p.Numero < numero &&
        p.Status == StatusParcela.Pendente);

    if (anteriorPendente)
        return ResultadoPagamentoParcela.ParcelaAnteriorPendente;

    // 7. Busca a conta vinculada ao empréstimo.
    var conta = await repository.BuscarContaParaPagamentoAsync(
        emprestimo.ContaId);

    if (conta is null || !conta.Ativa)
        return ResultadoPagamentoParcela.ContaInativa;

    // 8. Verifica se existe saldo suficiente.
    if (conta.Saldo < parcela.Valor)
        return ResultadoPagamentoParcela.SaldoInsuficiente;

    var agora = DateTime.UtcNow;

    // 9. Debita o valor da conta.
    conta.Saldo -= parcela.Valor;

    // 10. Marca a parcela como paga.
    parcela.Status = StatusParcela.Paga;
    parcela.DataPagamento = agora;

    // 11. Verifica se todas as parcelas foram pagas.
    if (parcelas.All(p => p.Status == StatusParcela.Paga))
    {
        emprestimo.Status = StatusEmprestimo.Quitado;
    }

    // 12. Cria o registro para o extrato bancário.
    var movimentacao = new Transacao
    {
        ContaId = conta.Id,
        Tipo = TipoTransacao.PagamentoParcela,
        Valor = parcela.Valor,
        DataHora = agora,
        Descricao =
            $"Pagamento da parcela {numero} do empréstimo {emprestimoId}"
    };

    // 13. Salva as alterações no banco.
    await repository.RegistrarPagamentoAsync(movimentacao);

    // 14. Confirma toda a operação.
    await transacao.CommitAsync();

    return ResultadoPagamentoParcela.Pago;
}
}