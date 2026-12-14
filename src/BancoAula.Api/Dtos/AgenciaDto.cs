using System.ComponentModel.DataAnnotations;

namespace BancoAula.Api.Dtos;

public class SalvarAgenciaDto
{
    [Required]
    public string Nome { get; set; } = string.Empty;

    [Required]
    public string Cidade { get; set; } = string.Empty;
}

public record AgenciaDto(int Id, string Nome, string Cidade);