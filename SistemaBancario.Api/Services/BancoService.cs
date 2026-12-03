using SistemaBancario.Api.Data;
using SistemaBancario.Api.DTOs;

namespace SistemaBancario.Api.Services;

public sealed class BancoService(IBancoRepository banco, TokenService tokens)
{
    public async Task<TokenResponse> Registrar(RegistroRequest request)
    {
        var cpf = ValidarCpf(request.Cpf);
        var nome = request.Nome.Trim();
        if (request.DataNascimento is { } nascimento && nascimento.Date > DateTime.Today)
            throw Invalido("A data de nascimento não pode estar no futuro.");

        string id;
        try
        {
            id = await banco.Registrar(nome, cpf, request.Senha, request.Endereco?.Trim(), request.DataNascimento);
        }
        catch (InvalidOperationException ex)
        {
            throw new RegraBancariaException(StatusCodes.Status409Conflict, ex.Message);
        }

        return new(tokens.Criar(id, nome, cpf));
    }

    public async Task<TokenResponse> Login(LoginRequest request)
    {
        var cpf = ValidarCpf(request.Cpf);
        var titular = await banco.Login(cpf, request.Senha);
        return titular is { } cliente
            ? new(tokens.Criar(cliente.id, cliente.nome, cpf))
            : throw new RegraBancariaException(StatusCodes.Status401Unauthorized, "CPF ou senha inválidos.");
    }

    public async Task<IReadOnlyList<ContaResponse>> Listar(string titular) => await banco.Contas(titular);

    public async Task<ContaResponse> Buscar(string titular, string numero) =>
        await banco.Conta(titular, numero) ?? throw NaoEncontrada();

    public async Task<ContaResponse> Criar(string titular, NovaContaRequest request) =>
        await banco.Criar(titular, ValidarTipo(request.Tipo));

    public async Task Atualizar(string titular, string numero, NovaContaRequest request)
    {
        var tipo = ValidarTipo(request.Tipo);
        await Buscar(titular, numero);
        if (!await banco.Atualizar(titular, numero, tipo))
            throw new RegraBancariaException(StatusCodes.Status409Conflict,
                "A conta não pode ser alterada após movimentações ou vínculos.");
    }

    public async Task Excluir(string titular, string numero)
    {
        await Buscar(titular, numero);
        if (!await banco.Excluir(titular, numero))
            throw new RegraBancariaException(StatusCodes.Status409Conflict,
                "A conta possui saldo ou está vinculada a outros registros.");
    }

    public async Task<DepositoResponse> Depositar(string titular, string numero, MovimentacaoRequest request)
    {
        ValidarValor(request.Valor);
        try
        {
            var resultado = await banco.Movimentar(titular, numero, request.Valor, true) ?? throw NaoEncontrada();
            return new(resultado.Saldo, request.Valor);
        }
        catch (InvalidOperationException ex) { throw Invalido(ex.Message); }
    }

    public async Task<SaqueResponse> Sacar(string titular, string numero, MovimentacaoRequest request)
    {
        ValidarValor(request.Valor);
        try
        {
            var resultado = await banco.Movimentar(titular, numero, request.Valor, false) ?? throw NaoEncontrada();
            return new(resultado.Saldo, request.Valor, resultado.TaxaSaque, resultado.ValorMovimentado);
        }
        catch (InvalidOperationException ex) { throw Invalido(ex.Message); }
    }

    public async Task<RendimentoResponse> AplicarRendimento(string titular, string numero)
    {
        try
        {
            var resultado = await banco.AplicarRendimento(titular, numero) ?? throw NaoEncontrada();
            return new(resultado.Saldo, resultado.Rendimento);
        }
        catch (InvalidOperationException ex) { throw Invalido(ex.Message); }
    }

    public async Task<EmprestimoResponse> RealizarEmprestimo(string titular, string numero, MovimentacaoRequest request)
    {
        ValidarValor(request.Valor);
        try
        {
            var resultado = await banco.RealizarEmprestimo(titular, numero, request.Valor) ?? throw NaoEncontrada();
            return new(resultado.Saldo, resultado.LimiteDisponivel, resultado.Valor);
        }
        catch (InvalidOperationException ex) { throw Invalido(ex.Message); }
    }

    public async Task<IReadOnlyList<TransacaoResponse>> Historico(string titular, string numero) =>
        await banco.Historico(titular, numero) ?? throw NaoEncontrada();

    private static string ValidarCpf(string valor)
    {
        var cpf = valor.Trim().Replace(".", "").Replace("-", "");
        return cpf.Length == 11 && cpf.All(char.IsAsciiDigit)
            ? cpf
            : throw Invalido("Informe um CPF com 11 dígitos.");
    }

    private static string ValidarTipo(string valor)
    {
        var tipo = valor.Trim().ToUpperInvariant();
        return tipo is "CORRENTE" or "POUPANCA" or "EMPRESARIAL"
            ? tipo
            : throw Invalido("Tipo deve ser CORRENTE, POUPANCA ou EMPRESARIAL.");
    }

    private static void ValidarValor(decimal valor)
    {
        if (valor <= 0 || valor > 99999999.99m || decimal.Round(valor, 2) != valor)
            throw Invalido("Informe um valor positivo com até duas casas decimais.");
    }

    private static RegraBancariaException Invalido(string mensagem) =>
        new(StatusCodes.Status400BadRequest, mensagem);

    private static RegraBancariaException NaoEncontrada() =>
        new(StatusCodes.Status404NotFound, "Conta não encontrada.");
}

public sealed class RegraBancariaException(int status, string mensagem) : Exception(mensagem)
{
    public int Status { get; } = status;
}
