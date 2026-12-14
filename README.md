# BancoAula API

Projeto desenvolvido para o SC TECH - Carreira Backend ASP.NET C#.
Projeto Final Avaliativo do Módulo 01.

## Sobre o projeto

API REST desenvolvida em C# para gerenciamento de operações
bancárias, utilizando arquitetura em camadas e banco de dados relacional.

## Tecnologias utilizadas

- C#
- .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- SQL Server
- Swagger / OpenAPI
- Git e GitHub

## Funcionalidades

- Cadastro e gerenciamento de agências e clientes
- Abertura, consulta e encerramento de contas
- Depósitos, saques e transferências
- Extrato bancário com filtros
- Solicitação e análise de empréstimos
- Cálculo de parcelas pela Tabela Price
- Pagamento de parcelas
- Emissão de cartões de crédito
- Registro de compras
- Consulta e pagamento de faturas
- Tratamento global de exceções

## Arquitetura

| Camada | Responsabilidade |
|---|---|
| Controllers | Requisições e respostas HTTP |
| Services | Regras de negócio |
| Repositories | Persistência dos dados |
| Models | Entidades e enumerações |
| Dtos | Entrada e saída de dados |
| Data | BancoContext e migrations |
| Middlewares | Tratamento global de erros |
| Exceptions | Exceções personalizadas |

## Como executar

### Pré-requisitos

- Git
- SDK .NET 10
- SQL Server Express LocalDB
- PowerShell

### Clonar o repositório

```powershell
git clone https://github.com/RenanMeneghelli/bancoaula-api.git
Set-Location bancoaula-api
```

### Restaurar dependências

```powershell
dotnet tool restore
dotnet restore src/BancoAula.Api
dotnet build src/BancoAula.Api
```

### Configurar a conexão

Execute no PowerShell e mantenha o mesmo terminal aberto.

```powershell
$env:ConnectionStrings__Padrao = "Server=(localdb)\MSSQLLocalDB;Database=BancoAulaDev;Trusted_Connection=True;TrustServerCertificate=True"
```

### Criar e atualizar o banco de dados

```powershell
dotnet ef database update --project src/BancoAula.Api -- --environment Development
```

O script SQL gerado pelas migrations também está disponível em
[database/BancoAula.sql](database/BancoAula.sql).

### Iniciar a aplicação

```powershell
dotnet run --project src/BancoAula.Api --launch-profile http
```

### Acessar a documentação

[Swagger UI](http://localhost:5018/swagger)

[OpenAPI](http://localhost:5018/openapi/v1.json)

## Exemplos de utilização

### Criar agência

POST /api/agencias

```json
{
  "nome": "Agencia Central",
  "cidade": "Campo Grande"
}
```

### Realizar depósito

POST /api/contas/1/depositos

```json
{
  "valor": 1000.00
}
```

### Consultar extrato

GET /api/contas/1/extrato

### Registrar uma compra

POST /api/cartoes/1/compras

```json
{
  "descricao": "Supermercado",
  "valor": 350.00
}
```

Substitua os identificadores pelos IDs cadastrados no banco.

## Tratamento de erros

A aplicação utiliza middleware global e ProblemDetails
para padronizar as respostas de erro.

| Código HTTP | Significado |
|---|---|
| 200 | Consulta realizada |
| 201 | Recurso criado |
| 204 | Operação concluída |
| 400 | Dados inválidos |
| 404 | Recurso não encontrado |
| 409 | Conflito de dados |
| 422 | Violação de regra de negócio |
| 500 | Erro interno |
