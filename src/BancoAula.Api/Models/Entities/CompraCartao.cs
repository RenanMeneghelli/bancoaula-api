namespace BancoAula.Api.Models.Entities;

public class CompraCartao
{
    public int Id { get; set; }
    public int CartaoId { get; set; }
    public string Descricao { get; set; } = string.Empty;
    public decimal Valor { get; set; }
    public DateTime DataCompra { get; set; }
    public bool Paga { get; set; }
}