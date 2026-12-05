using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

// O controller chama este método para abrir uma conta.
public interface IContaService
{
    Task<(ResultadoCriacaoConta Resultado, ContaDto? Conta)> CriarAsync(CriarContaDto dados);
}

public class ContaService(IContaRepository repository) : IContaService
{
    public async Task<(ResultadoCriacaoConta Resultado, ContaDto? Conta)> CriarAsync(
        CriarContaDto dados)
    {
        // O tipo é obrigatório no DTO. Corrente é uma escolha válida de valor zero.
        var tipo = dados.Tipo ?? throw new ArgumentException(
            "Informe o tipo da conta.", nameof(dados));

        var conta = new Conta
        {
            ClienteId = dados.ClienteId,
            AgenciaId = dados.AgenciaId,
            Numero = dados.Numero.Trim(),
            Tipo = tipo,
            Saldo = 0m,
            Ativa = true
        };

        var resultado = await repository.CriarAsync(conta);

        if (resultado != ResultadoCriacaoConta.Criada)
        {
            return (resultado, null);
        }

        // Após a gravação, conta.Id contém o ID gerado pelo banco.
        var contaDto = new ContaDto(
            conta.Id,
            conta.ClienteId,
            conta.AgenciaId,
            conta.Numero,
            conta.Tipo,
            conta.Saldo,
            conta.Ativa);

        return (resultado, contaDto);
    }
}