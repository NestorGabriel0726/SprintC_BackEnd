using System.ComponentModel.DataAnnotations;

namespace SistemaBancario.Api.DTOs;

public sealed class RegistroRequest
{
    [Required(ErrorMessage = "Informe o nome.")]
    [StringLength(100, ErrorMessage = "O nome deve ter até 100 caracteres.")]
    public string Nome { get; init; } = "";

    [Required(ErrorMessage = "Informe o CPF.")]
    public string Cpf { get; init; } = "";

    [Required(ErrorMessage = "Informe a senha.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "A senha deve ter entre 8 e 128 caracteres.")]
    public string Senha { get; init; } = "";

    [StringLength(100, ErrorMessage = "O endereço deve ter até 100 caracteres.")]
    public string? Endereco { get; init; }

    public DateTime? DataNascimento { get; init; }
}

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Informe o CPF.")]
    public string Cpf { get; init; } = "";

    [Required(ErrorMessage = "Informe a senha.")]
    [StringLength(128, ErrorMessage = "A senha deve ter até 128 caracteres.")]
    public string Senha { get; init; } = "";
}

public sealed class NovaContaRequest
{
    [Required(ErrorMessage = "Informe o tipo da conta.")]
    public string Tipo { get; init; } = "";
}

public sealed class MovimentacaoRequest
{
    [Range(typeof(decimal), "0.01", "99999999.99",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "O valor deve estar entre R$ 0,01 e R$ 99.999.999,99.")]
    public decimal Valor { get; init; }
}

public sealed record TokenResponse(string Token);
public sealed record ContaResponse(string NumeroConta, decimal Saldo, string Tipo, string Titular);
public sealed record TransacaoResponse(int Id, string Tipo, decimal Valor, DateTime Data);
public sealed record DepositoResponse(decimal Saldo, decimal ValorDepositado);
public sealed record SaqueResponse(decimal Saldo, decimal ValorSolicitado, decimal TaxaSaque, decimal ValorDebitado);
public sealed record RendimentoResponse(decimal Saldo, decimal Rendimento);
public sealed record EmprestimoResponse(decimal Saldo, decimal LimiteDisponivel, decimal ValorEmprestimo);
