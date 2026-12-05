namespace BancoAula.Api.Models.Entities;

public class Parcela
{
    public int Id { get; set; }
    public int EmprestimoId { get; set; }
    public int Numero { get; set; }
    public decimal Valor { get; set; }
    public DateTime DataVencimento { get; set; }
    public StatusParcela Status { get; set; } = StatusParcela.Pendente;
    public DateTime? DataPagamento { get; set; }
}