using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using SistemaBancario.Api.Services;
using Xunit;

namespace SistemaBancario.Api.Tests;

public class TokenServiceTests
{
    private const string Secret = "chave-de-teste-com-mais-de-trinta-e-dois-bytes";

    private static TokenService CriarServico() =>
        new(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Secret"] = Secret,
            ["Jwt:Issuer"] = "SistemaBancario.Api",
            ["Jwt:Audience"] = "SistemaBancario.Frontend",
            ["Jwt:ExpirationHours"] = "2"
        }).Build());

    [Fact]
    public void Criar_GeraTokenComIdentidadeEClaims()
    {
        var token = CriarServico().Criar("cliente-1", "Ana", "12345678900");
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("SistemaBancario.Api", jwt.Issuer);
        Assert.Contains("SistemaBancario.Frontend", jwt.Audiences);
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.NameIdentifier && c.Value == "cliente-1");
        Assert.Contains(jwt.Claims, c => c.Type == ClaimTypes.Name && c.Value == "Ana");
        Assert.Contains(jwt.Claims, c => c.Type == "cpf" && c.Value == "12345678900");
    }

    [Fact]
    public void Criar_TokenPodeSerValidadoComSegredoCorreto()
    {
        var token = CriarServico().Criar("cliente-1", "Ana", "12345678900");
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(token, new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "SistemaBancario.Api",
            ValidateAudience = true,
            ValidAudience = "SistemaBancario.Frontend",
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        }, out _);

        Assert.Equal("cliente-1", principal.FindFirstValue(ClaimTypes.NameIdentifier));
    }

    [Fact]
    public void Criar_TokenNaoPodeSerValidadoComSegredoDiferente()
    {
        var token = CriarServico().Criar("cliente-1", "Ana", "12345678900");
        var handler = new JwtSecurityTokenHandler();

        Assert.Throws<SecurityTokenSignatureKeyNotFoundException>(() =>
            handler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = "SistemaBancario.Api",
                ValidateAudience = true,
                ValidAudience = "SistemaBancario.Frontend",
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("outra-chave-de-teste-com-mais-de-32-bytes")),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out _));
    }
}