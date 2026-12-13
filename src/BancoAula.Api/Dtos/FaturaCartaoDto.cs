using System;
using System.Collections.Generic;

namespace BancoAula.Api.Dtos;

// Representa cada compra individual da fatura.
public record CompraFaturaDto(
    int Id,
    string Descricao,
    decimal Valor,
    DateTime DataCompra,
    bool Paga
);

// Representa a fatura completa do cartão.
public record FaturaCartaoDto(
    int CartaoId,
    int Mes,
    int Ano,
    IReadOnlyList<CompraFaturaDto> Compras,
    decimal TotalFatura,
    decimal TotalPago
)
{
    // Calcula automaticamente o valor em aberto.
    public decimal TotalEmAberto => TotalFatura - TotalPago;
}