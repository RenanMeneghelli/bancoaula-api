using System.ComponentModel.DataAnnotations;
using BancoAula.Api.Models;
using BancoAula.Api.Models.Entities;

namespace BancoAula.Api.Dtos;

// Dados que a API devolve ao consultar ou criar uma conta.
public record ContaDto(
    int Id,
    int ClienteId,
    int AgenciaId,
    string Numero,
    TipoConta Tipo,
    decimal Saldo,
    bool Ativa
);

// Dados que você envia pelo Swagger para abrir uma conta.
public record CriarContaDto(
    [Range(1, int.MaxValue)] int ClienteId,
    [Range(1, int.MaxValue)] int AgenciaId,
    [Required, StringLength(32)] string Numero,
    [Required, EnumDataType(typeof(TipoConta))] TipoConta? Tipo
);