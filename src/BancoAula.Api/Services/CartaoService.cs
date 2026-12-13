using System.Security.Cryptography;
using BancoAula.Api.Dtos;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;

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

public interface ICartaoService
{
    Task<ResultadoEmissaoCartao> EmitirAsync(
        EmitirCartaoDto pedido);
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

    // Gera automaticamente o número do cartão de teste.
    private static string GerarNumeroCartao()
    {
        return RandomNumberGenerator.GetString(
            "0123456789", 16);
    }
}