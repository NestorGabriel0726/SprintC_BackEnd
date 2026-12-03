using System.IdentityModel.Tokens.Jwt;using System.Security.Claims;using System.Text;using Microsoft.IdentityModel.Tokens;
namespace SistemaBancario.Api.Services;
public sealed class TokenService(IConfiguration c)
{
 public string Criar(string id,string nome,string cpf){
 var secret=c["Jwt:Secret"]??throw new InvalidOperationException("Configure Jwt:Secret em User Secrets.");
 if(Encoding.UTF8.GetByteCount(secret)<32)throw new InvalidOperationException("Jwt:Secret precisa ter ao menos 32 bytes.");
 var key=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
 var token=new JwtSecurityToken(c["Jwt:Issuer"],c["Jwt:Audience"],new[]{new Claim(ClaimTypes.NameIdentifier,id),new Claim(ClaimTypes.Name,nome),new Claim("cpf",cpf)},expires:DateTime.UtcNow.AddHours(c.GetValue<int>("Jwt:ExpirationHours",2)),signingCredentials:new SigningCredentials(key,SecurityAlgorithms.HmacSha256));
 return new JwtSecurityTokenHandler().WriteToken(token);
 }
}