namespace SistemaBancario.Api.Models;

public abstract class ContaBancaria
{
    public string NumeroConta { get; init; } = "";
    public string TitularId { get; init; } = "";
    public string Titular { get; init; } = "";
    public decimal Saldo { get; protected set; }
    public string Tipo { get; init; } = "";

    protected ContaBancaria(string numero, string titularId, string titular, decimal saldo, string tipo)
    {
        if (saldo < 0) throw new ArgumentOutOfRangeException(nameof(saldo));
        NumeroConta = numero;
        TitularId = titularId;
        Titular = titular;
        Saldo = saldo;
        Tipo = tipo;
    }

    public virtual decimal Depositar(decimal valor)
    {
        if (valor <= 0) throw new ArgumentOutOfRangeException(nameof(valor), "O depósito deve ser positivo.");
        Saldo += valor;
        return Saldo;
    }

    public abstract decimal Sacar(decimal valor);
}

public sealed class ContaCorrente : ContaBancaria
{
    public decimal TaxaSaque { get; }

    public ContaCorrente(string numero, string titularId, string titular, decimal saldo, decimal taxaSaque = 2.50m)
        : base(numero, titularId, titular, saldo, "CORRENTE")
    {
        if (taxaSaque < 0) throw new ArgumentOutOfRangeException(nameof(taxaSaque));
        TaxaSaque = taxaSaque;
    }

    public override decimal Sacar(decimal valor)
    {
        if (valor <= 0) throw new InvalidOperationException("O saque deve ser positivo.");
        var total = valor + TaxaSaque;
        if (total > Saldo) throw new InvalidOperationException("Saldo insuficiente para o saque e a taxa.");
        Saldo -= total;
        return Saldo;
    }
}

public sealed class ContaPoupanca : ContaBancaria
{
    public decimal Rendimento { get; }

    public ContaPoupanca(string numero, string titularId, string titular, decimal saldo, decimal rendimento = 0.50m)
        : base(numero, titularId, titular, saldo, "POUPANCA")
    {
        if (rendimento < 0) throw new ArgumentOutOfRangeException(nameof(rendimento));
        Rendimento = rendimento;
    }

    public override decimal Sacar(decimal valor)
    {
        if (valor <= 0 || valor > Saldo)
            throw new InvalidOperationException("Saldo insuficiente ou valor de saque inválido.");
        Saldo -= valor;
        return Saldo;
    }

    public decimal AplicarRendimento()
    {
        var rendimento = Math.Round(Saldo * Rendimento / 100m, 2, MidpointRounding.AwayFromZero);
        Saldo += rendimento;
        return Saldo;
    }
}

public sealed class ContaEmpresarial : ContaBancaria
{
    public decimal LimiteEmprestimo { get; private set; }

    public ContaEmpresarial(string numero, string titularId, string titular, decimal saldo, decimal limiteEmprestimo = 5000m)
        : base(numero, titularId, titular, saldo, "EMPRESARIAL")
    {
        if (limiteEmprestimo < 0) throw new ArgumentOutOfRangeException(nameof(limiteEmprestimo));
        LimiteEmprestimo = limiteEmprestimo;
    }

    public override decimal Sacar(decimal valor)
    {
        if (valor <= 0 || valor > Saldo)
            throw new InvalidOperationException("Saldo insuficiente ou valor de saque inválido.");
        Saldo -= valor;
        return Saldo;
    }

    public decimal RealizarEmprestimo(decimal valor)
    {
        if (valor <= 0 || valor > LimiteEmprestimo)
            throw new InvalidOperationException("Valor inválido ou acima do limite de empréstimo disponível.");
        LimiteEmprestimo -= valor;
        Saldo += valor;
        return Saldo;
    }
}
