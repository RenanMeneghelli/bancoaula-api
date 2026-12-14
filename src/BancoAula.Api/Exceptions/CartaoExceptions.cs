namespace BancoAula.Api.Exceptions;

// Cartão não encontrado no banco de dados.
public sealed class CartaoNaoEncontradoException : Exception
{
}

// Cartão indisponível para compras.
public sealed class CartaoInativoException : Exception
{
}

// Valor da compra superior ao limite disponível.
public sealed class LimiteInsuficienteException : Exception
{
}