using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using SistemaBancario.Api.Data;
using SistemaBancario.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var jwtSecret = builder.Configuration["Jwt:Secret"];
if (string.IsNullOrWhiteSpace(jwtSecret) || Encoding.UTF8.GetByteCount(jwtSecret) < 32)
    throw new InvalidOperationException("Configure Jwt:Secret com pelo menos 32 bytes usando User Secrets ou variável de ambiente.");

var issuer = builder.Configuration["Jwt:Issuer"] ?? "SistemaBancario.Api";
var audience = builder.Configuration["Jwt:Audience"] ?? "SistemaBancario.Frontend";

builder.Services.AddScoped<BancoRepository>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

app.MapPost("/api/auth/registrar", async (RegistroRequest? request, BancoRepository db, TokenService tokens) =>
{
    var cpf = NormalizarCpf(request?.Cpf);
    if (request is null ||
        string.IsNullOrWhiteSpace(request.Nome) ||
        request.Nome.Trim().Length > 100 ||
        cpf.Length != 11 ||
        string.IsNullOrWhiteSpace(request.Senha) ||
        request.Senha.Length < 8 ||
        (request.Endereco?.Length ?? 0) > 100)
    {
        return (IResult)Results.BadRequest(new
        {
            mensagem = "Informe nome, CPF com 11 dígitos, senha com no mínimo 8 caracteres e endereço de até 100 caracteres."
        });
    }

    try
    {
        var nome = request.Nome.Trim();
        var id = await db.Registrar(nome, cpf, request.Senha, request.Endereco?.Trim(), request.DataNascimento);
        return Results.Ok(new { token = tokens.Criar(id, nome, cpf) });
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { mensagem = ex.Message });
    }
    catch (MySqlConnector.MySqlException ex) when (ex.Number == 1062)
    {
        return Results.Conflict(new { mensagem = "CPF já cadastrado." });
    }
});

app.MapPost("/api/auth/login", async (LoginRequest? request, BancoRepository db, TokenService tokens) =>
{
    var cpf = NormalizarCpf(request?.Cpf);
    if (request is null || cpf.Length != 11 || string.IsNullOrWhiteSpace(request.Senha))
        return (IResult)Results.BadRequest(new { mensagem = "CPF com 11 dígitos e senha são obrigatórios." });

    var user = await db.Login(cpf, request.Senha);
    if (user is null) return Results.Unauthorized();

    return Results.Ok(new { token = tokens.Criar(user.Value.id, user.Value.nome, cpf) });
});

var contas = app.MapGroup("/api/contas").RequireAuthorization();

contas.MapGet("/", async (ClaimsPrincipal user, BancoRepository db) =>
    Results.Ok(await db.Contas(user.FindFirstValue(ClaimTypes.NameIdentifier)!)));

contas.MapGet("/{numero}", async (string numero, ClaimsPrincipal user, BancoRepository db) =>
{
    var conta = await db.Conta(user.FindFirstValue(ClaimTypes.NameIdentifier)!, numero);
    return conta is null ? (IResult)Results.NotFound() : Results.Ok(conta);
});

contas.MapPost("/", async (NovaContaRequest? request, ClaimsPrincipal user, BancoRepository db) =>
{
    if (request is null || !TipoValido(request.Tipo))
        return (IResult)Results.BadRequest(new { mensagem = "Tipo deve ser CORRENTE, POUPANCA ou EMPRESARIAL." });

    var conta = await db.Criar(user.FindFirstValue(ClaimTypes.NameIdentifier)!, request.Tipo!.Trim().ToUpperInvariant());
    return Results.Created("/api/contas", conta);
});

contas.MapPut("/{numero}", async (string numero, NovaContaRequest? request, ClaimsPrincipal user, BancoRepository db) =>
{
    if (request is null || !TipoValido(request.Tipo))
        return (IResult)Results.BadRequest(new { mensagem = "Tipo deve ser CORRENTE, POUPANCA ou EMPRESARIAL." });

    var updated = await db.Atualizar(
        user.FindFirstValue(ClaimTypes.NameIdentifier)!,
        numero,
        request.Tipo!.Trim().ToUpperInvariant());

    return updated
        ? Results.NoContent()
        : Results.Conflict(new { mensagem = "Conta não encontrada ou não pode ser alterada após movimentações ou vínculos." });
});

contas.MapDelete("/{numero}", async (string numero, ClaimsPrincipal user, BancoRepository db) =>
{
    var deleted = await db.Excluir(user.FindFirstValue(ClaimTypes.NameIdentifier)!, numero);
    return deleted
        ? Results.NoContent()
        : Results.Conflict(new { mensagem = "Conta não encontrada, possui saldo ou está vinculada a outros registros." });
});

contas.MapPost("/{numero}/depositos", async (string numero, MovimentacaoRequest? request, ClaimsPrincipal user, BancoRepository db) =>
{
    if (request is null || request.Valor <= 0)
        return (IResult)Results.BadRequest(new { mensagem = "O valor do depósito deve ser positivo." });

    var result = await db.Movimentar(user.FindFirstValue(ClaimTypes.NameIdentifier)!, numero, request.Valor, true);
    return result is null
        ? (IResult)Results.NotFound()
        : Results.Ok(new { saldo = result.Saldo, valorDepositado = request.Valor });
});

contas.MapPost("/{numero}/saques", async (string numero, MovimentacaoRequest? request, ClaimsPrincipal user, BancoRepository db) =>
{
    if (request is null || request.Valor <= 0)
        return (IResult)Results.BadRequest(new { mensagem = "O valor do saque deve ser positivo." });

    try
    {
        var result = await db.Movimentar(user.FindFirstValue(ClaimTypes.NameIdentifier)!, numero, request.Valor, false);
        return result is null
            ? (IResult)Results.NotFound()
            : Results.Ok(new
            {
                saldo = result.Saldo,
                valorSolicitado = request.Valor,
                taxaSaque = result.TaxaSaque,
                valorDebitado = result.ValorMovimentado
            });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { mensagem = ex.Message });
    }
});

contas.MapPost("/{numero}/rendimento", async (string numero, ClaimsPrincipal user, BancoRepository db) =>
{
    try
    {
        var result = await db.AplicarRendimento(user.FindFirstValue(ClaimTypes.NameIdentifier)!, numero);
        return result is null
            ? (IResult)Results.NotFound()
            : Results.Ok(new { saldo = result.Saldo, rendimento = result.Rendimento });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { mensagem = ex.Message });
    }
});

contas.MapPost("/{numero}/emprestimos", async (string numero, MovimentacaoRequest? request, ClaimsPrincipal user, BancoRepository db) =>
{
    if (request is null || request.Valor <= 0)
        return (IResult)Results.BadRequest(new { mensagem = "O valor do empréstimo deve ser positivo." });

    try
    {
        var result = await db.RealizarEmprestimo(
            user.FindFirstValue(ClaimTypes.NameIdentifier)!, numero, request.Valor);

        return result is null
            ? (IResult)Results.NotFound()
            : Results.Ok(new
            {
                saldo = result.Saldo,
                limiteDisponivel = result.LimiteDisponivel,
                valorEmprestimo = result.Valor
            });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { mensagem = ex.Message });
    }
});

contas.MapGet("/{numero}/transacoes", async (string numero, ClaimsPrincipal user, BancoRepository db) =>
{
    var historico = await db.Historico(user.FindFirstValue(ClaimTypes.NameIdentifier)!, numero);
    return historico is null ? (IResult)Results.NotFound() : Results.Ok(historico);
});

app.Run();

static string NormalizarCpf(string? cpf) =>
    string.IsNullOrWhiteSpace(cpf) ? "" : new string(cpf.Where(char.IsDigit).ToArray());

static bool TipoValido(string? tipo) =>
    tipo is not null &&
    new[] { "CORRENTE", "POUPANCA", "EMPRESARIAL" }
        .Contains(tipo.Trim().ToUpperInvariant());

record RegistroRequest(string? Nome, string? Cpf, string? Senha, string? Endereco, DateTime? DataNascimento);
record LoginRequest(string? Cpf, string? Senha);
record NovaContaRequest(string? Tipo);
record MovimentacaoRequest(decimal Valor);

public partial class Program { }
