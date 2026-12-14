using System.ComponentModel.DataAnnotations;

namespace BancoAula.Api.Dtos;

public class TransferenciaDto : IValidatableObject
{
    [Range(1, int.MaxValue, ErrorMessage = "Informe uma conta de origem válida.")]
    public int ContaOrigemId { get; init; }

    [Range(1, int.MaxValue, ErrorMessage = "Informe uma conta de destino válida.")]
    public int ContaDestinoId { get; init; }

    public decimal Valor { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ContaOrigemId == ContaDestinoId)
        {
            yield return new ValidationResult(
                "As contas de origem e destino devem ser diferentes.",
                new[] { nameof(ContaDestinoId) });
        }

        if (Valor <= 0m)
        {
            yield return new ValidationResult(
                "O valor da transferência deve ser maior que zero.",
                new[] { nameof(Valor) });
        }

        if (decimal.Round(Valor, 2) != Valor)
        {
            yield return new ValidationResult(
                "O valor da transferência deve ter no máximo duas casas decimais.",
                new[] { nameof(Valor) });
        }
    }
}