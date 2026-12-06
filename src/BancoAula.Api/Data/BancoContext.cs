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
    public DbSet<Emprestimo> Emprestimos => Set<Emprestimo>();
    public DbSet<Parcela> Parcelas => Set<Parcela>();

    // NOVO: permite consultar e gravar cartões e compras.
    public DbSet<Cartao> Cartoes => Set<Cartao>();
    public DbSet<CompraCartao> ComprasCartao => Set<CompraCartao>();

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

        var parcela = modelBuilder.Entity<Parcela>();

        parcela.HasOne<Emprestimo>()
            .WithMany()
            .HasForeignKey(p => p.EmprestimoId)
            .OnDelete(DeleteBehavior.Restrict);

        parcela.Property(p => p.Valor).HasPrecision(12, 2);
        parcela.Property(p => p.Status).HasConversion<string>();

        parcela.HasIndex(p => new { p.EmprestimoId, p.Numero })
            .IsUnique();

        // NOVO: cada cartão pertence a uma conta.
        var cartao = modelBuilder.Entity<Cartao>();

        cartao.HasOne<Conta>()
            .WithMany()
            .HasForeignKey(c => c.ContaId)
            .OnDelete(DeleteBehavior.Restrict);

        cartao.Property(c => c.Numero).HasMaxLength(16);
        cartao.HasIndex(c => c.Numero)
            .IsUnique()
            .HasDatabaseName("UX_Cartoes_Numero");

        cartao.Property(c => c.Limite).HasPrecision(12, 2);
        cartao.Property(c => c.LimiteDisponivel).HasPrecision(12, 2);
        cartao.Property(c => c.Status).HasConversion<string>();

        // Uma conta pode ter vários cartões, mas apenas um com status Ativo.
        cartao.HasIndex(c => c.ContaId)
            .IsUnique()
            .HasFilter("[Status] = N'Ativo'")
            .HasDatabaseName("UX_Cartoes_ContaId_Ativo");

        // NOVO: cada compra pertence a um cartão.
        var compra = modelBuilder.Entity<CompraCartao>();

        compra.HasOne<Cartao>()
            .WithMany()
            .HasForeignKey(c => c.CartaoId)
            .OnDelete(DeleteBehavior.Restrict);

        compra.Property(c => c.Valor).HasPrecision(12, 2);
    }
}