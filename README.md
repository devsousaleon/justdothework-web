# JustDoTheWork Web

Versão Web do JustDoTheWork, sistema de gestão de atividades, projetos e tempo de execução. A interface usa React, TypeScript e Vite. A API usa ASP.NET Core, C# e Entity Framework Core para acessar o banco SQL Server do desktop.

- Quadro de tarefas com fila compartilhada por etapa e registro de tempo ao iniciar, pausar ou encaminhar uma atividade.
- Cadastro de atividades e usuários com acesso por perfil. Os requisitos continuam armazenados em DOCX, no formato usado pelo desktop.
- Consulta de execuções com filtros e prévia para impressão ou PDF a partir dos modelos cadastrados.

## Requisitos

- Node.js 24 LTS recomendado. O projeto também aceita a série 22 a partir da versão 22.12. Use npm 11 ou superior.
- SDK do .NET 10. O `global.json` define a versão mínima 10.0.100.
- Banco SQL Server com o esquema do desktop e um usuário do JustDoTheWork já cadastrado para entrar na aplicação.

## Desenvolvimento local

Na raiz do repositório, restaure as dependências e crie a configuração local a partir do exemplo:

```powershell
npm ci
dotnet restore JustDoTheWork.Web.sln --locked-mode
Copy-Item backend/JustDoTheWork.Api/appsettings.Local.example.json backend/JustDoTheWork.Api/appsettings.Local.json
```

Execute `Copy-Item` apenas na primeira configuração. Preencha `ConnectionStrings:JustDoTheWork` no arquivo local e confira as [atualizações de esquema](#banco-login-e-sessão) antes de usar as telas conectadas ao banco. Depois, inicie os dois projetos:

```powershell
npm run dev
```

- [Interface Web](http://localhost:5173)
- [Status da API](http://localhost:5080/api/status)
- [Documento OpenAPI em desenvolvimento](http://localhost:5080/openapi/v1.json)

O comando `npm run dev` inicia os dois projetos com atualização automática. Encerre com `Ctrl+C`. Para executá-los separadamente, use `npm run dev:web` e `npm run dev:api` em terminais distintos.

## Configurações privadas

Mantenha a conexão real em `backend/JustDoTheWork.Api/appsettings.Local.json`. O Git ignora esse arquivo, e o projeto da API o exclui das saídas de compilação e publicação. O [exemplo versionado](backend/JustDoTheWork.Api/appsettings.Local.example.json) usa valores fictícios. Em produção, injete a conexão na API pela variável `ConnectionStrings__JustDoTheWork`. Valores `VITE_*` ficam disponíveis para o código no navegador e devem conter somente configurações públicas.

No Windows, em um volume NTFS com EFS disponível, execute na raiz para criptografar a configuração em disco e conferir o estado do arquivo:

```powershell
cipher /e /a /b "backend/JustDoTheWork.Api/appsettings.Local.json"
cipher /c "backend/JustDoTheWork.Api/appsettings.Local.json"
```

A API consegue ler o arquivo quando roda com a conta Windows que tem a chave EFS. Confira o estado após editar, pois alguns editores substituem o arquivo ao salvar. Para recuperar o acesso após trocar de máquina ou reinstalar o Windows, exporte o certificado e a chave EFS para um local seguro fora do repositório. [Documentação do comando `cipher`](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/cipher)

## Estrutura

```text
justdothework-web/
├── frontend/
│   ├── src/
│   │   ├── lib/api.ts           # Comunicação HTTP com a API
│   │   ├── features/autenticacao/ # Tela de login
│   │   ├── features/principal/   # Tela principal e resumo do banco
│   │   ├── features/tarefas/     # Quadro de tarefas, regras e arraste
│   │   ├── features/atividades/  # Consulta, ficha, documento e histórico
│   │   ├── App.tsx              # Entrada da interface
│   │   └── main.tsx             # Entrada do React
│   └── vite.config.ts           # Desenvolvimento e proxy da API
├── backend/
│   ├── JustDoTheWork.Api/       # Endpoints HTTP e composição das dependências
│   ├── JustDoTheWork.Application/ # Casos de uso, DTOs e interfaces
│   ├── JustDoTheWork.Domain/    # Entidades, estados e políticas de negócio
│   ├── JustDoTheWork.Infrastructure/ # EF Core, SQL Server, documentos e senhas
│   ├── JustDoTheWork.Tests/     # Arquitetura, casos de uso, banco e HTTP
│   ├── SqlServer/              # Atualizações de esquema
│   └── README.md               # Configuração, contratos e regras da API
├── JustDoTheWork.Web.sln
├── global.json
└── package.json                # Comandos dos dois projetos
```

## Dependências

| Dependência | Finalidade |
| --- | --- |
| React e React DOM | Interface Web |
| TypeScript | Tipagem e verificação do frontend |
| Vite e plugin React | Servidor de desenvolvimento e compilação |
| Oxlint | Análise estática do frontend, conforme o template oficial do Vite |
| Concurrently | Iniciar e encerrar frontend e API juntos |
| dnd kit React e DOM | Arraste de cartões com suporte a ponteiro e teclado |
| Tiptap | Editor visual de documentos da atividade |
| Mammoth e DOMPurify | Leitura de DOCX do desktop e tratamento do HTML |
| ASP.NET Core 10 | API C# com controllers |
| Microsoft.AspNetCore.OpenApi | Documento OpenAPI dos endpoints |
| EF Core SQL Server | Acesso ao banco existente e transações |
| BCrypt.Net-Next | Hash de senhas compatível com o desktop |
| HtmlToOpenXml | Gravação da descrição Web em DOCX compatível com o campo existente |
| xUnit, MVC Testing e SQLite | Testes isolados do backend |

O frontend utiliza `fetch`, disponível no navegador. As versões resolvidas estão no `package-lock.json` e nos `packages.lock.json` dos projetos .NET.

## Banco, login e sessão

O backend segue [Arquitetura Limpa](backend/README.md#arquitetura-limpa). `Application` depende somente de `Domain`; `Infrastructure` implementa as interfaces da aplicação; a API expõe os endpoints e compõe as dependências. Os casos de uso não conhecem EF Core, SQL Server, BCrypt ou bibliotecas de DOCX. A compatibilidade com o esquema e os documentos do desktop é preservada. A preparação do esquema é manual.

Para atualizar uma base existente, aplique os scripts de SQL Server na ordem abaixo. As alterações são aditivas e idempotentes.

1. [001_UltimoDesenvolvedor.sql](backend/SqlServer/001_UltimoDesenvolvedor.sql)
2. [002_AutoriaExecucao.sql](backend/SqlServer/002_AutoriaExecucao.sql)
3. [003_FilaCompartilhada.sql](backend/SqlServer/003_FilaCompartilhada.sql)

O [justdothework_sql.sql](justdothework_sql.sql) é uma referência de esquema com comandos de criação para SQL Server e PostgreSQL e dados iniciais de tipos. Em uma base existente, use os três scripts de atualização acima.

Entre com o **logon e a senha de um usuário já cadastrado no banco do desktop**. A validação anterior de demonstração foi removida. A API compara a senha com BCrypt e carrega nome e perfil reais. O cookie de sessão é HttpOnly, SameSite Strict, não persistente e expira em duas horas; em produção exige HTTPS. Recarregar a página consulta a sessão existente, e Sair encerra a sessão no servidor.

O login aceita até oito tentativas por minuto por endereço IP. As escritas, incluindo login e saída, exigem um token antiforgery obtido na identidade atual. Senhas e cookies não são guardados no localStorage. A implementação segue a [autenticação por cookie do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0), a [proteção antiforgery](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0) e o [limitador de requisições](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0).

## Telas conectadas

O botão do usuário no canto superior direito abre um painel com tema claro/escuro, nome **JustDoTheWork** e versão **1.0**. No tema escuro, o sol oferece a mudança para claro; no tema claro, a lua oferece a mudança para escuro. A troca suaviza a tela e anima os ícones com rotação, escala e transparência; em navegadores sem transição nativa, usa uma alternativa por cores. A preferência de reduzir movimentos desativa essas animações. A preferência de tema fica salva apenas no navegador e é mantida ao recarregar. O painel fecha ao clicar fora, pressionar Esc ou mover o foco para fora dele. No topo do menu lateral, **Meu espaço de trabalho** aparece em destaque.

- **Visão geral:** nome real, resumo das suas atividades em execução/pausadas e gráfico calculado no banco. O projeto em foco prioriza uma atividade sua em execução, depois pausada e pendente. O gráfico representa atividades atualmente sob sua responsabilidade; execuções antigas sem autoria continuam sem atribuição histórica.
- **Visualização de Tarefas:** carrega atividades abertas dos projetos acessíveis e conserva Pendente, Executando e Pausado. A API confirma a mudança de status. Iniciar cria um período. Pausar ou retornar a Pendente encerra o período na mesma transação. A ordem dos cartões é mantida durante a sessão da interface, inclusive nas atualizações automáticas. A resposta do servidor determina o status e os cartões disponíveis.
- **Cadastro de Atividades:** consulta ao servidor por nome, os seis status do banco, projeto pelo ID real e início/fim de criação inclusivos. A ficha faz uma nova leitura por ID e mantém a animação lateral e os filtros. Inclui gravação, edição, descarte de alterações, cancelamento da atividade, exclusão, avanço, devolução pelo tester e histórico de execuções.
- **Cadastro de Usuários:** consulta por nome, paginação e ficha por ID, com inclusão, edição, gravação, cancelamento da edição e exclusão confirmada. Nome, logon e perfil vêm do banco; a API nunca retorna senha ou hash. Os tipos disponíveis são carregados pelos IDs do banco, na ordem Historiador, Desenvolvedor, QA Tester e Tech Lead. A ficha mantém a animação lateral e o filtro após gravar.
- **Cadastro de Modelos de Impressões:** filtros por nome, ativo (Todos/Sim/Não) e tipo, grid paginada, ações laterais e ficha deslizante com Gravar, Cancelar e Excluir. Nome e tipo existente são obrigatórios. O editor permite inserir campos do sistema, formatar texto e criar tabelas/imagens. Os dados são gravados nas tabelas existentes `ModeloRelatorio` e `TipoModelo`, sem alterações de esquema.
- **Relatório de Execuções:** Historiador e Tech Lead podem selecionar até 100 períodos, inclusive entre páginas, escolher um modelo ativo de Histórico Execução e abrir a prévia somente para leitura. Imprimir / Salvar PDF abre a impressão do navegador; cada execução começa em uma nova página. O sistema valida modelo ausente/inativo, conteúdo vazio, campos incompatíveis e execuções removidas antes de gerar o documento.
- **Filtros do relatório:** projeto, início da execução (a partir de), fim da execução (até), etapa e autor do período. Buscar e Limpar filtros consultam o banco e retornam à primeira página. As datas incluem o dia inteiro; informar uma data de fim exige que o período esteja encerrado até aquele dia. A seleção para impressão é mantida entre páginas e limpa quando os filtros aplicados mudam. Usuários auxiliares são apenas os autores das execuções acessíveis; desenvolvedores/testers continuam vendo somente seus períodos.
- **Buscas:** Buscar e Limpar executam consultas reais, com estados de carregamento, lista vazia, falha e nova tentativa. Enter nos campos avança o foco; no botão Buscar, executa a consulta. As grids exibem 25 registros por página. Os projetos auxiliares são carregados em todas as páginas, sem limitar a seleção aos primeiros 100.

As permissões são aplicadas no backend e no menu. Qualquer usuário com acesso à atividade pode editar nome, projeto e descrição em Análise, Pendente, Executando ou Pausado, independentemente da etapa e do responsável. Canceladas e finalizadas não podem ser editadas, inclusive pelo Tech Lead. O analista usa o perfil Historiador existente e consulta todas as atividades. O Tech Lead consulta tudo, pode cancelar e excluir quando atendidas as validações de negócio, mas não pode avançar, concluir etapas ou devolver para o desenvolvedor. Avançar requisitos permanece restrito ao Historiador responsável; concluir Desenvolvimento e finalizar/devolver Testes permanecem ações do especialista responsável.

Desenvolvedores e QA Testers entram diretamente no quadro e veem somente Tarefas e Minhas execuções no menu. Cada grupo vê as pendentes da sua etapa; iniciar assume a tarefa na mesma transação que cria o período. Executando e Pausado ficam visíveis somente ao responsável, além do Tech Lead e dos analistas. Voltar a Pendente torna a tarefa disponível novamente, exceto nas devoluções reservadas pelo tester ao desenvolvedor anterior. O quadro atualiza a cada dez segundos enquanto visível e ao recuperar o foco; tentativas com versões antigas são recusadas no servidor.

O botão Abrir tarefa permite consultar e editar os requisitos de atividades abertas, gravar nome e projeto, iniciar/pausar/retomar e encaminhar ou concluir o trabalho sem acessar o cadastro. Desenvolvedores e testers precisam iniciar a execução antes de encaminhar, devolver ou concluir; a atribuição antiga de uma pendente não permite pular a etapa de assumir. Minhas execuções conserva os períodos próprios mesmo depois da mudança de etapa; não usa o responsável atual para atribuir execuções com autoria registrada.

## Cadastro e fluxo de atividades

Nos formulários e diálogos, Enter em campos de uma linha, seletores, datas, números e caixas de seleção move o foco para o próximo controle disponível, seguindo a ordem de tabulação. Campos desabilitados, ocultos ou somente para leitura são ignorados. Botões mantêm sua ação normal com Enter; áreas de texto e o editor de documentos mantêm a quebra de linha.

- **Incluir e editar:** nome de até 50 caracteres e projeto existente são obrigatórios. A descrição é opcional. O Historiador cria atividades para si; o Tech Lead pode indicar um Historiador ou vinculá-lo depois, mantendo somente nome e projeto como campos obrigatórios.
- **Editar a descrição:** o botão abre um editor visual com fontes, cores, negrito, listas, alinhamento, tabelas e imagens PNG/JPEG. Aplicar descrição atualiza a ficha; Gravar persiste no banco. Cancelar edição descarta apenas o documento em edição; Cancelar na ficha volta à consulta e pede confirmação se houver alterações.
- **Avançar:** exige nome, projeto e descrição com conteúdo. Historiador seleciona um Desenvolvedor; Desenvolvedor seleciona um QA Tester; QA finaliza a atividade. A nova etapa recebe status Pendente. O período aberto é encerrado na mesma transação.
- **Devolver ao desenvolvedor:** disponível ao QA responsável. Retorna para Desenvolvimento/Pendente e reserva a tarefa exclusivamente para o último desenvolvedor registrado. O histórico permanece intacto.
- **Excluir:** Historiador responsável ou Tech Lead, na primeira etapa, em Pendente ou Análise, sem qualquer execução anterior. Cancelar atividade é uma operação diferente: encerra o período aberto e mantém o histórico.

Os documentos continuam no mesmo campo binário do desktop, em DOCX. Alterar apenas nome ou projeto preserva o arquivo no servidor e envia somente os dados da edição. A leitura de documentos antigos usa conversão semântica. Layouts avançados podem mudar quando a descrição for editada e gravada pela Web. A ficha avisa dessa condição e permite baixar o original. Documentos inválidos não são descartados automaticamente.

Cada novo período iniciado pela Web registra o usuário autenticado e a etapa da execução, além de início/fim. As colunas aceitam nulo para preservar o legado. Sem modificar o desktop, períodos novos criados por ele também podem ficar sem esses metadados. A devolução usa primeiro as execuções identificadas e, na ausência delas, o último desenvolvedor registrado no encaminhamento pela Web; sem evidência, bloqueia a devolução em vez de escolher alguém por aproximação.

## Cadastro de usuários

O Tech Lead pode incluir, editar e excluir usuários, conforme a permissão do desktop. Nome e logon são obrigatórios e têm limite de 30 caracteres; o tipo deve ser um dos perfis válidos existentes no banco. Logon já cadastrado é recusado.

A inclusão exige senha e confirmação iguais. Na edição, deixe os dois campos em branco para manter a senha atual; para trocá-la, informe e confirme a nova senha. Os espaços de uma senha informada são preservados e o limite é de 72 bytes em UTF-8, conforme o BCrypt utilizado pelo desktop. A senha atual nunca é carregada na ficha.

Cancelar, Voltar e Esc pedem confirmação quando houver alterações não gravadas. A exclusão também exige confirmação e é bloqueada quando o usuário possui vínculos com atividades, com o último desenvolvedor de uma atividade ou com execuções históricas. Ao editar o próprio cadastro, a sessão consulta novamente o nome e o perfil; ao excluir o próprio usuário sem vínculos, o acesso é encerrado. Essas operações não exigem novos comandos SQL.

## Itens para a próxima etapa de telas

Recuperação de senha continua reservada para implementação posterior. Uma evolução sugerida, ainda não implementada, é um histórico separado de encaminhamentos, para auditar também trocas de etapa sem execução de tempo.

## Modelos e campos de objeto

O editor apresenta os grupos Atividade, Execucao, Projeto, ModeloRelatorio, TipoModelo, Usuario, TipoUsuario e Informações comuns. Inserir um campo coloca `{{Atividade.Nome}}`, por exemplo, na posição do cursor; ao gravar, o servidor o transforma em `MERGEFIELD` real dentro do DOCX, compatível com os modelos do desktop. Modelos antigos com campos simples ou instruções fragmentadas também são lidos. Campos inexistentes ou sensíveis, como `Usuario.Senha`, são recusados.

Na impressão, `Usuario` e `TipoUsuario` identificam quem emite o documento. `Execucao.Usuario`, `Execucao.UsuarioId` e `Execucao.Etapa` identificam o autor e a etapa do período; autoria legada ausente aparece como não registrada. Os campos `Comum.Data`, `Hora`, `DataHora`, `DataPorExtenso` e `DiaDaSemana` usam uma única captura do horário brasileiro, com formatação pt-BR para todo o lote. Descrições em DOCX são preenchidas e convertidas em texto, com proteção contra autorreferência.

Alterar somente nome/tipo/ativo preserva os bytes do documento. Editar o conteúdo na Web grava uma nova página A4 com o conteúdo principal, podendo simplificar layouts avançados e remover cabeçalhos/rodapés do original; a ficha avisa e permite baixá-lo. A prévia de documentos existentes preserva texto, formatação básica, tabelas, imagens PNG/JPEG, dimensões e cabeçalho/rodapé padrão. Não é um renderizador Word de fidelidade integral: modelos com tamanhos de página variados ou cabeçalhos distintos para primeira/páginas pares são recusados com validação. Confira a prévia antes de imprimir. Nenhum documento é enviado à impressora automaticamente.

## Comunicação e execução

O Vite encaminha `/api` para `http://localhost:5080`, sem CORS no desenvolvimento. O endereço da Web é `http://localhost:5173`. O servidor de produção deve servir o frontend e encaminhar `/api` à API, com HTTPS; `npm run preview` oferece somente os arquivos estáticos.

```powershell
npm run build
npm run lint
npm test
npm run test:api
```

O [workflow de CI](.github/workflows/ci.yml) roda lint, build e testes em pull requests e em pushes para a branch `main`.

Os testes de gravação e autenticação usam uma base SQLite isolada. A verificação opcional `JDW_TESTAR_SQL_EXISTENTE=1` executa somente consultas no SQL Server configurado. `JDW_TESTAR_SQL_ISOLADO=1` testa a disputa de uma tarefa em um banco SQL Server temporário, criado e removido pelo teste. Veja [os contratos, rotas e regras do backend](backend/README.md).
