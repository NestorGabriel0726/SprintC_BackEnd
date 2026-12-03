using Microsoft.EntityFrameworkCore;

namespace SistemaBancario.Api.Data;

public sealed class BancoDbContext(DbContextOptions<BancoDbContext> options) : DbContext(options)
{
    public DbSet<ClienteDb> Clientes => Set<ClienteDb>();
    public DbSet<UsuarioDb> Usuarios => Set<UsuarioDb>();
    public DbSet<ContaDb> Contas => Set<ContaDb>();
    public DbSet<TransacaoDb> Transacoes => Set<TransacaoDb>();
    public DbSet<CartaoDb> Cartoes => Set<CartaoDb>();
    public DbSet<EmprestimoDb> Emprestimos => Set<EmprestimoDb>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<ClienteDb>(e =>
        {
            e.ToTable("clientes"); e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("titular_id").HasMaxLength(50);
            e.Property(x => x.Nome).HasColumnName("nome").HasMaxLength(100);
            e.Property(x => x.Cpf).HasColumnName("cpf").HasMaxLength(15);
            e.HasIndex(x => x.Cpf).IsUnique();
            e.Property(x => x.Endereco).HasColumnName("endereco").HasMaxLength(100);
            e.Property(x => x.Nascimento).HasColumnName("data_de_nascimento").HasColumnType("date");
        });
        model.Entity<UsuarioDb>(e =>
        {
            e.ToTable("api_usuarios"); e.HasKey(x => x.ClienteId);
            e.Property(x => x.ClienteId).HasColumnName("titular_id").HasMaxLength(50);
            e.Property(x => x.SenhaHash).HasColumnName("senha_hash").HasMaxLength(255);
            e.Property(x => x.CriadoEm).HasColumnName("criado_em").HasColumnType("datetime").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasOne(x => x.Cliente).WithOne().HasForeignKey<UsuarioDb>(x => x.ClienteId).OnDelete(DeleteBehavior.Cascade);
        });
        model.Entity<ContaDb>(e =>
        {
            e.ToTable("conta", t =>
            {
                t.HasCheckConstraint("chk_conta_saldo_nao_negativo", "saldo >= 0");
                t.HasCheckConstraint("chk_conta_taxa_nao_negativa", "taxa_saque >= 0");
                t.HasCheckConstraint("chk_conta_rendimento_nao_negativo", "rendimento_percentual >= 0");
                t.HasCheckConstraint("chk_conta_limite_nao_negativo", "limite_emprestimo >= 0");
            });
            e.HasKey(x => x.Numero);
            e.Property(x => x.Numero).HasColumnName("conta_id").HasMaxLength(30);
            e.Property(x => x.Saldo).HasColumnName("saldo").HasPrecision(10, 2).HasDefaultValue(0m);
            e.Property(x => x.Tipo).HasColumnName("tipo_de_conta").HasMaxLength(16);
            e.Property(x => x.TitularId).HasColumnName("titular").HasMaxLength(50);
            e.Property(x => x.TaxaSaque).HasColumnName("taxa_saque").HasPrecision(10, 2).HasDefaultValue(2.50m);
            e.Property(x => x.RendimentoPercentual).HasColumnName("rendimento_percentual").HasPrecision(7, 4).HasDefaultValue(0.5000m);
            e.Property(x => x.LimiteEmprestimo).HasColumnName("limite_emprestimo").HasPrecision(15, 2).HasDefaultValue(5000m);
            e.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.TitularId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<TransacaoDb>(e =>
        {
            e.ToTable("transacoes", t => t.HasCheckConstraint("chk_transacao_valor_positivo", "valor_movimentacao > 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id_transacao");
            e.Property(x => x.ContaId).HasColumnName("conta_id").HasMaxLength(30);
            e.Property(x => x.Tipo).HasColumnName("tipo_movimentacao").HasMaxLength(15);
            e.Property(x => x.Valor).HasColumnName("valor_movimentacao").HasPrecision(15, 2);
            e.Property(x => x.Data).HasColumnName("data_movimentacao").HasColumnType("datetime").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasOne<ContaDb>().WithMany().HasForeignKey(x => x.ContaId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<CartaoDb>(e =>
        {
            e.ToTable("cartoes"); e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("cartao_id");
            e.Property(x => x.ContaId).HasColumnName("conta_id").HasMaxLength(30);
            e.Property(x => x.TitularId).HasColumnName("titular_cartao").HasMaxLength(50);
            e.Property(x => x.Numero).HasColumnName("numero_cartao").HasMaxLength(20);
            e.Property(x => x.Via).HasColumnName("via_cartao").HasMaxLength(6);
            e.Property(x => x.Status).HasColumnName("status_cartao").HasMaxLength(10);
            e.Property(x => x.Limite).HasColumnName("limite_cartao").HasPrecision(15, 2);
            e.HasOne<ContaDb>().WithMany().HasForeignKey(x => x.ContaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ClienteDb>().WithMany().HasForeignKey(x => x.TitularId).OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<EmprestimoDb>(e =>
        {
            e.ToTable("emprestimos"); e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("contrato_emprestimo");
            e.Property(x => x.ContaId).HasColumnName("conta_solicitante").HasMaxLength(30);
            e.Property(x => x.TitularId).HasColumnName("titular_conta").HasMaxLength(50);
            e.Property(x => x.Data).HasColumnName("data_hora").HasColumnType("datetime").HasDefaultValueSql("CURRENT_TIMESTAMP");
            e.HasOne<ContaDb>().WithMany().HasForeignKey(x => x.ContaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ClienteDb>().WithMany().HasForeignKey(x => x.TitularId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
