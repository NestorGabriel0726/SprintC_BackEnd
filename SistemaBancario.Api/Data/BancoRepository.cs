using MySqlConnector;
using SistemaBancario.Api.Models;

namespace SistemaBancario.Api.Data;

public sealed class BancoRepository(IConfiguration configuration)
{
    private MySqlConnection CriarConexao() =>
        new(configuration.GetConnectionString("Banco")
            ?? throw new InvalidOperationException("ConnectionStrings:Banco não foi configurada."));

    public async Task<(string id, string nome, string cpf)?> Login(string cpf, string senha)
    {
        await using var connection = CriarConexao();
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            """
            SELECT u.titular_id, p.nome, p.cpf, u.senha_hash
            FROM api_usuarios u
            INNER JOIN clientes p ON p.titular_id = u.titular_id
            WHERE REPLACE(REPLACE(REPLACE(p.cpf, '.', ''), '-', ''), ' ', '') = @cpf
            LIMIT 1
            """, connection);
        command.Parameters.AddWithValue("@cpf", cpf);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        var id = reader.GetString("titular_id");
        var nome = reader.GetString("nome");
        var cpfArmazenado = reader.GetString("cpf");
        var hash = reader.GetString("senha_hash");

        return BCrypt.Net.BCrypt.Verify(senha, hash)
            ? (id, nome, cpfArmazenado)
            : null;
    }

    public async Task<string> Registrar(string nome, string cpf, string senha, string? endereco, DateTime? nascimento)
    {
        await using var connection = CriarConexao();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await using (var check = new MySqlCommand(
            """
            SELECT COUNT(*)
            FROM clientes
            WHERE REPLACE(REPLACE(REPLACE(cpf, '.', ''), '-', ''), ' ', '') = @cpf
            """, connection, transaction))
        {
            check.Parameters.AddWithValue("@cpf", cpf);
            if (Convert.ToInt32(await check.ExecuteScalarAsync()) > 0)
                throw new InvalidOperationException("CPF já cadastrado.");
        }

        var id = "cli_" + Guid.NewGuid().ToString("N")[..12];
        await using (var command = new MySqlCommand(
            """
            INSERT INTO clientes(titular_id, nome, cpf, endereco, data_de_nascimento)
            VALUES(@id, @nome, @cpf, @endereco, @nascimento)
            """, connection, transaction))
        {
            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@nome", nome);
            command.Parameters.AddWithValue("@cpf", cpf);
            command.Parameters.AddWithValue("@endereco", (object?)endereco ?? DBNull.Value);
            command.Parameters.AddWithValue("@nascimento", (object?)nascimento?.Date ?? DBNull.Value);
            await command.ExecuteNonQueryAsync();
        }

        await using (var command = new MySqlCommand(
            "INSERT INTO api_usuarios(titular_id, senha_hash) VALUES(@id, @hash)",
            connection, transaction))
        {
            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@hash", BCrypt.Net.BCrypt.HashPassword(senha));
            await command.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return id;
    }

    public async Task<List<object>> Contas(string titularId)
    {
        var contas = new List<object>();
        await using var connection = CriarConexao();
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            """
            SELECT a.conta_id, a.saldo, a.tipo_de_conta, p.nome
            FROM conta a
            INNER JOIN clientes p ON p.titular_id = a.titular
            WHERE a.titular = @titular
            ORDER BY a.conta_id
            """, connection);
        command.Parameters.AddWithValue("@titular", titularId);

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            contas.Add(new
            {
                numeroConta = reader.GetString(0),
                saldo = reader.GetDecimal(1),
                tipo = reader.GetString(2),
                titular = reader.GetString(3)
            });
        }

        return contas;
    }

    public async Task<object?> Conta(string titularId, string numero)
    {
        await using var connection = CriarConexao();
        await connection.OpenAsync();

        await using var command = new MySqlCommand(
            """
            SELECT a.conta_id, a.saldo, a.tipo_de_conta, p.nome
            FROM conta a
            INNER JOIN clientes p ON p.titular_id = a.titular
            WHERE a.titular = @titular AND a.conta_id = @numero
            LIMIT 1
            """, connection);
        command.Parameters.AddWithValue("@titular", titularId);
        command.Parameters.AddWithValue("@numero", numero);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new
        {
            numeroConta = reader.GetString(0),
            saldo = reader.GetDecimal(1),
            tipo = reader.GetString(2),
            titular = reader.GetString(3)
        };
    }

    public async Task<object> Criar(string titularId, string tipo)
    {
        await using var connection = CriarConexao();
        await connection.OpenAsync();

        for (var attempt = 0; attempt < 5; attempt++)
        {
            var numero = Random.Shared.Next(10000, 99999) + "-" + Random.Shared.Next(0, 10);
            await using var command = new MySqlCommand(
                """
                INSERT IGNORE INTO conta
                    (conta_id, saldo, tipo_de_conta, titular, taxa_saque, rendimento_percentual, limite_emprestimo)
                VALUES
                    (@numero, 0, @tipo, @titular, 2.50, 0.5000, 5000.00)
                """, connection);
            command.Parameters.AddWithValue("@numero", numero);
            command.Parameters.AddWithValue("@tipo", tipo);
            command.Parameters.AddWithValue("@titular", titularId);

            if (await command.ExecuteNonQueryAsync() == 1)
                return (await Conta(titularId, numero))!;
        }

        throw new InvalidOperationException("Não foi possível gerar um número de conta único. Tente novamente.");
    }

    public async Task<bool> Atualizar(string titularId, string numero, string tipo)
    {
        await using var connection = CriarConexao();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await using (var select = new MySqlCommand(
            "SELECT saldo FROM conta WHERE conta_id = @numero AND titular = @titular FOR UPDATE",
            connection, transaction))
        {
            select.Parameters.AddWithValue("@numero", numero);
            select.Parameters.AddWithValue("@titular", titularId);
            var saldo = await select.ExecuteScalarAsync();
            if (saldo is null || saldo is DBNull || Convert.ToDecimal(saldo) != 0m) return false;
        }

        await using (var check = new MySqlCommand(
            """
            SELECT
                EXISTS(SELECT 1 FROM transacoes WHERE conta_id = @numero)
                OR EXISTS(SELECT 1 FROM cartoes WHERE conta_id = @numero)
                OR EXISTS(SELECT 1 FROM emprestimos WHERE conta_solicitante = @numero)
            """, connection, transaction))
        {
            check.Parameters.AddWithValue("@numero", numero);
            if (Convert.ToInt32(await check.ExecuteScalarAsync()) != 0) return false;
        }

        await using (var update = new MySqlCommand(
            """
            UPDATE conta
            SET tipo_de_conta = @tipo,
                taxa_saque = 2.50,
                rendimento_percentual = 0.5000,
                limite_emprestimo = 5000.00
            WHERE conta_id = @numero AND titular = @titular
            """, connection, transaction))
        {
            update.Parameters.AddWithValue("@tipo", tipo);
            update.Parameters.AddWithValue("@numero", numero);
            update.Parameters.AddWithValue("@titular", titularId);
            await update.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return true;
    }

    public async Task<bool> Excluir(string titularId, string numero)
    {
        await using var connection = CriarConexao();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        await using (var select = new MySqlCommand(
            "SELECT saldo FROM conta WHERE conta_id = @numero AND titular = @titular FOR UPDATE",
            connection, transaction))
        {
            select.Parameters.AddWithValue("@numero", numero);
            select.Parameters.AddWithValue("@titular", titularId);
            var saldo = await select.ExecuteScalarAsync();
            if (saldo is null || saldo is DBNull || Convert.ToDecimal(saldo) != 0m) return false;
        }

        await using (var check = new MySqlCommand(
            """
            SELECT
                EXISTS(SELECT 1 FROM transacoes WHERE conta_id = @numero)
                OR EXISTS(SELECT 1 FROM cartoes WHERE conta_id = @numero)
                OR EXISTS(SELECT 1 FROM emprestimos WHERE conta_solicitante = @numero)
            """, connection, transaction))
        {
            check.Parameters.AddWithValue("@numero", numero);
            if (Convert.ToInt32(await check.ExecuteScalarAsync()) != 0) return false;
        }

        await using (var delete = new MySqlCommand(
            "DELETE FROM conta WHERE conta_id = @numero AND titular = @titular",
            connection, transaction))
        {
            delete.Parameters.AddWithValue("@numero", numero);
            delete.Parameters.AddWithValue("@titular", titularId);
            var deleted = await delete.ExecuteNonQueryAsync() > 0;
            await transaction.CommitAsync();
            return deleted;
        }
    }

    public async Task<MovimentacaoResultado?> Movimentar(string titularId, string numero, decimal valor, bool credito)
    {
        if (valor <= 0) throw new ArgumentOutOfRangeException(nameof(valor), "O valor deve ser positivo.");

        await using var connection = CriarConexao();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var registro = await ObterContaBloqueada(connection, transaction, titularId, numero);
        if (registro is null) return null;

        var conta = MapearConta(registro);
        decimal taxa = 0m;

        if (credito)
        {
            conta.Depositar(valor);
        }
        else
        {
            conta.Sacar(valor);
            if (conta is ContaCorrente corrente) taxa = corrente.TaxaSaque;
        }

        var valorRegistrado = credito ? valor : valor + taxa;
        await AtualizarSaldo(connection, transaction, numero, conta.Saldo);
        await InserirTransacao(connection, transaction, numero, credito ? "CREDITO" : "DEBITO", valorRegistrado);
        await transaction.CommitAsync();

        return new MovimentacaoResultado(conta.Saldo, taxa, valorRegistrado);
    }

    public async Task<RendimentoResultado?> AplicarRendimento(string titularId, string numero)
    {
        await using var connection = CriarConexao();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var registro = await ObterContaBloqueada(connection, transaction, titularId, numero);
        if (registro is null) return null;
        if (!string.Equals(registro.Tipo, "POUPANCA", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("O rendimento só pode ser aplicado em uma conta poupança.");

        var conta = (ContaPoupanca)MapearConta(registro);
        var saldoAnterior = conta.Saldo;
        var novoSaldo = conta.AplicarRendimento();
        var valorRendimento = novoSaldo - saldoAnterior;

        await AtualizarSaldo(connection, transaction, numero, novoSaldo);
        if (valorRendimento > 0)
            await InserirTransacao(connection, transaction, numero, "RENDIMENTO", valorRendimento);

        await transaction.CommitAsync();
        return new RendimentoResultado(novoSaldo, valorRendimento);
    }

    public async Task<EmprestimoResultado?> RealizarEmprestimo(string titularId, string numero, decimal valor)
    {
        if (valor <= 0) throw new ArgumentOutOfRangeException(nameof(valor), "O empréstimo deve ser positivo.");

        await using var connection = CriarConexao();
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();

        var registro = await ObterContaBloqueada(connection, transaction, titularId, numero);
        if (registro is null) return null;
        if (!string.Equals(registro.Tipo, "EMPRESARIAL", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Empréstimos só estão disponíveis para contas empresariais.");

        var conta = (ContaEmpresarial)MapearConta(registro);
        var novoSaldo = conta.RealizarEmprestimo(valor);

        await using (var update = new MySqlCommand(
            """
            UPDATE conta
            SET saldo = @saldo, limite_emprestimo = @limite
            WHERE conta_id = @numero AND titular = @titular
            """, connection, transaction))
        {
            update.Parameters.AddWithValue("@saldo", novoSaldo);
            update.Parameters.AddWithValue("@limite", conta.LimiteEmprestimo);
            update.Parameters.AddWithValue("@numero", numero);
            update.Parameters.AddWithValue("@titular", titularId);
            await update.ExecuteNonQueryAsync();
        }

        await InserirTransacao(connection, transaction, numero, "EMPRESTIMO", valor);
        await transaction.CommitAsync();

        return new EmprestimoResultado(novoSaldo, conta.LimiteEmprestimo, valor);
    }

    public async Task<List<object>?> Historico(string titularId, string numero)
    {
        var historico = new List<object>();
        await using var connection = CriarConexao();
        await connection.OpenAsync();

        await using (var check = new MySqlCommand(
            "SELECT COUNT(*) FROM conta WHERE conta_id = @numero AND titular = @titular",
            connection))
        {
            check.Parameters.AddWithValue("@numero", numero);
            check.Parameters.AddWithValue("@titular", titularId);
            if (Convert.ToInt32(await check.ExecuteScalarAsync()) == 0) return null;
        }

        await using var command = new MySqlCommand(
            """
            SELECT t.id_transacao, t.tipo_movimentacao, t.valor_movimentacao, t.data_movimentacao
            FROM transacoes t
            INNER JOIN conta a ON a.conta_id = t.conta_id
            WHERE a.titular = @titular AND a.conta_id = @numero
            ORDER BY t.data_movimentacao DESC, t.id_transacao DESC
            """, connection);
        command.Parameters.AddWithValue("@titular", titularId);
        command.Parameters.AddWithValue("@numero", numero);

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            historico.Add(new
            {
                id = reader.GetInt32(0),
                tipo = reader.GetString(1),
                valor = reader.GetDecimal(2),
                data = reader.GetDateTime(3)
            });
        }

        return historico;
    }

    private static async Task<ContaRegistro?> ObterContaBloqueada(
        MySqlConnection connection, MySqlTransaction transaction, string titularId, string numero)
    {
        await using var command = new MySqlCommand(
            """
            SELECT a.conta_id, a.saldo, a.tipo_de_conta, a.taxa_saque,
                   a.rendimento_percentual, a.limite_emprestimo, p.nome
            FROM conta a
            INNER JOIN clientes p ON p.titular_id = a.titular
            WHERE a.conta_id = @numero AND a.titular = @titular
            FOR UPDATE
            """, connection, transaction);
        command.Parameters.AddWithValue("@numero", numero);
        command.Parameters.AddWithValue("@titular", titularId);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync()) return null;

        return new ContaRegistro(
            reader.GetString(0),
            reader.GetDecimal(1),
            reader.GetString(2),
            reader.GetDecimal(3),
            reader.GetDecimal(4),
            reader.GetDecimal(5),
            reader.GetString(6));
    }

    private static ContaBancaria MapearConta(ContaRegistro registro) =>
        registro.Tipo.ToUpperInvariant() switch
        {
            "CORRENTE" => new ContaCorrente(
                registro.Numero, "", registro.Titular, registro.Saldo, registro.TaxaSaque),
            "POUPANCA" => new ContaPoupanca(
                registro.Numero, "", registro.Titular, registro.Saldo, registro.RendimentoPercentual),
            "EMPRESARIAL" => new ContaEmpresarial(
                registro.Numero, "", registro.Titular, registro.Saldo, registro.LimiteEmprestimo),
            _ => throw new InvalidOperationException("Tipo de conta não reconhecido no banco de dados.")
        };

    private static async Task AtualizarSaldo(
        MySqlConnection connection, MySqlTransaction transaction, string numero, decimal saldo)
    {
        await using var command = new MySqlCommand(
            "UPDATE conta SET saldo = @saldo WHERE conta_id = @numero",
            connection, transaction);
        command.Parameters.AddWithValue("@saldo", saldo);
        command.Parameters.AddWithValue("@numero", numero);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task InserirTransacao(
        MySqlConnection connection, MySqlTransaction transaction, string numero, string tipo, decimal valor)
    {
        await using var command = new MySqlCommand(
            """
            INSERT INTO transacoes(conta_id, tipo_movimentacao, valor_movimentacao)
            VALUES(@numero, @tipo, @valor)
            """, connection, transaction);
        command.Parameters.AddWithValue("@numero", numero);
        command.Parameters.AddWithValue("@tipo", tipo);
        command.Parameters.AddWithValue("@valor", valor);
        await command.ExecuteNonQueryAsync();
    }

    private sealed record ContaRegistro(
        string Numero,
        decimal Saldo,
        string Tipo,
        decimal TaxaSaque,
        decimal RendimentoPercentual,
        decimal LimiteEmprestimo,
        string Titular);
}

public sealed record MovimentacaoResultado(decimal Saldo, decimal TaxaSaque, decimal ValorMovimentado);
public sealed record RendimentoResultado(decimal Saldo, decimal Rendimento);
public sealed record EmprestimoResultado(decimal Saldo, decimal LimiteDisponivel, decimal Valor);
