# Micro-ondas Digital — Nível 4


Este é um projeto que simula funcionalidades de um micro-ondas, feito utilizando ASP.NET MVC 5 / Web API 2 em .NET Framework 4.8 que implementa todos os requisitos dos níveis 1 a 4 da avaliação.

# 🚀 Como executar

## Pré-requisitos

- Visual Studio 2022
- .NET / .NET Framework compatível com o projeto
- Navegador web

## Executando

1. Clone o repositório:

```bash
git clone https://github.com/LuisEifler/MicroOndas.git
```

2. Abra a solução:

```text
MicroondasDigital.sln
```

3. Defina o projeto de interface como projeto de inicialização.

4. Execute utilizando:

```text
F5
```

ou

```text
Ctrl + F5
```

---

No primeiro acesso, configure um usuário e uma senha com pelo menos 8 caracteres.
Todas as funções permanecem bloqueadas até que a autenticação da API seja concluída. O Bearer Token é mantido somente durante a sessão da aba do navegador.

## Regras implementadas

- Aquecimento manual entre 1 e 120 segundos, potência de 1 a 10 e potência padrão 10.
- Início rápido de 30 segundos na potência 10.
- Acréscimo de 30 segundos apenas durante aquecimento manual.
- String de aquecimento proporcional à potência, pausa, retomada e cancelamento.
- Contagem baseada no tempo transcorrido no servidor, mesmo que a aba deixe de consultar a API por alguns segundos.
- Cinco programas predefinidos imutáveis com caracteres exclusivos.
- Cadastro, edição e exclusão de programas customizados persistidos em JSON.
- API completa protegida por Bearer Token.
- Credenciais persistidas com SHA-256, salt aleatório de 256 bits e comparação em tempo constante.
- Exceção específica de negócio, respostas padronizadas e log de exceções inesperadas.
- Testes unitários da camada de negócio.

## Endpoints

### Autenticação

- `GET /api/auth/setup-status`
- `POST /api/auth/configure`
- `POST /api/auth/token`
- `GET /api/auth/status`

### Aquecimento

- `GET /api/heating/status`
- `POST /api/heating/start`
- `POST /api/heating/add-30-seconds`
- `POST /api/heating/pause-cancel`
- `POST /api/heating/cancel`

### Programas

- `GET /api/programs`
- `GET /api/programs/{id}`
- `POST /api/programs`
- `PUT /api/programs/{id}`
- `DELETE /api/programs/{id}`

Todos os endpoints, exceto a configuração inicial e a geração do token, exigem o cabeçalho `Authorization: Bearer {token}`.

## Persistência e segurança

Os arquivos são criados em `MicroOndas/App_Data`:

- `programas-customizados.json`: programas criados pelo usuário.
- `credentials.json`: usuário, salt e hash da senha; a senha nunca é persistida.
- Os Bearer Tokens são aleatórios, expiram em 8 horas e permanecem somente na memória do processo.
- `Logs/errors-AAAAMMDD.log`: exceções inesperadas com contexto, inner exception e stack trace.

O enunciado menciona “SHA1 (256 bits)”. Como SHA-1 produz somente 160 bits, esta implementação adota SHA-256, que corresponde ao tamanho solicitado e evita o algoritmo SHA-1 obsoleto.

Não há connection string porque a persistência escolhida é JSON, conforme permitido no Nível 3. Portanto, a exigência condicional de criptografia e documentação de connection string não se aplica.

## Decisões sobre ambiguidades do enunciado

- O limite de 120 segundos se aplica ao modo manual. Programas podem ter tempos maiores.
- O acréscimo de 30 segundos pode fazer o tempo manual ultrapassar 120 segundos, pois ocorre após a validação do início e não recebeu limite próprio no enunciado.


>  This is a challenge by [Coodesh](https://coodesh.com/)
