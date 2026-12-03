namespace SistemaBancario.Api.Data;

public sealed class ClienteDb
{
    public string Id { get; set; } = "";
    public string? Nome { get; set; }
    public string? Cpf { get; set; }
    public string? Endereco { get; set; }
    public DateTime? Nascimento { get; set; }
}

public sealed class UsuarioDb
{
    public string ClienteId { get; set; } = "";
    public ClienteDb Cliente { get; set; } = null!;
    public string SenhaHash { get; set; } = "";
    public DateTime CriadoEm { get; set; }
}

public sealed class ContaDb
{
    public string Numero { get; set; } = "";
    public decimal Saldo { get; set; }
    public string? Tipo { get; set; }
    public string? TitularId { get; set; }
    public ClienteDb? Cliente { get; set; }
    public decimal TaxaSaque { get; set; } = 2.50m;
    public decimal RendimentoPercentual { get; set; } = .5m;
    public decimal LimiteEmprestimo { get; set; } = 5000m;
}

public sealed class TransacaoDb
{
    public int Id { get; set; }
    public string? ContaId { get; set; }
    public string Tipo { get; set; } = "";
    public decimal Valor { get; set; }
    public DateTime Data { get; set; }
}

public sealed class CartaoDb
{
    public int Id { get; set; }
    public string? ContaId { get; set; }
    public string? TitularId { get; set; }
    public string? Numero { get; set; }
    public string? Via { get; set; }
    public string? Status { get; set; }
    public decimal Limite { get; set; }
}

public sealed class EmprestimoDb
{
    public int Id { get; set; }
    public string? ContaId { get; set; }
    public string? TitularId { get; set; }
    public DateTime Data { get; set; }
}
