namespace SistemaBancario.Api.Models;
public abstract class ContaBancaria
{
 public string NumeroConta {get;init;}=""; public string TitularId {get;init;}=""; public string Titular {get;init;}=""; public decimal Saldo {get;protected set;} public string Tipo {get;init;}="";
 protected ContaBancaria(string n,string id,string titular,decimal saldo,string tipo){NumeroConta=n;TitularId=id;Titular=titular;Saldo=saldo;Tipo=tipo;}
 public virtual decimal Depositar(decimal valor){if(valor<=0)throw new ArgumentOutOfRangeException(nameof(valor));Saldo+=valor;return Saldo;}
 public abstract decimal Sacar(decimal valor);
}
public sealed class ContaCorrente:ContaBancaria
{
 public decimal TaxaSaque{get;} public ContaCorrente(string n,string id,string t,decimal s,decimal taxa=2.50m):base(n,id,t,s,"CORRENTE")=>TaxaSaque=taxa;
 public override decimal Sacar(decimal v){if(v<=0||v+TaxaSaque>Saldo)throw new InvalidOperationException("Saldo insuficiente ou valor inválido.");Saldo-=v+TaxaSaque;return Saldo;}
}
public sealed class ContaPoupanca:ContaBancaria
{
 public decimal Rendimento{get;} public ContaPoupanca(string n,string id,string t,decimal s,decimal rendimento=.5m):base(n,id,t,s,"POUPANCA")=>Rendimento=rendimento;
 public override decimal Sacar(decimal v){if(v<=0||v>Saldo)throw new InvalidOperationException("Saldo insuficiente ou valor inválido.");Saldo-=v;return Saldo;}
 public decimal AplicarRendimento(){Saldo+=Math.Round(Saldo*Rendimento/100m,2);return Saldo;}
}
public sealed class ContaEmpresarial:ContaBancaria
{
 public decimal LimiteEmprestimo{get;private set;} public ContaEmpresarial(string n,string id,string t,decimal s,decimal limite=5000m):base(n,id,t,s,"EMPRESARIAL")=>LimiteEmprestimo=limite;
 public override decimal Sacar(decimal v){if(v<=0||v>Saldo)throw new InvalidOperationException("Saldo insuficiente ou valor inválido.");Saldo-=v;return Saldo;}
 public decimal RealizarEmprestimo(decimal v){if(v<=0||v>LimiteEmprestimo)throw new InvalidOperationException("Valor inválido ou acima do limite.");LimiteEmprestimo-=v;Saldo+=v;return Saldo;}
}