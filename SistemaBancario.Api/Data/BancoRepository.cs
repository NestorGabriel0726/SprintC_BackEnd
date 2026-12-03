using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using SistemaBancario.Api.Models;

using SistemaBancario.Api.DTOs;

namespace SistemaBancario.Api.Data;

public sealed class BancoRepository(BancoDbContext db) : IBancoRepository
{
    private static readonly PasswordHasher<UsuarioDb> Hasher = new();

    public async Task<(string id, string nome, string cpf)?> Login(string cpf, string senha)
    {
        var usuario = await db.Usuarios.Include(u => u.Cliente)
            .SingleOrDefaultAsync(u => u.Cliente.Cpf == cpf);
        if (usuario?.Cliente is not { Nome: not null, Cpf: not null } cliente ||
            usuario.SenhaHash.StartsWith("$2", StringComparison.Ordinal))
            return null;

        var verificacao = Hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, senha);
        if (verificacao == PasswordVerificationResult.Failed) return null;
        if (verificacao == PasswordVerificationResult.SuccessRehashNeeded)
        {
            usuario.SenhaHash = Hasher.HashPassword(usuario, senha);
            await db.SaveChangesAsync();
        }
        return (cliente.Id, cliente.Nome, cliente.Cpf);
    }

    public async Task<string> Registrar(string nome, string cpf, string senha, string? endereco, DateTime? nascimento)
    {
        // Os CPFs do SQL original podem conter pontuação; os novos são normalizados.
        if (await db.Clientes.AnyAsync(c => c.Cpf != null &&
            c.Cpf.Replace(".", "").Replace("-", "").Replace(" ", "") == cpf))
            throw new InvalidOperationException("CPF já cadastrado.");

        var id = "cli_" + Guid.NewGuid().ToString("N")[..12];
        var usuario = new UsuarioDb
        {
            ClienteId = id,
            Cliente = new ClienteDb { Id = id, Nome = nome, Cpf = cpf, Endereco = endereco, Nascimento = nascimento?.Date }
        };
        usuario.SenhaHash = Hasher.HashPassword(usuario, senha);
        db.Usuarios.Add(usuario);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ChaveDuplicada(ex))
        {
            throw new InvalidOperationException("CPF já cadastrado.", ex);
        }
        return id;
    }

    private IQueryable<ContaDb> ContasDoTitular(string titularId) =>
        db.Contas.AsNoTracking().Where(c => c.TitularId == titularId);

    private static ContaResponse Exibir(ContaDb c) =>
        new(c.Numero, c.Saldo, c.Tipo ?? "", c.Cliente?.Nome ?? "");

    public async Task<List<ContaResponse>> Contas(string titularId) =>
        (await ContasDoTitular(titularId).Include(c => c.Cliente).OrderBy(c => c.Numero).ToListAsync())
        .Select(Exibir).ToList();

    public async Task<ContaResponse?> Conta(string titularId, string numero)
    {
        var conta = await ContasDoTitular(titularId).Include(c => c.Cliente).SingleOrDefaultAsync(c => c.Numero == numero);
        return conta is null ? null : Exibir(conta);
    }

    public async Task<ContaResponse> Criar(string titularId, string tipo)
    {
        var titular = await db.Clientes.AsNoTracking().SingleAsync(c => c.Id == titularId);
        for (var i = 0; i < 5; i++)
        {
            var entidade = new ContaDb
            {
                Numero = $"{Random.Shared.Next(10000, 100000)}-{Random.Shared.Next(0, 10)}",
                TitularId = titularId, Tipo = tipo
            };
            db.Contas.Add(entidade);
            try
            {
                await db.SaveChangesAsync();
                return new(entidade.Numero, entidade.Saldo, tipo, titular.Nome ?? "");
            }
            catch (DbUpdateException ex) when (ChaveDuplicada(ex))
            {
                db.Entry(entidade).State = EntityState.Detached;
            }
        }
        throw new InvalidOperationException("Não foi possível gerar um número de conta único. Tente novamente.");
    }

    private static bool ChaveDuplicada(DbUpdateException ex) => ex.InnerException is MySqlException { Number: 1062 };

    // A linha da conta é bloqueada antes de ler o saldo. Materializamos sem compor
    // a consulta, para manter FOR UPDATE no SELECT externo da transação.
    private async Task<ContaDb?> Bloquear(string titularId, string numero) =>
        (await db.Contas.FromSqlInterpolated(
            $"SELECT * FROM conta WHERE conta_id = {numero} AND titular = {titularId} FOR UPDATE").ToListAsync())
        .SingleOrDefault();

    private async Task<bool> TemVinculos(string numero) =>
        await db.Transacoes.AnyAsync(t => t.ContaId == numero)
        || await db.Cartoes.AnyAsync(c => c.ContaId == numero)
        || await db.Emprestimos.AnyAsync(e => e.ContaId == numero);

    public async Task<bool> Atualizar(string titularId, string numero, string tipo)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var conta = await Bloquear(titularId, numero);
        if (conta is null || conta.Saldo != 0m || await TemVinculos(numero)) return false;
        conta.Tipo = tipo;
        conta.TaxaSaque = 2.50m;
        conta.RendimentoPercentual = .5m;
        conta.LimiteEmprestimo = 5000m;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }

    public async Task<bool> Excluir(string titularId, string numero)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var conta = await Bloquear(titularId, numero);
        if (conta is null || conta.Saldo != 0m || await TemVinculos(numero)) return false;
        db.Contas.Remove(conta);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }

    public async Task<MovimentacaoResultado?> Movimentar(string titularId, string numero, decimal valor, bool credito)
    {
        ValidarValor(valor);
        await using var tx = await db.Database.BeginTransactionAsync();
        var entidade = await Bloquear(titularId, numero);
        if (entidade is null) return null;
        var conta = ParaDominio(entidade, titularId);
        var taxa = !credito && conta is ContaCorrente corrente ? corrente.TaxaSaque : 0m;
        var saldo = credito ? conta.Depositar(valor) : conta.Sacar(valor);
        entidade.Saldo = ValidarSaldo(saldo);
        RegistrarTransacao(numero, credito ? "CREDITO" : "DEBITO", valor + taxa);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(saldo, taxa, valor + taxa);
    }

    public async Task<RendimentoResultado?> AplicarRendimento(string titularId, string numero)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var entidade = await Bloquear(titularId, numero);
        if (entidade is null) return null;
        if (ParaDominio(entidade, titularId) is not ContaPoupanca conta)
            throw new InvalidOperationException("O rendimento só pode ser aplicado em uma conta poupança.");
        var rendimento = conta.AplicarRendimento() - entidade.Saldo;
        entidade.Saldo = ValidarSaldo(conta.Saldo);
        if (rendimento > 0m) RegistrarTransacao(numero, "RENDIMENTO", rendimento);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(conta.Saldo, rendimento);
    }

    public async Task<EmprestimoResultado?> RealizarEmprestimo(string titularId, string numero, decimal valor)
    {
        ValidarValor(valor);
        await using var tx = await db.Database.BeginTransactionAsync();
        var entidade = await Bloquear(titularId, numero);
        if (entidade is null) return null;
        if (ParaDominio(entidade, titularId) is not ContaEmpresarial conta)
            throw new InvalidOperationException("Empréstimos só estão disponíveis para contas empresariais.");
        entidade.Saldo = ValidarSaldo(conta.RealizarEmprestimo(valor));
        entidade.LimiteEmprestimo = conta.LimiteEmprestimo;
        db.Emprestimos.Add(new EmprestimoDb { ContaId = numero, TitularId = titularId });
        RegistrarTransacao(numero, "EMPRESTIMO", valor);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new(conta.Saldo, conta.LimiteEmprestimo, valor);
    }

    public async Task<List<TransacaoResponse>?> Historico(string titularId, string numero)
    {
        var minhaConta = ContasDoTitular(titularId).Where(c => c.Numero == numero);
        if (!await minhaConta.AnyAsync()) return null;
        return await db.Transacoes.AsNoTracking()
            .Where(t => minhaConta.Any(c => c.Numero == t.ContaId))
            .OrderByDescending(t => t.Data).ThenByDescending(t => t.Id)
            .Select(t => new TransacaoResponse(t.Id, t.Tipo, t.Valor, t.Data)).ToListAsync();
    }

    private void RegistrarTransacao(string numero, string tipo, decimal valor) =>
        db.Transacoes.Add(new TransacaoDb { ContaId = numero, Tipo = tipo, Valor = valor });

    private const decimal SaldoMaximo = 99_999_999.99m;

    private static void ValidarValor(decimal valor)
    {
        if (valor <= 0m || valor > SaldoMaximo || decimal.Round(valor, 2) != valor)
            throw new InvalidOperationException("Informe um valor positivo com até duas casas decimais.");
    }

    private static decimal ValidarSaldo(decimal saldo) =>
        saldo <= SaldoMaximo ? saldo : throw new InvalidOperationException("O valor excede o saldo máximo da conta.");

    private static ContaBancaria ParaDominio(ContaDb c, string titularId) => c.Tipo?.ToUpperInvariant() switch
    {
        "CORRENTE" => new ContaCorrente(c.Numero, titularId, "", c.Saldo, c.TaxaSaque),
        "POUPANCA" => new ContaPoupanca(c.Numero, titularId, "", c.Saldo, c.RendimentoPercentual),
        "EMPRESARIAL" => new ContaEmpresarial(c.Numero, titularId, "", c.Saldo, c.LimiteEmprestimo),
        _ => throw new InvalidOperationException("Tipo de conta não reconhecido no banco de dados.")
    };
}

public sealed record MovimentacaoResultado(decimal Saldo, decimal TaxaSaque, decimal ValorMovimentado);
public sealed record RendimentoResultado(decimal Saldo, decimal Rendimento);
public sealed record EmprestimoResultado(decimal Saldo, decimal LimiteDisponivel, decimal Valor);
