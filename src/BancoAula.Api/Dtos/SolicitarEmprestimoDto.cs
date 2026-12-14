using System.ComponentModel.DataAnnotations;

namespace BancoAula.Api.Dtos;

public class SolicitarEmprestimoDto
{
    public int ClienteId { get; set; }

    // Conta que receberá o dinheiro se o empréstimo for aprovado.
    public int ContaId { get; set; }

    [Range(typeof(decimal), "500", "50000",
        ErrorMessage = "O valor solicitado deve estar entre R$ 500,00 e R$ 50.000,00.")]
    public decimal ValorSolicitado { get; set; }

    [Range(6, 48,
        ErrorMessage = "A quantidade de parcelas deve estar entre 6 e 48.")]
    public int QuantidadeParcelas { get; set; }
}