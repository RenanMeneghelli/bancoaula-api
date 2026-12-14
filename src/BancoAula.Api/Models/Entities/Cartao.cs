namespace BancoAula.Api.Models.Entities;

public class Cartao
{
    public int Id { get; set; }
    public int ContaId { get; set; }
    public string Numero { get; set; } = string.Empty;
    public string NomeImpresso { get; set; } = string.Empty;
    public decimal Limite { get; set; }
    public decimal LimiteDisponivel { get; set; }
    public StatusCartao Status { get; set; } = StatusCartao.Ativo;
    public DateTime DataEmissao { get; set; }
}