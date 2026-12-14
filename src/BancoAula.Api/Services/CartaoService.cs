using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using BancoAula.Api.Dtos;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;
using BancoAula.Api.Exceptions;

namespace BancoAula.Api.Services;

// Resultados possíveis da emissão do cartão.
public enum SituacaoEmissaoCartao
{
    Emitido,
    ContaNaoEncontrada,
    ContaInativa,
    ContaNaoCorrente,
    CartaoAtivoExistente,
    LimiteInvalido,
    NomeInvalido,
    ConflitoDeEmissao
}

// Resultado que será enviado ao Controller.
public record ResultadoEmissaoCartao(
    SituacaoEmissaoCartao Situacao,
    CartaoDto? Cartao = null
);

// RF17 - Resultados possíveis do registro de uma compra.
public enum SituacaoCompraCartao
{
    Registrada,
    DadosInvalidos
}

public record ResultadoCompraCartao(
    SituacaoCompraCartao Situacao,
    CompraRegistradaDto? Compra = null
);

public interface ICartaoService
{
    Task<ResultadoEmissaoCartao> EmitirAsync(
        EmitirCartaoDto pedido);

    Task<ResultadoCompraCartao> RegistrarCompraAsync(
        int cartaoId,
        RegistrarCompraDto pedido);
}

public class CartaoService(ICartaoRepository repository) : ICartaoService
{
    private const int MaximoTentativas = 5;

    public async Task<ResultadoEmissaoCartao> EmitirAsync(
        EmitirCartaoDto pedido)
    {
        // 1. Valida o nome impresso.
        if (string.IsNullOrWhiteSpace(pedido.NomeImpresso))
            return new(SituacaoEmissaoCartao.NomeInvalido);

        // 2. Valida o limite e as casas decimais.
        if (pedido.Limite < 500m ||
            pedido.Limite > 20000m ||
            decimal.Round(pedido.Limite, 2) != pedido.Limite)
        {
            return new(SituacaoEmissaoCartao.LimiteInvalido);
        }

        // 3. Permite novas tentativas em caso de conflito.
        for (var tentativa = 1; tentativa <= MaximoTentativas; tentativa++)
        {
            await using var transacao =
                await repository.IniciarTransacaoAsync();

            // 4. Busca a conta vinculada.
            var conta = await repository
                .BuscarContaParaEmissaoAsync(pedido.ContaId);

            if (conta is null)
                return new(SituacaoEmissaoCartao.ContaNaoEncontrada);

            // 5. Verifica se a conta está ativa.
            if (!conta.Ativa)
                return new(SituacaoEmissaoCartao.ContaInativa);

            // 6. Permite emissão apenas para conta corrente.
            if (conta.Tipo != TipoConta.Corrente)
                return new(SituacaoEmissaoCartao.ContaNaoCorrente);

            // 7. Impede dois cartões ativos na mesma conta.
            if (await repository.PossuiCartaoAtivoAsync(conta.Id))
                return new(SituacaoEmissaoCartao.CartaoAtivoExistente);

            // 8. Gera um número de 16 dígitos.
            var numero = GerarNumeroCartao();

            if (await repository.NumeroExisteAsync(numero))
                continue;

            // 9. Cria o cartão.
            var cartao = new Cartao
            {
                ContaId = conta.Id,
                Numero = numero,
                NomeImpresso = pedido.NomeImpresso.Trim(),
                Limite = pedido.Limite,
                LimiteDisponivel = pedido.Limite,
                Status = StatusCartao.Ativo,
                DataEmissao = DateTime.UtcNow
            };

            // 10. Salva o cartão no banco.
            var cadastrado =
                await repository.TentarAdicionarAsync(cartao);

            if (!cadastrado)
                continue;

            // 11. Prepara a resposta com os últimos quatro dígitos.
            var resposta = CartaoDto.DeEntidade(cartao);

            // 12. Confirma a operação.
            await transacao.CommitAsync();

            return new(
                SituacaoEmissaoCartao.Emitido,
                resposta);
        }

        return new(SituacaoEmissaoCartao.ConflitoDeEmissao);
    }

    // RF17 - Registra uma compra no cartão de crédito.
    public async Task<ResultadoCompraCartao> RegistrarCompraAsync(
        int cartaoId,
        RegistrarCompraDto pedido)
    {
        // 1. Reutiliza as validações de descrição e valor do DTO.
        if (pedido is null ||
            !Validator.TryValidateObject(
                pedido,
                new ValidationContext(pedido),
                validationResults: null,
                validateAllProperties: true))
        {
            return new(SituacaoCompraCartao.DadosInvalidos);
        }

        // 2. Inicia a transação antes de consultar o limite disponível.
        await using var transacao =
            await repository.IniciarTransacaoAsync();

        var cartao = await repository.BuscarCartaoParaCompraAsync(cartaoId);

        // Verifica se o cartão existe.
            if (cartao is null)
            throw new CartaoNaoEncontradoException();

        // Verifica se o cartão está ativo.
            if (cartao.Status != StatusCartao.Ativo)
            throw new CartaoInativoException();

        // Verifica se existe limite disponível.
            if (pedido.Valor > cartao.LimiteDisponivel)
            throw new LimiteInsuficienteException();

        // 4. A compra entra na fatura em aberto.
        var compra = new CompraCartao
        {
            CartaoId = cartao.Id,
            Descricao = pedido.Descricao.Trim(),
            Valor = pedido.Valor,
            DataCompra = DateTime.UtcNow,
            Paga = false
        };

        // 5. O EF Core salva a compra e o novo limite na mesma transação.
        cartao.LimiteDisponivel -= compra.Valor;
        await repository.SalvarCompraAsync(compra);

        // 6. Após salvar, a compra já possui o ID gerado pelo banco.
        var resposta = new CompraRegistradaDto(
            compra.Id,
            compra.CartaoId,
            compra.Descricao,
            compra.Valor,
            compra.DataCompra,
            compra.Paga,
            cartao.LimiteDisponivel);

        await transacao.CommitAsync();

        return new(SituacaoCompraCartao.Registrada, resposta);
    }

    // Gera automaticamente o número do cartão de teste.
    private static string GerarNumeroCartao()
    {
        return RandomNumberGenerator.GetString(
            "0123456789", 16);
    }
}