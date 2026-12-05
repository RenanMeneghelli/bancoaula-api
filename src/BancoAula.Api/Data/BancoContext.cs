using BancoAula.Api.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace BancoAula.Api.Data;

public class BancoContext : DbContext
{
    public BancoContext(DbContextOptions<BancoContext> options)
        : base(options)
    {
    }

    public DbSet<Agencia> Agencias => Set<Agencia>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Conta> Contas => Set<Conta>();
    public DbSet<Transacao> Transacoes => Set<Transacao>();

    // NOVO: permite consultar e gravar empréstimos e parcelas.
    public DbSet<Emprestimo> Emprestimos => Set<Emprestimo>();
    public DbSet<Parcela> Parcelas => Set<Parcela>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var cliente = modelBuilder.Entity<Cliente>();

        cliente.Property(c => c.Cpf).HasMaxLength(11);
        cliente.HasIndex(c => c.Cpf)
            .IsUnique()
            .HasDatabaseName("UX_Clientes_Cpf");

        var conta = modelBuilder.Entity<Conta>();

        conta.Property(c => c.Numero).HasMaxLength(32);
        conta.HasIndex(c => c.Numero)
            .IsUnique()
            .HasDatabaseName("UX_Contas_Numero");

        conta.HasOne<Cliente>()
            .WithMany()
            .HasForeignKey(c => c.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        conta.HasOne<Agencia>()
            .WithMany()
            .HasForeignKey(c => c.AgenciaId)
            .OnDelete(DeleteBehavior.Restrict);

        conta.Property(c => c.Saldo).HasPrecision(12, 2);
        conta.Property(c => c.Tipo).HasConversion<string>();

        var transacao = modelBuilder.Entity<Transacao>();

        transacao.HasOne<Conta>()
            .WithMany()
            .HasForeignKey(t => t.ContaId)
            .OnDelete(DeleteBehavior.Restrict);

        transacao.Property(t => t.Valor).HasPrecision(12, 2);
        transacao.Property(t => t.Tipo).HasConversion<string>();

        // NOVO: cada empréstimo está vinculado a um cliente e a uma conta.
        var emprestimo = modelBuilder.Entity<Emprestimo>();

        emprestimo.HasOne<Cliente>()
            .WithMany()
            .HasForeignKey(e => e.ClienteId)
            .OnDelete(DeleteBehavior.Restrict);

        emprestimo.HasOne<Conta>()
            .WithMany()
            .HasForeignKey(e => e.ContaId)
            .OnDelete(DeleteBehavior.Restrict);

        emprestimo.Property(e => e.ValorSolicitado).HasPrecision(12, 2);
        emprestimo.Property(e => e.TaxaJurosMensal).HasPrecision(8, 4);
        emprestimo.Property(e => e.Status).HasConversion<string>();

        // NOVO: um empréstimo pode ter várias parcelas.
        var parcela = modelBuilder.Entity<Parcela>();

        parcela.HasOne<Emprestimo>()
            .WithMany()
            .HasForeignKey(p => p.EmprestimoId)
            .OnDelete(DeleteBehavior.Restrict);

        parcela.Property(p => p.Valor).HasPrecision(12, 2);
        parcela.Property(p => p.Status).HasConversion<string>();

        // Dentro do mesmo empréstimo, cada número de parcela aparece uma vez.
        parcela.HasIndex(p => new { p.EmprestimoId, p.Numero })
            .IsUnique();
    }
}