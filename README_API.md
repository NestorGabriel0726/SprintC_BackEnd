# Sprint 3 | Sistema bancário

API REST em ASP.NET Core (.NET 10) com MySQL 8.4, autenticação JWT e interface responsiva em Bootstrap. O projeto de console original continua na solução.

- [Backend e interface](https://github.com/NestorGabriel0726/SprintC_BackEnd/tree/feature/api-rest-jwt)
- [Banco SQL original e migração incremental](https://github.com/NestorGabriel0726/Sprint_SQL/tree/feature/schema-api)

## Executar localmente

Instale o SDK .NET 10, MySQL 8.4 e use VS Code ou uma versão do Visual Studio compatível com .NET 10. Execute os comandos na pasta que contém `SistemaBancario.slnx`.

No PowerShell, defina a conexão local e gere uma chave JWT de desenvolvimento:

```powershell
$env:ConnectionStrings__Banco = "Server=127.0.0.1;Port=3306;Database=sistema_bancario;User ID=root;Password=SUA_SENHA;"
$env:Jwt__Secret = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
dotnet restore SistemaBancario.slnx
dotnet tool restore
```

No Bash, use `export ConnectionStrings__Banco='...'` e `export Jwt__Secret="$(openssl rand -hex 32)"`. Não publique a senha nem a chave JWT no Git.

Escolha **uma** forma de configurar o banco:

1. **Banco novo:** com o MySQL iniciado e um usuário com permissão para criar o banco, execute `dotnet ef database update --project SistemaBancario.Api`. A migração cria o esquema. Não rode os scripts SQL no mesmo banco.
2. **Banco do projeto Sprint_SQL:** em uma instância de teste, execute primeiro `Sprint_SQL_Nestor_Gabriel_Oliveira_Ramos.sql` e depois `Sprint_SQL_API_Migration.sql` e `Sprint_SQL_API_Tipo_Conta.sql`, nessa ordem. Se o original já foi aplicado, execute só as migrações que ainda não foram aplicadas. Não aplique a migração inicial do EF sobre tabelas já criadas.

O banco de demonstração do SQL original não traz credenciais. Cadastre um usuário fictício pela interface. Credenciais antigas gravadas com BCrypt em versões prévias da API não são compatíveis com o novo `PasswordHasher` do ASP.NET Core; a API preserva os registros, mas essas credenciais não autenticam. Não apague nem reinicialize uma base que contenha dados necessários.

```bash
dotnet run --project SistemaBancario.Api
```

Abra [a interface](http://localhost:5080/) e [o Swagger](http://localhost:5080/swagger). No Swagger, registre ou autentique um usuário, copie o campo `token` e use **Authorize**. O cabeçalho usado é `Authorization: Bearer <token>`.

## Demonstração

1. Cadastre um cliente fictício e entre com CPF e senha.
2. Crie uma conta corrente e deposite R$ 100,00.
3. Saque R$ 10,00. O débito é de R$ 12,50 (inclui taxa de R$ 2,50); o saldo fica em R$ 87,50. Confira as duas movimentações no histórico.
4. Crie outra conta sem movimentações para demonstrar edição e exclusão. Contas com movimentações ou vínculos não podem ser alteradas ou excluídas.
5. Sem um token, o endpoint de contas retorna 401. A API filtra as operações pelo titular autenticado.

A interface utiliza `fetch` e os quatro verbos do desafio: GET, POST, PUT e DELETE. Os controllers recebem e validam DTOs, os serviços coordenam as operações, os modelos preservam as regras de cada tipo de conta e o repositório persiste dados com EF Core via Pomelo. A atualização do saldo e o registro da transação ocorrem juntos, sob bloqueio da conta.

## Testes

Configure `SCT_TEST_DB` com uma conexão para **um banco descartável, já migrado** e `Jwt__Secret` com uma chave de teste. Rode `dotnet test SistemaBancario.slnx`. Para executar só os testes unitários sem MySQL:

```bash
dotnet test SistemaBancario.Api.Tests --filter 'FullyQualifiedName!~ApiIntegrationTests'
```

O GitHub Actions valida separadamente o esquema criado por migrations do EF Core e o banco criado pelo SQL original com a migração incremental.

> As seis versões diretas da API são as do material da aula. O Pomelo 9.0.0 traz o MySqlConnector 2.4.0 como dependência transitiva. Para a atividade, mantenha o MySQL local e use dados fictícios. Antes de expor o projeto em rede, revise o [aviso de segurança do conector](https://github.com/mysql-net/MySqlConnector/security/advisories/GHSA-473q-m89c-ghf8) e atualize a dependência ou configure TLS com CA explícita.
