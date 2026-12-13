using System.ComponentModel.DataAnnotations;

namespace BancoAula.Api.Dtos;

public class RegistrarCompraDto : IValidatableObject
{
    // Descrição da compra realizada pelo cliente
    [Required(ErrorMessage = "A descrição da compra é obrigatória.")]
    public string Descricao { get; set; } = string.Empty;

    // Valor monetário da compra
    public decimal Valor { get; set; }

    // Valida o valor informado
    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (Valor <= 0)
        {
            yield return new ValidationResult(
                "O valor da compra deve ser maior que zero.",
                new[] { nameof(Valor) });
        }
        else if (decimal.Round(Valor, 2) != Valor)
        {
            yield return new ValidationResult(
                "O valor deve possuir no máximo duas casas decimais.",
                new[] { nameof(Valor) });
        }
    }
}