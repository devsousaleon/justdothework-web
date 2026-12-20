# Backend do JustDoTheWork Web

A API utiliza Arquitetura Limpa, com o domínio e os casos de uso independentes dos adaptadores HTTP, de banco, de documentos e de senhas. O contrato HTTP consumido pelo React e o esquema compartilhado com o desktop permanecem compatíveis.

## Arquitetura Limpa

As setas abaixo representam referências entre projetos:

```text
Api ────────────────→ Application ───→ Domain
 └──→ Infrastructure ────┘

Domain          Entidades, enums, FluxoAtividade e PoliticaAtividade
Application     DTOs, validações, autorização, serviços de aplicação e interfaces
Infrastructure  EF Core, transações, SQL Server, DOCX, BCrypt e relógio
Api             Controllers HTTP, cookie, antiforgery, middleware e composição
Tests           Arquitetura, casos de uso isolados, testes relacionais e HTTP
```

`Domain` não referencia outros projetos. `Application` referencia somente `Domain`. Ambos usam apenas a biblioteca padrão do .NET. As interfaces de repositório e dos serviços externos pertencem a `Application/Abstractions`; suas implementações ficam em `Infrastructure`. A API referencia a infraestrutura para registrar os adaptadores no ponto de composição, em `CompositionRoot`. Os controllers HTTP chamam serviços de aplicação.

| Responsabilidade | Local |
| --- | --- |
| Entidades e estados do fluxo | `JustDoTheWork.Domain/Entities`, `FluxoAtividade`, `PoliticaAtividade` |
| Casos de uso de atividades, execuções, usuários, projetos e modelos | `JustDoTheWork.Application/Services` |
| Contratos de entrada, saída e paginação | `JustDoTheWork.Application/DTOs` |
| Interfaces de persistência, identidade, senhas, documentos e relógio | `JustDoTheWork.Application/Abstractions` |
| Políticas de acesso e revisão de atividade | `JustDoTheWork.Application/Security` e `Concurrency` |
| DbContext, factory, mappings, consultas e repositories | `JustDoTheWork.Infrastructure/Persistence` |
| Conversão e sanitização de documentos | `JustDoTheWork.Infrastructure/Documents` |
| BCrypt e leitura da sessão no banco | `JustDoTheWork.Infrastructure/Security` |
| Horário de São Paulo compatível com o desktop | `JustDoTheWork.Infrastructure/Time` |
| Rotas e autenticação HTTP | `JustDoTheWork.Api/Controllers` e `Program` |

Os antigos projetos `Entity`, `DTO` e `Controller` foram substituídos por `Domain` e `Application`. Os antigos controllers de aplicação passaram a se chamar `AtividadeService`, `UsuarioService`, etc.; o sufixo `Controller` ficou reservado aos endpoints HTTP. Os nomes JSON, rotas, parâmetros e valores dos enums foram preservados. O frontend continua organizado por funcionalidades e se comunica exclusivamente por HTTP.

### Fluxo de uma alteração

Ao iniciar uma tarefa, o controller HTTP recebe o DTO e o token da requisição. `AtividadeService` valida a entrada; `MovimentacaoAtividadeService` consulta a identidade, confere a versão, aplica as políticas de domínio, assume o responsável e registra a execução. O serviço usa `IAtividadeRepository.EmTransacaoAsync` e `ITransacaoAtividade`, que expõem operações com entidades e tipos do núcleo.

O adaptador `TransacaoAtividade` mantém o contexto EF Core dentro da infraestrutura, carrega a atividade com `UPDLOCK, ROWLOCK` no SQL Server e fornece as consultas necessárias ao caso de uso. A atividade e o período são gravados pelo mesmo `SaveChanges` e confirmados em uma transação `Serializable`; falhas revertem ambos. A instância de `ITransacaoAtividade` deve ser utilizada somente durante a chamada de `EmTransacaoAsync`. As verificações relacionais de existência, vínculos, unicidade e concorrência permanecem junto à transação de persistência.

Para acrescentar uma integração, defina o contrato em `Application/Abstractions`, implemente o adaptador em `Infrastructure` e registre-o em `DependencyInjection`. Regras de negócio ficam em domínio/aplicação; detalhes de transporte ficam na API. Esta organização segue a [orientação de Arquitetura Limpa da Microsoft](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures#clean-architecture).

## Conexão

Configure `ConnectionStrings:JustDoTheWork` em `JustDoTheWork.Api/appsettings.Local.json`, usando `appsettings.Local.example.json` como referência em uma nova cópia. As variáveis de ambiente e os argumentos da aplicação têm precedência sobre o arquivo local. Veja como proteger esse arquivo em [Configurações privadas](../README.md#configurações-privadas).

Em produção, a mesma chave pode ser fornecida como variável de ambiente `ConnectionStrings__JustDoTheWork`. `SqlServer:CommandTimeoutSeconds` controla o timeout de comandos (1 a 300 segundos), e `SqlServer:CompatibilityLevel` deve corresponder ao nível do banco. O arquivo de exemplo exige uma conexão criptografada com validação do certificado do SQL Server.

A configuração local desta máquina foi direcionada ao banco existente. A aplicação **não cria bancos, tabelas, usuários iniciais ou migrations automaticamente**, nem executa os scripts de atualização do desktop na inicialização.

```powershell
dotnet restore JustDoTheWork.Web.sln --locked-mode
npm run dev:api
```

O endpoint `GET /api/status` continua independente de conexão e sessão. O contrato OpenAPI fica em `/openapi/v1.json` no ambiente Development.

## Compatibilidade com o desktop

- Tabelas `Usuario`, `TipoUsuario`, `Projeto`, `Atividade` e `Execucao`, com os nomes de colunas e vínculos existentes.
- `Descricao` de atividade permanece `varbinary(max)` (`byte[]` no C#, base64 no JSON), contendo DOCX. O editor Web envia `descricaoHtml` para conversão em DOCX. Alterações que mantêm o documento usam `preservarDescricao: true`.
- Datas permanecem `datetime`, sem offset. Novos horários são produzidos no fuso `America/Sao_Paulo`, preservando a convenção dos dados existentes.
- O banco permite `Atividade.ProjetoId` nulo. As consultas preservam esses registros antigos e apresentam `Sem projeto`. Inclusões e edições continuam exigindo um projeto existente.
- IDs de `TipoUsuario` são consultados no banco. Os perfis funcionais reconhecidos são Historiador, Desenvolvedor, QA Tester e Tech Lead.
- Os DTOs de resposta de usuários não incluem senha nem hash. A inclusão gera BCrypt com fator 12; na edição, omitir `senha`, enviar nulo ou deixar em branco preserva o hash existente, conforme o formulário desktop. Uma nova senha informada mantém seus espaços e tem limite de 72 bytes em UTF-8.

### Atualizações aditivas no SQL Server

Aplicar manualmente, na ordem:

1. [001_UltimoDesenvolvedor.sql](SqlServer/001_UltimoDesenvolvedor.sql): `Atividade.UltimoDesenvolvedorId`, com vínculo a `Usuario`, para registrar o desenvolvedor ao encaminhar ao QA, inclusive quando não houve período de execução.
2. [002_AutoriaExecucao.sql](SqlServer/002_AutoriaExecucao.sql): `Execucao.UsuarioId`, `Execucao.Etapa`, vínculo a `Usuario` e índice para localizar a última execução de Desenvolvimento.
3. [003_FilaCompartilhada.sql](SqlServer/003_FilaCompartilhada.sql): `Atividade.RetornoExclusivo`, inicialmente falso, para reservar novas devoluções do QA ao desenvolvedor anterior sem restringir a fila normal.

Os scripts são idempotentes, transacionais e não preenchem dados históricos por suposição. O histórico foi também acrescentado ao final de [justdothework_sql.sql](../justdothework_sql.sql), sem alterar os `CREATE TABLE` ou os demais comandos originais. Não execute esse arquivo completo sobre a base existente: ele contém seções de criação para SQL Server e PostgreSQL. A aplicação não executa esses scripts automaticamente. As novas colunas já foram aplicadas à base SQL Server local configurada.

O projeto desktop foi consultado somente para leitura. Sem alterar o seu código, períodos gravados por ele podem continuar com `UsuarioId` e `Etapa` nulos. A Web exibe esses casos como autoria/etapa não registradas.

## Identidade e acesso

`CompositionRoot` registra repositories, controllers de aplicação e `UsuarioAtual` com duração por requisição. Não existe uma sessão estática equivalente a `CompositionRoot.UsuarioAtual` do WinForms.

Os endpoints exigem uma sessão autenticada. A infraestrutura lê o ID da identidade e consulta o perfil atual no banco; não aceita usuário ou perfil em cabeçalhos próprios ou no corpo da operação. O Tech Lead administra usuários e consulta tudo. O analista corresponde ao Historiador existente e pode consultar atividades de todos os responsáveis. Qualquer usuário com acesso à atividade pode editar nome, projeto e descrição em Análise, Pendente, Executando ou Pausado, independentemente da etapa e do responsável. Canceladas e finalizadas não podem ser editadas, inclusive pelo Tech Lead. Projetos mantêm acesso por usuário autenticado com perfil válido.

Desenvolvedores e QA Testers consultam as pendentes da respectiva etapa e somente suas atividades em execução/pausadas. O primeiro início válido assume a tarefa para a identidade autenticada e abre o período na mesma transação. Pausar/retomar exige o responsável; voltar a Pendente libera novamente para a equipe. `RetornoExclusivo` distingue a devolução ao desenvolvedor anterior: enquanto não avançar, essa pendência permanece reservada a ele. O menu desses perfis apresenta apenas Tarefas e Minhas execuções; detalhes e ações de trabalho ficam acessíveis pelo cartão, sem cadastro.

Execuções de desenvolvedores/testers são filtradas pelo autor registrado, inclusive quando a atividade já mudou de etapa. Registros legados sem autor só aparecem a esses perfis enquanto a atividade está atribuída ao usuário, sempre identificados como autoria não registrada. Tech Lead e Historiador consultam todos os períodos. Essa filtragem é aplicada também à busca por ID e por atividade.

A tela Web autentica por `POST /api/v1/autenticacao/entrar` com `logon` e `senha` de uma conta existente. A aplicação valida BCrypt e o perfil reconhecido no banco; logon ausente, ambíguo, senha incorreta e perfil inválido recebem a mesma resposta `401`. A resposta contém somente os dados públicos da sessão. Não há contas de demonstração ou senha fixa no frontend.

O cookie `JustDoTheWork.Session` é HttpOnly, SameSite Strict, de sessão, com validade absoluta de duas horas e HTTPS obrigatório fora de Development. `GET /api/v1/autenticacao/sessao` restaura o acesso depois de recarregar a página; `POST /api/v1/autenticacao/sair` encerra a sessão. O login tem limite de oito tentativas por minuto por IP; não há confiança em cabeçalhos de IP encaminhados por proxies desconhecidos.

Antes de cada escrita, incluindo login e saída, o cliente consulta `GET /api/v1/antiforgery` (disponível também para anônimos) e envia o token em `X-CSRF-TOKEN`, junto dos cookies. Um token anônimo não é reutilizado após autenticar. Nenhuma credencial é persistida no localStorage. As APIs de dados respondem `401` sem sessão e consultam o perfil atual no banco.

## Rotas

| Módulo | Rotas |
| --- | --- |
| Autenticação | `POST /api/v1/autenticacao/entrar`, `GET /api/v1/autenticacao/sessao`, `POST /api/v1/autenticacao/sair` |
| Painel e quadro | `GET /api/v1/painel` (atividades abertas acessíveis e contagens do projeto sob responsabilidade atual do usuário) |
| Usuários | `GET/POST /api/v1/usuarios`, `GET/PUT/DELETE /api/v1/usuarios/{id}` |
| Seleção de responsáveis | `GET /api/v1/usuarios/selecao?tipo=Desenvolvedor` (somente ID e nome) |
| Tipos de usuário | `GET /api/v1/tipos-usuario` |
| Projetos | `GET/POST /api/v1/projetos`, `GET/PUT/DELETE /api/v1/projetos/{id}` |
| Atividades | `GET/POST /api/v1/atividades`, `GET/PUT/DELETE /api/v1/atividades/{id}` |
| Fluxo | `POST /api/v1/atividades/{id}/status`, `/avancar-etapa`, `/devolver-desenvolvedor`, `/cancelar`, `/responsavel` |
| Execuções | `GET /api/v1/execucoes`, `GET /api/v1/execucoes/{id}` |
| Controle de períodos | `POST /api/v1/execucoes/atividade/{atividadeId}/iniciar`, `/pausar`, `/encerrar` |

As listagens recebem `pagina` e `tamanhoPagina` (padrão 25, máximo 100) e retornam `itens`, `total`, `pagina` e `tamanhoPagina`.

Filtros adicionais: usuários por `nome` e `logon`; projetos por `nome`; atividades por `nome`, `status`, `projetoId`, `dataInicioCriacao` e `dataFimCriacao` (`yyyy-MM-dd`, dias inclusivos); execuções por `atividadeId`, `projetoId`, `dataInicio`, `dataFim`, `etapa` e `usuarioId`.

No relatório, `dataInicio` limita `Execucao.DataInicio` a partir de 00:00 daquele dia e `dataFim` limita `Execucao.DataFim` até o fim do dia, excluindo períodos em aberto quando preenchida. As datas são independentes, devem seguir `yyyy-MM-dd`, não podem inverter o intervalo nem ser anteriores a 01/01/1753 (campo `datetime` SQL Server). Etapa e usuário filtram os metadados históricos da execução, sem usar a etapa ou o responsável atual da atividade. A autorização é aplicada antes dos filtros e da paginação.

`GET /api/v1/execucoes/usuarios` retorna somente ID/nome dos autores com períodos acessíveis ao usuário atual, sem duplicatas. Essa consulta auxilia o relatório sem abrir acesso ao CRUD de usuários. Autoria legada nula não é atribuída artificialmente ao responsável atual para filtrar por usuário.

As telas de atividades e usuários usam essas pesquisas paginadas e leem os detalhes novamente por ID. Comparações de texto seguem a collation da base SQL Server. O painel escolhe o projeto a partir das atribuições atuais do usuário, priorizando execução, pausa e pendência; não inventa séries semanais nem atribui execuções antigas sem evidência de autoria no esquema legado. A ordenação visual do quadro não é persistida.

O CRUD de usuários exige Tech Lead também no servidor. Nome e logon são obrigatórios, até 30 caracteres; o tipo deve existir e corresponder a um perfil funcional válido. A inclusão exige senha; a edição preserva a senha quando não há uma nova senha. Logon duplicado retorna `409`. O seletor usa os IDs reais e a ordem de perfis do desktop. A confirmação da senha é validada no formulário Web.

A exclusão de usuário retorna `409` quando há referência como responsável, último desenvolvedor ou executor histórico, preservando os vínculos e os períodos existentes. Os demais perfis recebem `403`. O endpoint de sessão reflete alterações de nome/perfil e recusa usuários removidos, inclusive quando a conta alterada é a própria conta conectada. Não foram introduzidas novas colunas para esse CRUD.

Exemplo de versão para iniciar um período:

```json
{
  "statusAtual": 2,
  "etapaAtual": 1,
  "usuarioResponsavelAtualId": 10,
  "revisao": "valor retornado pela ficha"
}
```

O ID acima é ilustrativo: use o responsável retornado na consulta. Para `/atividades/{id}/status`, acrescente `novoStatus`. Edição, avanço e devolução recebem os campos de atividade e um objeto `versao` com esses campos. Avanço também recebe `usuarioDestinoId`, exceto na conclusão pelo QA; devolução determina o desenvolvedor no servidor. Cancelamento, exclusão de atividade e vínculo de responsável recebem a versão no corpo. O vínculo também recebe `usuarioResponsavelId`. `revisao` é um SHA-256 de 64 caracteres retornado pela ficha; clientes antigos podem omiti-lo, enquanto a Web o envia para detectar também alterações em nome, projeto e documento.

Inclusão e edição exigem `nome` não vazio, até 50 caracteres, e `projetoId` válido. A API aceita `descricao` em base64 com limite de 10 MiB e `descricaoHtml` com limite de 4 MiB de caracteres. Quando enviado, `descricaoHtml` prevalece sobre `descricao`. HTML vazio limpa o documento.

Em edição, avanço e devolução, envie `preservarDescricao: true` com os campos de conteúdo omitidos para manter o DOCX armazenado. Um pedido com a opção de preservar e um novo conteúdo retorna `400`. Quando a opção está ausente ou é `false`, a API mantém o comportamento anterior: a omissão dos dois campos de conteúdo limpa a descrição. O avanço valida o documento que será mantido ou gravado e exige texto visível ou imagem.

`AtividadeDTO` inclui `temExecucoes`, `revisao`, `descricaoHtml`, `descricaoValida` e `ultimoDesenvolvedorId`. O HTML sanitizado dos documentos Web é guardado em uma parte XML do DOCX para permitir nova edição; documentos antigos sem essa parte são visualizados pelo Mammoth no cliente. A conversão pode simplificar layouts avançados, por isso o original é preservado quando o documento não é editado. Imagens externas, scripts e recursos remotos são removidos; o servidor só incorpora imagens PNG/JPEG em data URI, sem buscar URLs. Veja [Tiptap](https://tiptap.dev/docs/editor/getting-started/install/react), [Mammoth](https://github.com/mwilliamson/mammoth.js) e [HtmlToOpenXml](https://github.com/onizet/html2openxml).

Os valores persistidos permanecem: Análise=1, Pendente=2, Executando=3, Pausado=4, Cancelado=5 e Finalizado=6; etapas Historiador=1, Desenvolvedor=2, QA Tester=3 e Finalizada=4.

## Transações e períodos

As mudanças em atividade e execução são salvas juntas em transações `Serializable`. Iniciar cria um período; pausar ou retornar a Pendente encerra períodos abertos. Avançar e cancelar também encerram os períodos na mesma transação. Avançar percorre Historiador → Desenvolvedor → QA Tester → Finalizada.

Desenvolvedores e testers precisam assumir a pendente com Iniciar antes de encaminhar, devolver ou concluir. A regra do Historiador de escrever requisitos e encaminhar sem abrir período permanece disponível, e o Tech Lead mantém as ações administrativas. O responsável anterior de uma pendente compartilhada é uma referência; o autor autenticado que inicia passa a ser o responsável efetivo.

O Tech Lead coordena e consulta todas as atividades/execuções. Pode editar nome, projeto e descrição em qualquer etapa enquanto o status permitir edição, cancelar atividades abertas e excluir quando atendidas as validações de exclusão. Não pode avançar, concluir etapas nem devolver ao desenvolvedor, inclusive por chamada direta à API. Avançar requisitos pertence ao Historiador responsável; encaminhar Desenvolvimento e finalizar/devolver Testes pertencem aos respectivos especialistas. Iniciar/pausar/retomar também exige o perfil especialista. Na Web o Tech Lead pode criar uma atividade sem responsável inicial, mantendo apenas nome e projeto como campos obrigatórios. O desktop permanece inalterado; as novas regras pertencem à Web.

O QA pode finalizar ou usar `/devolver-desenvolvedor`. A devolução encerra o período atual, muda a etapa para Desenvolvedor, o status para Pendente e atribui a atividade ao usuário da última execução fechada de Desenvolvimento. Na ausência de execução identificada, utiliza `UltimoDesenvolvedorId`, registrado ao encaminhar para QA. Sem esses dados, retorna conflito, sem modificar o registro. O candidato deve continuar cadastrado como Desenvolvedor. Uma sugestão futura, ainda não implementada, é uma tabela de encaminhamentos para registrar cada troca de etapa mesmo sem período de tempo.

`encerrar` fecha o período e devolve a atividade a Pendente; a finalização da atividade ocorre pela conclusão da etapa de QA, pelo tester responsável. Não há CRUD independente para adulterar horários ou excluir períodos. Excluir exige Historiador responsável ou Tech Lead, primeira etapa, status Pendente ou Análise e nenhuma execução anterior. Projetos ou usuários vinculados também são protegidos contra exclusão.

As alterações exigem a versão de status, etapa e responsável retornada pela consulta; esses campos, o último desenvolvedor e a reserva de retorno são tokens de concorrência no EF Core. Quando informado, `revisao` compara também os dados e a descrição dentro da transação, impedindo que uma ficha antiga sobrescreva uma edição. No SQL Server, a leitura da atividade a alterar usa `UPDLOCK, ROWLOCK` dentro de `Serializable`, serializando a disputa pela mesma pendência. Se a abertura do período falhar, a atribuição também é revertida. Não é um histórico de edições e não exige uma coluna `rowversion`.

Cada período novo iniciado pela Web recebe `Execucao.UsuarioId` e `Execucao.Etapa` da identidade autenticada e da atividade na transação; o cliente não escolhe a autoria. `ExecucaoDTO` inclui `usuarioId`, `usuario` e `etapa`, além de início/fim. O histórico mostra esses períodos, com paginação, na ficha da atividade. Autoria legada nula continua nula.

Erros de validação retornam `400`, ausência de sessão `401`, acesso negado `403`, registro indisponível `404`, concorrência/vínculos `409` e indisponibilidade de banco `503`. Respostas de erro não incluem mensagens internas do SQL Server ou strings de conexão.

Consultas descartadas pelo navegador (por exemplo, ao trocar de tela ou refazer um efeito do React em desenvolvimento) cancelam `HttpContext.RequestAborted`. O cliente agenda as consultas GET com sinal para o próximo ciclo do navegador e verifica o sinal antes de enviar HTTP. Assim, o ciclo imediato de montagem/limpeza/montagem do React descarta a primeira consulta sem enviá-la à API; consultas que já começaram continuam sendo canceladas normalmente. O limite de espera de 15 segundos permanece, com uma mensagem própria quando o servidor demora para responder.

As ações utilizam `ApiControllerBase.ExecutarAsync`, que captura `OperationCanceledException` somente se a requisição foi cancelada e devolve um resultado HTTP normal antes de entregar a tarefa ao MVC. Esse ponto de tratamento é necessário porque, a partir do .NET 9, o Visual Studio pode pausar quando uma exceção assíncrona cruza do código da aplicação para o framework, antes que um middleware externo a receba. O `CancelamentoRequisicaoMiddleware` continua protegendo o restante do pipeline. O status é `499` quando os cabeçalhos ainda não foram enviados; uma resposta já iniciada é preservada. Outros erros e cancelamentos internos com requisição ativa continuam propagando; o cancelamento das operações de banco permanece habilitado. Veja o [comportamento documentado do depurador](https://devblogs.microsoft.com/visualstudio/break-for-async-user-unhandled-exceptions-in-the-visual-studio-debugger/).

## Modelos de impressão e relatório

As tabelas `ModeloRelatorio` e `TipoModelo` são as mesmas do desktop; nenhum `CREATE` ou `ALTER TABLE` adicional é necessário. O documento continua em `ModeloRelatorio.Texto` (`varbinary(max)`, DOCX). Historiador e Tech Lead gerenciam modelos e imprimem; demais perfis recebem `403`, inclusive nas consultas auxiliares.

| Método | Rota `/api/v1` | Operação |
| --- | --- | --- |
| GET | `/modelos-impressao` | Filtros `nome`, `ativo` nullable, `tipoModeloId`, paginação |
| GET | `/modelos-impressao/{id}` | Ficha, bytes originais, documento Web e revisão |
| GET | `/modelos-impressao/tipos` | IDs e descrições reais da tabela TipoModelo |
| GET | `/modelos-impressao/campos` | Lista permitida de campos de objeto |
| POST | `/modelos-impressao` | Inclusão |
| PUT | `/modelos-impressao/{id}` | Edição, exige revisão atual |
| DELETE | `/modelos-impressao/{id}` | Exclusão, corpo com `revisao` |
| GET | `/relatorios/execucoes/modelos` | Modelos ativos do tipo Histórico Execução |
| POST | `/relatorios/execucoes/impressao` | Gera prévia com `execucaoIds` (1–100) e `modeloId` |

Inclusão/edição recebem `descricao` (nome, obrigatório, até 50 caracteres), `tipoModeloId` existente, `ativo`, `texto` opcional (base64 DOCX, até 10 MiB) ou `textoHtml` opcional (até 4 MiB de caracteres). HTML informado prevalece e é sanitizado. Sem ambos, o documento fica vazio; para mantê-lo, reenvie os bytes originais. Salvar não exige conteúdo, como no desktop; imprimir exige um documento válido com conteúdo. A edição e a exclusão com revisão antiga retornam `409`, usando comparação SHA-256 e bloqueio de atualização dentro da transação, sem nova coluna no banco.

Campos `{{Tabela.Propriedade}}` viram MERGEFIELD Word. A leitura interpreta campos simples e complexos fragmentados no corpo/cabeçalho/rodapé; preenche apenas uma lista explícita de propriedades públicas. `Usuario` é o emissor autenticado; `Execucao.Usuario` é o executor histórico. Conteúdos binários são convertidos em texto sem recursão. Data/hora comuns usam a mesma captura pt-BR para o lote inteiro. Valores são inseridos como texto, sem interpretar HTML ou novos campos presentes nos dados.

O tipo de histórico é localizado pela descrição normalizada e por seus IDs reais, sem assumir ID 1. Seleções são deduplicadas preservando a ordem; registros ausentes, modelos inativos/de outro tipo, conteúdo inválido e campos incompatíveis são validados no servidor. Se houver vários modelos e `modeloId` for omitido, o servidor exige seleção explícita. A resposta contém HTML seguro e dimensões de página, para uma prévia isolada por CSP e sem scripts/recursos externos. A API não imprime fisicamente. O original é preservado nas alterações de metadados; editar o documento pela Web usa o layout A4 do editor. Recursos Word avançados não têm fidelidade integral e alguns são recusados com validação, conforme descrito no README principal.

## Verificações

```powershell
npm run build:api
npm run test:api
```

Os testes de arquitetura verificam as referências entre projetos e impedem dependências de pacotes externos no núcleo. Os testes de casos de uso exercitam a autenticação e a movimentação de atividades com implementações em memória das interfaces, sem EF Core ou servidor HTTP. O cancelamento também é testado, incluindo requisição já cancelada, consulta em andamento, resposta iniciada e preservação de erros reais.

Os testes relacionais usam SQLite **exclusivamente em memória**. Cobrem o fluxo completo, autoria dos períodos, retorno QA/Desenvolvedor, permissões, concorrência, rollback após falha, inclusão/edição/exclusão de atividades, validação de conteúdo e formato DOCX, CRUD de projetos/usuários, BCrypt, preservação/troca de senha e bloqueios de exclusão por vínculos. Os testes HTTP também exercitam login real com senhas isoladas, cookie, sessão, token antiforgery, saída, limite de tentativas, filtros, gravações das fichas, alteração do próprio perfil e exclusão da própria conta. Um handler de autenticação exclusivo do projeto de testes continua usado no teste específico de CRUD. O banco real não é usado para essas gravações.

Para validar também as consultas nos quatro módulos do SQL Server local configurado, sem gravar registros:

```powershell
$env:JDW_TESTAR_SQL_EXISTENTE = '1'
npm run test:api
Remove-Item Env:JDW_TESTAR_SQL_EXISTENTE
```

Essa verificação é opcional e lê apenas o banco configurado. Ela não exercita gravações nem bloqueios concorrentes no SQL Server real; esses cenários devem ser validados em uma base de homologação dedicada antes da integração de produção.

Para testar também a disputa simultânea de uma pendência no provider SQL Server, use `JDW_TESTAR_SQL_ISOLADO=1` antes de executar os testes. Esse teste cria um banco com nome gerado `JDW_WEB_TEST_<guid>`, prepara dados fictícios, dispara duas tentativas simultâneas e verifica um único responsável/período. O banco temporário é removido em `finally`, com validação do nome; nenhum registro do banco de trabalho é usado ou alterado. A conta SQL configurada precisa poder criar/remover esse banco de teste. A reserva, a pausa e o rollback da atribuição também são exercitados nos testes relacionais isolados comuns.

Referências: [provider SQL Server do EF Core](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/), [transações do EF Core](https://learn.microsoft.com/en-us/ef/core/saving/transactions).
