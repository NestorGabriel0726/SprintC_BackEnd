using MySqlConnector;
namespace SistemaBancario.Api.Data;

public sealed class BancoRepository(IConfiguration cfg)
{
    private MySqlConnection Conn() => new(cfg.GetConnectionString("Banco"));

    public async Task<(string id, string nome, string cpf)?> Login(string cpf, string senha)
    {
        await using var c = Conn();
        await c.OpenAsync();
        await using var q = new MySqlCommand("SELECT u.titular_id,p.nome,p.cpf,u.senha_hash FROM api_usuarios u JOIN clientes p ON p.titular_id=u.titular_id WHERE p.cpf=@cpf", c);
        q.Parameters.AddWithValue("@cpf", cpf);
        await using var r = await q.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        var hash = r.GetString("senha_hash");
        return BCrypt.Net.BCrypt.Verify(senha, hash)
            ? (r.GetString("titular_id"), r.GetString("nome"), r.GetString("cpf"))
            : null;
    }

    public async Task<string> Registrar(string nome, string cpf, string senha, string? endereco, DateTime? nascimento)
    {
        await using var c = Conn();
        await c.OpenAsync();
        await using var tx = await c.BeginTransactionAsync();
        var id = "cli_" + Guid.NewGuid().ToString("N")[..12];
        await using (var q = new MySqlCommand("INSERT INTO clientes(titular_id,nome,cpf,endereco,data_de_nascimento) VALUES(@id,@n,@cpf,@e,@d)", c, tx))
        {
            q.Parameters.AddWithValue("@id", id);
            q.Parameters.AddWithValue("@n", nome);
            q.Parameters.AddWithValue("@cpf", cpf);
            q.Parameters.AddWithValue("@e", (object?)endereco ?? DBNull.Value);
            q.Parameters.AddWithValue("@d", (object?)nascimento?.Date ?? DBNull.Value);
            await q.ExecuteNonQueryAsync();
        }
        await using (var q = new MySqlCommand("INSERT INTO api_usuarios(titular_id,senha_hash) VALUES(@id,@h)", c, tx))
        {
            q.Parameters.AddWithValue("@id", id);
            q.Parameters.AddWithValue("@h", BCrypt.Net.BCrypt.HashPassword(senha));
            await q.ExecuteNonQueryAsync();
        }
        await tx.CommitAsync();
        return id;
    }

    public async Task<List<object>> Contas(string id)
    {
        var contas = new List<object>();
        await using var c = Conn();
        await c.OpenAsync();
        await using var q = new MySqlCommand("SELECT a.conta_id,a.saldo,a.tipo_de_conta,p.nome FROM conta a JOIN clientes p ON p.titular_id=a.titular WHERE a.titular=@id ORDER BY a.conta_id", c);
        q.Parameters.AddWithValue("@id", id);
        await using var r = await q.ExecuteReaderAsync();
        while (await r.ReadAsync())
            contas.Add(new { numeroConta = r.GetString(0), saldo = r.GetDecimal(1), tipo = r.GetString(2), titular = r.GetString(3) });
        return contas;
    }

    public async Task<object?> Conta(string id, string numero)
    {
        var lista = await Contas(id);
        return lista.FirstOrDefault(x => string.Equals(
            (string)x.GetType().GetProperty("numeroConta")!.GetValue(x)!, numero, StringComparison.Ordinal));
    }

    public async Task<object> Criar(string id, string tipo)
    {
        await using var c = Conn();
        await c.OpenAsync();
        for (var tentativa = 0; tentativa < 3; tentativa++)
        {
            var numero = Random.Shared.Next(10000, 99999) + "-" + Random.Shared.Next(0, 9);
            await using var q = new MySqlCommand("INSERT IGNORE INTO conta(conta_id,saldo,tipo_de_conta,titular) VALUES(@n,0,@t,@id)", c);
            q.Parameters.AddWithValue("@n", numero);
            q.Parameters.AddWithValue("@t", tipo);
            q.Parameters.AddWithValue("@id", id);
            if (await q.ExecuteNonQueryAsync() == 1)
                return (await Conta(id, numero))!;
        }
        throw new InvalidOperationException("Não foi possível gerar um número de conta único. Tente novamente.");
    }

    public async Task<bool> Atualizar(string id, string numero, string tipo)
    {
        await using var c = Conn();
        await c.OpenAsync();
        await using var tx = await c.BeginTransactionAsync();
        await using var check = new MySqlCommand(
            "SELECT COUNT(*) FROM conta a WHERE a.conta_id=@n AND a.titular=@id AND a.saldo=0 " +
            "AND NOT EXISTS(SELECT 1 FROM transacoes t WHERE t.conta_id=a.conta_id) " +
            "AND NOT EXISTS(SELECT 1 FROM cartoes k WHERE k.conta_id=a.conta_id) " +
            "AND NOT EXISTS(SELECT 1 FROM emprestimos e WHERE e.conta_solicitante=a.conta_id) FOR UPDATE", c, tx);
        check.Parameters.AddWithValue("@n", numero);
        check.Parameters.AddWithValue("@id", id);
        if (Convert.ToInt32(await check.ExecuteScalarAsync()) == 0) return false;
        await using var update = new MySqlCommand("UPDATE conta SET tipo_de_conta=@t WHERE conta_id=@n AND titular=@id", c, tx);
        update.Parameters.AddWithValue("@t", tipo);
        update.Parameters.AddWithValue("@n", numero);
        update.Parameters.AddWithValue("@id", id);
        await update.ExecuteNonQueryAsync();
        await tx.CommitAsync();
        return true;
    }

    public async Task<bool> Excluir(string id, string numero)
    {
        await using var c = Conn();
        await c.OpenAsync();
        await using var q = new MySqlCommand(
            "DELETE FROM conta WHERE conta_id=@n AND titular=@id AND saldo=0 " +
            "AND NOT EXISTS(SELECT 1 FROM transacoes t WHERE t.conta_id=conta.conta_id) " +
            "AND NOT EXISTS(SELECT 1 FROM cartoes k WHERE k.conta_id=conta.conta_id) " +
            "AND NOT EXISTS(SELECT 1 FROM emprestimos e WHERE e.conta_solicitante=conta.conta_id)", c);
        q.Parameters.AddWithValue("@n", numero);
        q.Parameters.AddWithValue("@id", id);
        return await q.ExecuteNonQueryAsync() > 0;
    }

    public async Task<decimal?> Movimentar(string id, string numero, decimal valor, bool credito)
    {
        if (valor <= 0) throw new ArgumentOutOfRangeException(nameof(valor), "Valor deve ser positivo.");
        await using var c = Conn();
        await c.OpenAsync();
        await using var tx = await c.BeginTransactionAsync();
        await using var select = new MySqlCommand("SELECT saldo FROM conta WHERE conta_id=@n AND titular=@id FOR UPDATE", c, tx);
        select.Parameters.AddWithValue("@n", numero);
        select.Parameters.AddWithValue("@id", id);
        var atual = await select.ExecuteScalarAsync();
        if (atual is null) return null;
        var novoSaldo = Convert.ToDecimal(atual) + (credito ? valor : -valor);
        if (novoSaldo < 0) throw new InvalidOperationException("Saldo insuficiente.");
        await using (var update = new MySqlCommand("UPDATE conta SET saldo=@s WHERE conta_id=@n AND titular=@id", c, tx))
        {
            update.Parameters.AddWithValue("@s", novoSaldo);
            update.Parameters.AddWithValue("@n", numero);
            update.Parameters.AddWithValue("@id", id);
            await update.ExecuteNonQueryAsync();
        }
        await using (var insert = new MySqlCommand("INSERT INTO transacoes(conta_id,tipo_movimentacao,valor_movimentacao) VALUES(@n,@tipo,@v)", c, tx))
        {
            insert.Parameters.AddWithValue("@n", numero);
            insert.Parameters.AddWithValue("@tipo", credito ? "CREDITO" : "DEBITO");
            insert.Parameters.AddWithValue("@v", valor);
            await insert.ExecuteNonQueryAsync();
        }
        await tx.CommitAsync();
        return novoSaldo;
    }

    public async Task<List<object>> Historico(string id, string numero)
    {
        var historico = new List<object>();
        await using var c = Conn();
        await c.OpenAsync();
        await using var q = new MySqlCommand(
            "SELECT t.id_transacao,t.tipo_movimentacao,t.valor_movimentacao,t.data_movimentacao " +
            "FROM transacoes t JOIN conta a ON a.conta_id=t.conta_id " +
            "WHERE a.titular=@id AND a.conta_id=@n ORDER BY t.data_movimentacao DESC", c);
        q.Parameters.AddWithValue("@id", id);
        q.Parameters.AddWithValue("@n", numero);
        await using var r = await q.ExecuteReaderAsync();
        while (await r.ReadAsync())
            historico.Add(new { id = r.GetInt32(0), tipo = r.GetString(1), valor = r.GetDecimal(2), data = r.GetDateTime(3) });
        return historico;
    }
}