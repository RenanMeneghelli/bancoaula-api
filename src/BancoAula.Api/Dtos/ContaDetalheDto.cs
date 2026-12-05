using BancoAula.Api.Models.Entities;

namespace BancoAula.Api.Dtos;

// Resposta da consulta de uma conta por ID.
public record ContaDetalheDto(
    int Id,
    int ClienteId,
    int AgenciaId,
    string Numero,
    TipoConta Tipo,
    decimal Saldo,
    bool Ativa,
    ClienteDto Cliente,
    AgenciaDto Agencia
);