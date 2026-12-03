using System.ComponentModel.DataAnnotations;

namespace BancoAula.Api.Dtos;

public class SalvarClienteDto
{
    [Required]
    public string Nome { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^[0-9]{11}$", ErrorMessage = "Informe o CPF com 11 dígitos.")]
    public string Cpf { get; set; } = string.Empty;

    [EmailAddress]
    public string? Email { get; set; }

    public string? Cidade { get; set; }
}

public record ClienteDto(int Id, string Nome, string Cpf, string Email, string Cidade);