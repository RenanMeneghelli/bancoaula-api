using System.ComponentModel.DataAnnotations;

namespace BancoAula.Api.Dtos;

public class SaqueDto : IValidatableObject
{
    public decimal Valor { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Valor <= 0m)
        {
            yield return new ValidationResult(
                "O valor do saque deve ser maior que zero.",
                new[] { nameof(Valor) });
        }

        if (decimal.Round(Valor, 2) != Valor)
        {
            yield return new ValidationResult(
                "O valor do saque deve ter no máximo duas casas decimais.",
                new[] { nameof(Valor) });
        }
    }
}