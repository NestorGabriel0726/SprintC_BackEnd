# API REST — Sistema Bancário

A API ASP.NET Core .NET 10 complementa o projeto console original, que permanece preservado. A API contém modelo de domínio orientado a objetos com ContaBancaria abstrata e subclasses ContaCorrente, ContaPoupanca e ContaEmpresarial. Os valores monetários usam decimal.

## Preparação
1. Instale .NET 10 SDK e MySQL 8+.
2. Execute o script original do repositório Sprint_SQL.
3. Execute Sprint_SQL_API_Migration.sql do repositório Sprint_SQL.
4. Na pasta SistemaBancario.Api, configure segredos (não os publique no Git):
   dotnet user-secrets init
   dotnet user-secrets set "Jwt:Secret" "COLOQUE_UM_SEGREDO_ALEATORIO_COM_PELO_MENOS_32_BYTES"
   dotnet user-secrets set "ConnectionStrings:Banco" "Server=localhost;Port=3306;Database=sistema_bancario;User ID=root;Password=SUA_SENHA;"
5. Execute dotnet restore e dotnet run. Abra a URL do terminal; Swagger fica em /swagger.

## Rotas
- GET /api/health (público)
- POST /api/auth/registrar e POST /api/auth/login (públicos)
- GET /api/contas e GET /api/contas/{n}
- POST /api/contas
- PUT /api/contas/{n}
- DELETE /api/contas/{n}
- POST /api/contas/{n}/depositos
- POST /api/contas/{n}/saques
- GET /api/contas/{n}/transacoes

As rotas de contas exigem Authorization: Bearer <token>. JWT valida emissor, público-alvo, assinatura e expiração. Senhas são armazenadas com BCrypt. Operações financeiras atualizam saldo e histórico em uma transação SQL com bloqueio FOR UPDATE. O identificador do titular no token limita o acesso às próprias contas.

Observação: SET não é verbo HTTP. Os quatro métodos convencionais são GET, POST, PUT e DELETE.

A primeira versão disponibiliza CRUD, depósitos, saques e histórico. Recursos de rendimento automático, taxa da conta corrente e empréstimo empresarial ainda não foram expostos como rotas; as classes específicas preservam essas regras no modelo de domínio.
