using SistemaBancario.Api.Models;
using Xunit;

namespace SistemaBancario.Api.Tests;

public class ContaBancariaTests
{
    [Fact]
    public void ContaCorrente_SaqueAplicaTaxa()
    {
        var conta = new ContaCorrente("10001-9", "cli-1", "Ana", 100m, 2m);
        var saldo = conta.Sacar(30m);
        Assert.Equal(68m, saldo);
    }

    [Fact]
    public void ContaCorrente_RejeitaValorNegativo()
    {
        var conta = new ContaCorrente("10001-9", "cli-1", "Ana", 100m, 2m);
        Assert.Throws<InvalidOperationException>(() => conta.Sacar(-10m));
        Assert.Equal(100m, conta.Saldo);
    }

    [Fact]
    public void ContaPoupanca_AplicaRendimento()
    {
        var conta = new ContaPoupanca("20002-8", "cli-2", "Carlos", 1000m, 1m);
        Assert.Equal(1010m, conta.AplicarRendimento());
    }

    [Fact]
    public void ContaPoupanca_NaoPermiteSaqueAcimaDoSaldo()
    {
        var conta = new ContaPoupanca("20002-8", "cli-2", "Carlos", 100m);
        Assert.Throws<InvalidOperationException>(() => conta.Sacar(101m));
        Assert.Equal(100m, conta.Saldo);
    }

    [Fact]
    public void ContaEmpresarial_EmprestimoReduzLimiteEAumentaSaldo()
    {
        var conta = new ContaEmpresarial("30003-7", "cli-3", "Empresa", 500m, 1000m);
        Assert.Equal(800m, conta.RealizarEmprestimo(300m));
        Assert.Equal(700m, conta.LimiteEmprestimo);
    }

    [Fact]
    public void ContaEmpresarial_RejeitaEmprestimoNegativo()
    {
        var conta = new ContaEmpresarial("30003-7", "cli-3", "Empresa", 500m, 1000m);
        Assert.Throws<InvalidOperationException>(() => conta.RealizarEmprestimo(-50m));
        Assert.Equal(500m, conta.Saldo);
        Assert.Equal(1000m, conta.LimiteEmprestimo);
    }

    [Fact]
    public void Deposito_RejeitaValorZero()
    {
        var conta = new ContaPoupanca("20002-8", "cli-2", "Carlos", 100m);
        Assert.Throws<ArgumentOutOfRangeException>(() => conta.Depositar(0m));
        Assert.Equal(100m, conta.Saldo);
    }
}