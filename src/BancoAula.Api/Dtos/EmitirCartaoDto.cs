using System.ComponentModel.DataAnnotations;

namespace BancoAula.Api.Dtos;

public class EmitirCartaoDto
{
    // Identificação da conta vinculada ao cartão.
    [Range(1, int.MaxValue,
        ErrorMessage = "Informe uma conta válida.")]
    public int ContaId { get; set; }

    // Nome que será impresso no cartão.
    [Required(ErrorMessage = "O nome impresso é obrigatório.")]
    public string NomeImpresso { get; set; } = string.Empty;

    // Limite de crédito solicitado.
    [Range(typeof(decimal), "500", "20000",
        ErrorMessage = "O limite deve estar entre R$ 500,00 e R$ 20.000,00.")]
    public decimal Limite { get; set; }
}