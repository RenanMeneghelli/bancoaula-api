using System.ComponentModel.DataAnnotations;

namespace BancoAula.Api.Dtos;

// Dados necessários para solicitar o pagamento da fatura.
public class PagarFaturaDto
{
    // Mês de referência da fatura.
    [Range(1, 12,
        ErrorMessage = "O mês deve estar entre 1 e 12.")]
    public int Mes { get; set; }

    // Ano de referência da fatura.
    [Range(1, 9999,
        ErrorMessage = "O ano informado é inválido.")]
    public int Ano { get; set; }
}