using BancoAula.Api.Dtos;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;
using BancoAula.Api.Repositories;

namespace BancoAula.Api.Services;

public interface IClienteService
{
    Task<ClienteDto?> CriarAsync(SalvarClienteDto dados);
    Task<ClienteDto?> BuscarPorIdAsync(int id);
    Task<List<ClienteDto>> ListarAsync();
    Task<ResultadoAtualizacaoCliente> AtualizarAsync(int id, SalvarClienteDto dados);

    
    Task<ResultadoExclusaoCliente> ExcluirAsync(int id);
}

public class ClienteService(IClienteRepository repository) : IClienteService
{
    public async Task<ClienteDto?> CriarAsync(SalvarClienteDto dados)
    {
        var cliente = new Cliente
        {
            Nome = dados.Nome.Trim(),
            Cpf = dados.Cpf,
            Email = dados.Email?.Trim() ?? string.Empty,
            Cidade = dados.Cidade?.Trim() ?? string.Empty
        };

        if (!await repository.TentarAdicionarAsync(cliente))
        {
            return null;
        }

        return ParaDto(cliente);
    }

    public async Task<ClienteDto?> BuscarPorIdAsync(int id)
    {
        var cliente = await repository.BuscarPorIdAsync(id);
        return cliente is null ? null : ParaDto(cliente);
    }

    private static ClienteDto ParaDto(Cliente cliente)
    {
        return new ClienteDto(
            cliente.Id, cliente.Nome, cliente.Cpf, cliente.Email, cliente.Cidade);
    }

    public async Task<List<ClienteDto>> ListarAsync()
    {
        var clientes = await repository.ListarAsync();
        return clientes.Select(ParaDto).ToList();
    }

    public Task<ResultadoAtualizacaoCliente> AtualizarAsync(int id, SalvarClienteDto dados)
    {
        var cliente = new Cliente
        {
            Id = id,
            Nome = dados.Nome.Trim(),
            Cpf = dados.Cpf,
            Email = dados.Email?.Trim() ?? string.Empty,
            Cidade = dados.Cidade?.Trim() ?? string.Empty
        };

        return repository.AtualizarAsync(cliente);
    }

    
    public Task<ResultadoExclusaoCliente> ExcluirAsync(int id)
    {
        return repository.ExcluirAsync(id);
    }
}