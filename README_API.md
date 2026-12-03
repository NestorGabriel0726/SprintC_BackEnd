# API REST — Sistema Bancário

A API ASP.NET Core em .NET 10 complementa o projeto console original, que permanece preservado. A solução mantém o modelo orientado a objetos com `ContaBancaria` abstrata e as subclasses `ContaCorrente`, `ContaPoupanca` e `ContaEmpresarial`. A API usa `decimal` para valores monetários, MySQL para persistência e JWT Bearer para autenticação.

## Preparação do ambiente

1. Instale o .NET 10 SDK e MySQL 8.0.16 ou superior.
2. Execute o script original `Sprint_SQL_Nestor_Gabriel_Oliveira_Ramos.sql` do repositório `Sprint_SQL`.
3. Execute `Sprint_SQL_API_Migration.sql` do repositório `Sprint_SQL`. A migração adiciona a tabela de autenticação e os parâmetros das modalidades bancárias sem recriar as tabelas originais.
4. Na pasta `SistemaBancario.Api`, configure os segredos localmente; não coloque senhas ou chaves no Git:

   ```powershell
   dotnet user-secrets init
   dotnet user-secrets set "Jwt:Secret" "SUBSTITUA_POR_UMA_CHAVE_ALEATORIA_COM_PELO_MENOS_32_BYTES"
   dotnet user-secrets set "ConnectionStrings:Banco" "Server=localhost;Port=3306;Database=sistema_bancario;User ID=root;Password=SUA_SENHA;"
   ```

5. Na raiz da solução, execute:

   ```powershell
   dotnet restore SistemaBancario.slnx
   dotnet run --project SistemaBancario.Api
   ```

6. Abra a URL exibida no terminal. A documentação interativa fica em `/swagger` e o frontend fica na página inicial.

## Autenticação

- `POST /api/auth/registrar`: cadastra um novo cliente e gera o primeiro token.
- `POST /api/auth/login`: valida CPF e senha e gera um token.
- O CPF é aceito com ou sem pontuação, mas deve conter 11 dígitos.
- A senha é armazenada com BCrypt; a senha em texto puro nunca é gravada.
- As rotas de contas exigem `Authorization: Bearer <token>`.
- O JWT valida emissor, público-alvo, assinatura e expiração. O titular é identificado pela claim `NameIdentifier`.

## Rotas

| Método | Rota | Finalidade |
|---|---|---|
| GET | `/api/health` | Verificar disponibilidade |
| GET | `/api/contas` | Listar contas do titular autenticado |
| GET | `/api/contas/{numero}` | Consultar uma conta |
| POST | `/api/contas` | Criar conta corrente, poupança ou empresarial |
| PUT | `/api/contas/{numero}` | Alterar modalidade de conta sem saldo, movimentações ou vínculos |
| DELETE | `/api/contas/{numero}` | Excluir conta sem saldo, movimentações ou vínculos |
| POST | `/api/contas/{numero}/depositos` | Depositar |
| POST | `/api/contas/{numero}/saques` | Sacar; conta corrente cobra a taxa cadastrada |
| POST | `/api/contas/{numero}/rendimento` | Aplicar rendimento em poupança |
| POST | `/api/contas/{numero}/emprestimos` | Solicitar empréstimo empresarial dentro do limite |
| GET | `/api/contas/{numero}/transacoes` | Consultar histórico |

Os depósitos, saques, rendimentos e empréstimos atualizam saldo, limite quando aplicável e histórico dentro de uma transação SQL com bloqueio `FOR UPDATE`. O identificador do titular no JWT restringe todas as consultas e operações às próprias contas.

**Sobre os métodos HTTP:** os quatro métodos convencionais pedidos para esta API são GET, POST, PUT e DELETE. SET não é um verbo HTTP.

## Testes automatizados

A suíte inclui testes unitários das regras de domínio e da validação JWT, além de um teste HTTP integrado que executa cadastro, login, isolamento por titular, CRUD, movimentações, rendimento e empréstimo contra MySQL.

Para rodar localmente, mantenha o MySQL ativo, prepare o banco de teste com `SistemaBancario.Api.Tests/schema-test.sql` e defina a variável de ambiente da connection string:

```powershell
$env:SCT_TEST_DB = "Server=localhost;Port=3306;Database=sistema_bancario;User ID=root;Password=SUA_SENHA;"
dotnet test SistemaBancario.slnx --configuration Release
```

O GitHub Actions prepara um MySQL isolado e executa a mesma suíte automaticamente nos pushes da branch `feature/api-rest-jwt`.

## Escopo e segurança

- O projeto console original e suas classes originais continuam separados e preservados.
- Não comite `appsettings.Development.json`, senhas, JWT secrets ou connection strings pessoais.
- O script SQL original inclui dados fictícios demonstrativos. Os CPFs desses clientes não possuem senha na API; faça um cadastro novo com um CPF de teste não utilizado.
- A alteração de modalidade é permitida somente enquanto a conta não tiver saldo, transações, cartões ou empréstimos vinculados.
