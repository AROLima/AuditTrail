# AuditTrail

> Biblioteca modular de auditoria para aplicações .NET, desenvolvida com foco em SOLID, baixo acoplamento, testabilidade e extensibilidade.

**Status:** em desenvolvimento — estrutura inicial e infraestrutura de desenvolvimento configuradas. Os contratos, as regras de negócio e a persistência descritos neste documento representam o planejamento da primeira versão.

## Sumário

- [Visão geral](#visão-geral)
- [Escopo](#escopo)
- [Regras de negócio](#regras-de-negócio)
- [Arquitetura](#arquitetura)
- [Modelo de domínio](#modelo-de-domínio)
- [Fluxos de execução](#fluxos-de-execução)
- [Aplicação dos princípios SOLID](#aplicação-dos-princípios-solid)
- [Tecnologias](#tecnologias)
- [Ambiente de desenvolvimento](#ambiente-de-desenvolvimento)
- [Estratégia de testes](#estratégia-de-testes)
- [Roadmap](#roadmap)
- [Decisões arquiteturais e limitações](#decisões-arquiteturais-e-limitações)

## Visão geral

O AuditTrail tem como objetivo fornecer um mecanismo reutilizável de registro e consulta de eventos de auditoria. Em vez de implementar uma solução de auditoria diferente em cada sistema, uma aplicação poderá consumir a biblioteca e registrar acontecimentos relevantes por meio de contratos padronizados.

Exemplos de uso:

- **Service Desk:** registrar abertura, resolução e encerramento de chamados.
- **E-commerce:** acompanhar alterações de pedidos e preços.
- **Sistemas administrativos:** registrar alterações cadastrais e ações de usuários.
- **Sistemas de autenticação:** registrar eventos de login e logout informados pela aplicação.

```mermaid
flowchart TD
    SD[ServiceDesk] --> AT[AuditTrail.Core]
    EC[E-commerce] --> AT
    ADM[Sistema administrativo] --> AT
    AT --> PORT[Contratos de persistência]
    PG[Adaptador PostgreSQL] -. implementa .-> PORT
    FUT[Outros adaptadores futuros] -. implementam .-> PORT
    PG --> DB[(PostgreSQL)]
```

O núcleo da biblioteca não conhece os sistemas consumidores nem depende de um mecanismo específico de armazenamento. O adaptador PostgreSQL será a primeira implementação concreta.

## Escopo

### Primeira versão (MVP)

- Registrar eventos de auditoria associados a um ator, uma ação e uma entidade.
- Registrar data e hora em UTC.
- Permitir snapshots opcionais do estado anterior e posterior, em JSON.
- Validar os dados obrigatórios de um evento.
- Persistir eventos em PostgreSQL utilizando Entity Framework Core.
- Consultar eventos, inicialmente pelo tipo e identificador da entidade, em ordem cronológica e com paginação limitada.
- Expor contratos independentes para operações de escrita e leitura.
- Disponibilizar uma aplicação de console como exemplo de consumo.
- Cobrir as regras de negócio com testes unitários e verificar a persistência com testes de integração.

### Fora do escopo inicial

- Painel administrativo, interface gráfica ou API HTTP própria.
- Autenticação e autorização dos usuários da aplicação consumidora.
- Captura automática de todas as operações de um sistema.
- Mensageria, processamento distribuído e arquitetura de microsserviços.
- Event Sourcing, reconstrução de estado e CQRS completo.
- Garantias de inviolabilidade criptográfica, armazenamento WORM e conformidade regulatória certificada.

### Evoluções possíveis

Novos adaptadores (SQLite, armazenamento em arquivos ou outros bancos), publicação de pacotes NuGet, integração com injeção de dependência do ASP.NET Core, filtros adicionais, políticas de retenção e integração transacional com os sistemas consumidores.

## Regras de negócio

1. Cada evento deve possuir um identificador único (`Guid`).
2. O ator, a ação, o tipo da entidade e seu identificador são obrigatórios e não podem conter apenas espaços em branco.
3. A data de ocorrência será gerada em UTC pelo módulo no momento do registro, por meio de um relógio substituível em testes.
4. Os estados anterior e posterior são opcionais. Quando fornecidos, devem representar JSON válido.
5. Um evento registrado não pode ser alterado ou excluído por meio da API pública da biblioteca.
6. O módulo não executa a ação de negócio; ele registra a ação informada pelo consumidor.
7. Dados sensíveis, senhas, tokens e segredos não devem ser incluídos nos snapshots.
8. Falhas de persistência devem ser comunicadas ao consumidor; o módulo não deve reportar sucesso se o registro falhou.

A restrição de edição e exclusão é uma regra da API da biblioteca. Ela não impede alterações realizadas diretamente por usuários privilegiados no banco de dados.

## Arquitetura

A arquitetura será modular, inspirada na Clean Architecture e na separação entre núcleo e adaptadores. Não é necessário reproduzir todas as camadas de uma aplicação completa: o AuditTrail é uma biblioteca, não um sistema independente com interface própria.

### Estrutura proposta

```text
AuditTrail/
├── src/
│   ├── AuditTrail.Core/
│   │   ├── Entities/
│   │   │   └── AuditEvent.cs
│   │   ├── Contracts/
│   │   │   ├── IAuditWriter.cs
│   │   │   └── IAuditReader.cs
│   │   ├── Models/
│   │   └── Services/
│   │       └── AuditService.cs
│   └── AuditTrail.PostgreSql/
│       ├── Persistence/
│       │   ├── AuditDbContext.cs
│       │   └── Configurations/
│       ├── Repositories/
│       │   └── PostgreSqlAuditRepository.cs
│       └── Migrations/
├── samples/
│   └── AuditTrail.Console/
│       └── Program.cs
├── tests/
│   ├── AuditTrail.Tests/
│   └── AuditTrail.IntegrationTests/   # etapa futura
├── compose.yaml
├── .env                              # local; não versionar
├── .gitignore
├── AuditTrail.slnx                    # ou AuditTrail.sln
└── README.md
```

A árvore representa a estrutura desejada; nem todos os arquivos ou projetos foram criados nesta etapa.

### Responsabilidades dos projetos

| Projeto | Responsabilidade |
| --- | --- |
| `AuditTrail.Core` | Entidade, invariantes, contratos e serviço de auditoria. Sem dependência de EF Core ou PostgreSQL. |
| `AuditTrail.PostgreSql` | Implementação dos contratos de persistência, mapeamento relacional e migrations. |
| `AuditTrail.Console` | Composição das dependências e demonstração de uso. |
| `AuditTrail.Tests` | Testes unitários do núcleo com substitutos das dependências. |
| `AuditTrail.IntegrationTests` | Testes futuros do adaptador com PostgreSQL real. |

### Direção das dependências de código

```mermaid
flowchart TD
    CONSOLE[AuditTrail.Console] --> CORE[AuditTrail.Core]
    CONSOLE --> PG[AuditTrail.PostgreSql]
    PG --> CORE
    PG --> EF[EF Core / Npgsql]
    TEST[AuditTrail.Tests] --> CORE
    IT[IntegrationTests - futuro] --> PG
```

As setas indicam referências entre projetos ou dependências de bibliotecas. O núcleo não referencia a infraestrutura. A aplicação consumidora escolhe e fornece a implementação concreta.

### Componentes e contratos

```mermaid
classDiagram
    class AuditService {
        +RecordAsync(request, cancellationToken)
        +GetByEntityAsync(query, cancellationToken)
    }
    class AuditEvent {
        +Guid Id
        +string ActorId
        +string Action
        +string EntityType
        +string EntityId
        +string OldValues
        +string NewValues
        +DateTimeOffset OccurredAt
    }
    class IAuditWriter {
        <<interface>>
        +AppendAsync(event, cancellationToken)
    }
    class IAuditReader {
        <<interface>>
        +GetByEntityAsync(query, cancellationToken)
    }
    class PostgreSqlAuditRepository
    class AuditDbContext
    AuditService --> IAuditWriter : depende de
    AuditService --> IAuditReader : depende de
    AuditService ..> AuditEvent : cria
    PostgreSqlAuditRepository ..|> IAuditWriter : implementa
    PostgreSqlAuditRepository ..|> IAuditReader : implementa
    PostgreSqlAuditRepository --> AuditDbContext : utiliza
```

Os nomes e assinaturas são ilustrativos e poderão ser refinados durante a implementação. `OldValues` e `NewValues` serão anuláveis (`string?`) no modelo inicial. O relógio e os tipos de entrada/consulta foram omitidos do diagrama para facilitar a leitura.

## Modelo de domínio

`AuditEvent` representa um fato de auditoria ocorrido em um sistema consumidor. A entidade deverá proteger suas invariantes e impedir alterações arbitrárias depois de criada.

| Atributo | Tipo C# proposto | Descrição |
| --- | --- | --- |
| `Id` | `Guid` | Identificador único do evento. |
| `ActorId` | `string` | Identificador do usuário, serviço ou processo responsável. |
| `Action` | `string` | Ação informada pelo consumidor, como `TicketResolved`. |
| `EntityType` | `string` | Tipo da entidade afetada, como `Ticket`. |
| `EntityId` | `string` | Identificador da entidade no sistema de origem. |
| `OldValues` | `string?` | Snapshot anterior, em JSON válido, quando aplicável. |
| `NewValues` | `string?` | Snapshot posterior, em JSON válido, quando aplicável. |
| `OccurredAt` | `DateTimeOffset` | Instante UTC atribuído ao evento pelo módulo. |

Os snapshots são opcionais: em uma criação, o estado anterior pode não existir; em uma exclusão, o estado posterior pode não existir. A modelagem usa identificadores textuais para aceitar diferentes sistemas de origem sem depender de seus modelos de domínio.

### Modelo de persistência inicial

```mermaid
erDiagram
    AUDIT_EVENTS {
        uuid id PK
        text actor_id
        text action
        text entity_type
        text entity_id
        jsonb old_values "Nullable"
        jsonb new_values "Nullable"
        timestamptz occurred_at
    }
```

A tabela é independente das tabelas do sistema consumidor. `actor_id` e `entity_id` não serão chaves estrangeiras para essas tabelas. Está previsto um índice composto por tipo da entidade, identificador, instante e identificador do evento, para favorecer consultas paginadas com ordenação determinística. A configuração definitiva será realizada na etapa de EF Core.

### Exemplo de evento

Registro ilustrativo de resolução de um chamado do ServiceDesk:

```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "actorId": "user-42",
  "action": "TicketResolved",
  "entityType": "Ticket",
  "entityId": "ticket-128",
  "oldValues": {
    "status": "InProgress"
  },
  "newValues": {
    "status": "Resolved"
  },
  "occurredAt": "2026-12-11T06:00:00Z"
}
```

O exemplo mostra a representação lógica do evento, não o formato de uma API HTTP existente.

## Fluxos de execução

### Registro de um evento

```mermaid
sequenceDiagram
    participant A as Aplicação consumidora
    participant S as AuditService
    participant E as AuditEvent
    participant W as IAuditWriter
    participant R as Adaptador PostgreSQL
    participant D as PostgreSQL
    A->>S: RecordAsync(request)
    S->>E: Criar e validar evento
    alt Evento válido
        E-->>S: Evento imutável
        S->>W: AppendAsync(event)
        Note over W,R: Despacho para implementação injetada
        W->>R: Executar operação
        R->>D: INSERT
        alt Persistência bem-sucedida
            D-->>R: Confirmação
            R-->>S: Registro concluído
            S-->>A: Identificador do evento
        else Falha de persistência
            D-->>R: Erro
            R-->>S: Falha
            S-->>A: Erro comunicado
        end
    else Evento inválido
        E-->>S: Erro de validação
        S-->>A: Erro comunicado
    end
```

A entidade protege as regras de criação. O serviço coordena o fluxo, e o adaptador realiza a persistência. O serviço não contém instruções SQL nem acessa diretamente o `DbContext`.

### Consulta de eventos

```mermaid
sequenceDiagram
    participant A as Aplicação consumidora
    participant S as AuditService
    participant R as IAuditReader
    participant P as Adaptador PostgreSQL
    participant D as PostgreSQL
    A->>S: GetByEntityAsync(query)
    S->>R: Consultar eventos
    R->>P: Executar implementação
    P->>D: SELECT com filtros e paginação
    D-->>P: Registros ordenados
    P-->>S: Eventos
    S-->>A: Resultado da consulta
```

As interfaces nos diagramas representam os contratos utilizados pelo serviço, não processos adicionais em execução.

## Aplicação dos princípios SOLID

SOLID será utilizado como um conjunto de princípios para orientar decisões de design. O objetivo é reduzir o impacto das mudanças, e não maximizar a quantidade de interfaces ou classes.

### S — Single Responsibility Principle (SRP)

**Princípio da Responsabilidade Única:** uma unidade de software deve ter um único motivo de mudança, associado à responsabilidade que atende.

```mermaid
flowchart TD
    A[AuditEvent] --> B[Regras e invariantes do evento]
    C[AuditService] --> D[Coordenação dos casos de uso]
    E[PostgreSqlAuditRepository] --> F[Persistência e consulta]
    G[Program] --> H[Configuração e composição]
```

Uma mudança nas regras de validade de um evento afeta `AuditEvent`; uma mudança na maneira de persistir afeta o adaptador. A lógica do domínio não deve mudar simplesmente porque o banco de dados mudou.

### O — Open/Closed Principle (OCP)

**Princípio Aberto/Fechado:** componentes devem permitir extensões de comportamento sem exigir modificações desnecessárias no código existente.

```mermaid
flowchart TD
    S[AuditService] --> I[IAuditWriter]
    P[PostgreSqlAuditRepository] -. implementa .-> I
    F[FileAuditRepository - futuro] -. implementa .-> I
    Q[SQLiteAuditRepository - futuro] -. implementa .-> I
```

Um novo adaptador poderá ser implementado sem modificar `AuditService`, desde que respeite os contratos existentes. A composição da aplicação poderá mudar para selecionar o novo adaptador. Novos requisitos de negócio ainda poderão exigir mudanças no núcleo.

### L — Liskov Substitution Principle (LSP)

**Princípio da Substituição de Liskov:** implementações de uma abstração devem poder ser substituídas sem violar as expectativas comportamentais de quem a utiliza.

```mermaid
flowchart TD
    C[Consumidor do contrato] --> I[IAuditWriter / IAuditReader]
    P[PostgreSQL] -. respeita .-> I
    M[Implementação em memória - testes] -. respeita .-> I
    F[Outro adaptador - futuro] -. respeita .-> I
    I --> R[Regras observáveis do contrato]
```

Por exemplo, o contrato de escrita não deve permitir que um adaptador silenciosamente sobrescreva um evento existente ou informe sucesso sem ter registrado o evento. O contrato de consulta deve preservar os filtros e a ordenação especificados. Uma implementação em memória pode ser usada em testes do núcleo, mas não substitui testes das garantias de durabilidade do PostgreSQL.

### I — Interface Segregation Principle (ISP)

**Princípio da Segregação de Interfaces:** consumidores não devem depender de operações que não utilizam.

```mermaid
flowchart TD
    W[Fluxo de registro] --> IW[IAuditWriter]
    Q[Fluxo de consulta] --> IR[IAuditReader]
    P[PostgreSqlAuditRepository] -. implementa .-> IW
    P -. implementa .-> IR
```

A interface de escrita oferece somente a operação de adicionar eventos; a de leitura oferece operações de consulta. Não existe um repositório CRUD genérico que obrigue a disponibilizar `Update` e `Delete`, incompatíveis com o escopo do módulo.

Assinaturas planejadas (ainda não implementadas):

```csharp
public interface IAuditWriter
{
    Task AppendAsync(
        AuditEvent auditEvent,
        CancellationToken cancellationToken = default);
}

public interface IAuditReader
{
    Task<IReadOnlyList<AuditEvent>> GetByEntityAsync(
        AuditQuery query,
        CancellationToken cancellationToken = default);
}
```

### D — Dependency Inversion Principle (DIP)

**Princípio da Inversão de Dependência:** políticas de alto nível não devem depender diretamente de detalhes de baixo nível. Ambos devem depender de abstrações, e os detalhes devem depender das abstrações que implementam.

```mermaid
flowchart LR
    subgraph Antes[Sem inversão]
        S1[AuditService] --> P1[PostgreSQL concreto]
    end
    subgraph Depois[Com inversão]
        S2[AuditService] --> I[IAuditWriter]
        P2[PostgreSqlAuditRepository] -. implementa .-> I
    end
```

No AuditTrail, os contratos de persistência pertencem ao `Core`. O adaptador PostgreSQL referencia o núcleo para implementar esses contratos. A dependência de código aponta para a abstração, mesmo que, durante a execução, o serviço utilize o adaptador para gravar no banco.

Exemplo conceitual de injeção pelo construtor:

```csharp
public sealed class AuditService
{
    private readonly IAuditWriter _writer;
    private readonly IAuditReader _reader;

    public AuditService(IAuditWriter writer, IAuditReader reader)
    {
        _writer = writer;
        _reader = reader;
    }

    // Casos de uso serão implementados nas próximas etapas.
}
```

A injeção de dependência é uma técnica que ajuda a aplicar DIP, mas não é sinônimo do princípio. O aspecto central é a direção das dependências e a propriedade dos contratos.

### Resumo

| Princípio | Decisão no AuditTrail | Benefício |
| --- | --- | --- |
| SRP | Separar domínio, coordenação e persistência. | Mudanças localizadas. |
| OCP | Extender por adaptadores. | Novos armazenamentos sem reescrever o serviço. |
| LSP | Definir e testar contratos comportamentais. | Substituições previsíveis. |
| ISP | Separar leitura de escrita. | Dependências específicas e ausência de CRUD indevido. |
| DIP | Declarar contratos no núcleo. | Independência da infraestrutura. |

## Tecnologias

| Tecnologia | Finalidade |
| --- | --- |
| C# / .NET | Implementação da biblioteca. |
| PostgreSQL 17 | Banco relacional, com suporte a JSONB. |
| Entity Framework Core | Mapeamento e persistência de dados (planejado). |
| Npgsql | Provider PostgreSQL para EF Core (planejado). |
| Docker / Docker Compose | Infraestrutura local reproduzível. |
| xUnit | Testes automatizados. |
| Git | Controle de versão. |
| Mermaid | Documentação de arquitetura e fluxos. |
| NuGet | Distribuição futura do módulo. |

## Ambiente de desenvolvimento

### Pré-requisitos

- SDK .NET compatível com os frameworks definidos nos arquivos `.csproj`.
- Docker Engine em execução e Docker Compose disponível.
- Git.

### Infraestrutura local

```mermaid
flowchart LR
    subgraph Host[Fedora / máquina local]
        APP[Aplicação .NET]
        subgraph Docker[Docker Compose - AuditTrail]
            DB[(PostgreSQL 17)]
            V[(Volume postgres_data)]
            DB --- V
        end
        APP -->|127.0.0.1:5433 para 5432| DB
    end
```

| Configuração | Valor de desenvolvimento |
| --- | --- |
| Imagem | `postgres:17-alpine` |
| Host | `127.0.0.1` |
| Porta publicada | `5433` |
| Porta interna | `5432` |
| Banco e usuário | `audittrail` |
| Senha | Variável `POSTGRES_PASSWORD` no arquivo `.env` |
| Volume | `postgres_data` |

Crie o `.env` na raiz com uma senha exclusivamente local, caso ainda não exista:

```dotenv
POSTGRES_PASSWORD=substitua_por_uma_senha_local
```

Não versione o `.env`. Em uma instalação que já possui volume inicializado, alterar essa variável não redefine automaticamente a senha existente do banco.

### Comandos

Execute na raiz do repositório:

```bash
docker compose up -d
docker compose ps
dotnet build
dotnet test
```

| Comando | Explicação |
| --- | --- |
| `docker compose up -d` | Cria e inicia os serviços declarados no Compose; `-d` executa em segundo plano. |
| `docker compose ps` | Lista os containers associados ao projeto Compose e seus estados. |
| `dotnet build` | Restaura as dependências necessárias e compila a solution. |
| `dotnet test` | Compila e executa os testes automatizados disponíveis. |
| `docker compose stop` | Interrompe os serviços sem remover containers ou volumes. |
| `docker compose start` | Inicia novamente os containers existentes. |
| `docker compose down` | Interrompe e remove containers e redes gerenciados pelo projeto, preservando os volumes nomeados por padrão. |

> **Atenção:** `docker compose down -v` remove os volumes gerenciados pelo Compose (`-v` significa `--volumes`) e pode apagar os dados de desenvolvimento. Use somente quando desejar reinicializar o banco.

A conexão ao PostgreSQL é feita pela porta `5433` a partir do host. A configuração do EF Core e as migrations serão acrescentadas quando o adaptador for implementado. O console ainda não é uma demonstração funcional de auditoria.

## Estratégia de testes

Os testes serão organizados em três níveis complementares:

| Tipo | O que verificar |
| --- | --- |
| Unitário — domínio | Campos obrigatórios, geração de identificador, JSON inválido e invariantes de criação. |
| Unitário — serviço | Coordenação do registro, uso do relógio, chamada ao contrato correto e propagação de falhas. |
| Integração — adaptador | Inserção e leitura reais no PostgreSQL, mapeamento JSONB, paginação, unicidade e comportamento do contrato. |

Os testes unitários devem executar sem depender de Docker ou de um banco de dados. Os testes de integração deverão usar um banco ou ambiente isolado, sem apagar dados da instalação de desenvolvimento.

Adotaremos o padrão AAA:

- **Arrange:** preparar dados e dependências.
- **Act:** executar a operação que será testada.
- **Assert:** verificar o comportamento esperado.

Sempre que um novo adaptador for criado, testes de contrato deverão confirmar que ele atende às mesmas garantias observáveis de leitura e escrita.

## Roadmap

- [x] Criar a solution.
- [ ] Confirmar a criação dos quatro projetos iniciais.
- [x] Configurar PostgreSQL com Docker Compose.
- [ ] Confirmar referências, compilação e conectividade do ambiente, caso ainda não verificadas.
- [ ] Documentar e implementar `AuditEvent` e suas invariantes.
- [ ] Escrever testes unitários da entidade.
- [ ] Definir contratos e modelos de entrada e consulta.
- [ ] Implementar `AuditService` e testar seus casos de uso.
- [ ] Implementar o adaptador PostgreSQL com EF Core e migrations.
- [ ] Criar testes de integração e de contrato.
- [ ] Demonstrar o registro e a consulta pelo console.
- [ ] Avaliar integração com ASP.NET Core e empacotamento NuGet.

## Decisões arquiteturais e limitações

- **Núcleo independente:** o `Core` não depende de um banco ou framework de persistência.
- **Persistência append-only na API:** não serão expostas operações de alteração ou exclusão de eventos. Isso não equivale a armazenamento inviolável.
- **Operações assíncronas:** contratos de I/O utilizarão `Task` e `CancellationToken` para facilitar a composição com aplicações .NET.
- **Auditoria não é Event Sourcing:** os eventos de auditoria registram fatos sobre operações; não serão a fonte de verdade do estado da aplicação consumidora.
- **Consistência transacional:** a operação de negócio e seu registro de auditoria poderão falhar independentemente nesta versão. Atomicidade, outbox e políticas de retry/idempotência serão avaliadas conforme as necessidades dos consumidores.
- **Segurança e privacidade:** o consumidor deverá controlar acesso aos registros e filtrar dados sensíveis. Retenção, isolamento entre aplicações e proteção contra adulteração precisam ser definidos antes de um uso em produção.
- **Licença:** ainda não definida. A publicação e distribuição do módulo serão avaliadas em etapa futura.

O projeto prioriza soluções simples que funcionem e possam evoluir sem acoplamento desnecessário. A introdução de novas abstrações deve ser motivada por necessidades concretas de design, testes ou extensibilidade.
