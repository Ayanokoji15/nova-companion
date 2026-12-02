# Colaboração ChatGPT e Claude Code
O repositório é a fonte de verdade. Cada agente trabalha em uma branch própria, registra commits e usa PR para revisão humana. Não compartilhar chaves, dados pessoais, histórico ou tokens de login entre agentes. Não ativar cobrança automática ou instalar plugins sem consentimento.

## Primeira revisão
Base: v0.9.35. Prioridades: testar qualidade real de voz (Piper/Vosk, Whisper, interrupção e retorno à escuta), testar agente multi-arquivo (criação, edição, conflitos e limites de caminhos), revisar autenticação e cotas, verificar regressões WPF. Leia PROJECT.md e docs/tests-v0.9.34.md e docs/tests-v0.9.35.md. Não declarar aprovação de testes manuais sem executá-los.

## Processo
1. Conecte este repositório privado pelo Claude Code oficial, autorizando somente o acesso necessário.
2. Crie branch claude/review-v0935 a partir da v0.9.35. Não sobrescreva a branch de versão.
3. Analise arquivos e faça alterações pequenas e revisáveis. Execute testes autorizados.
4. Abra PR com evidências, riscos, limitações e lista de testes. ChatGPT e Claude podem revisar a mesma PR em sessões independentes.

## Integração no app
Claude via API oficial Anthropic é uma rota paga explícita, independente da IA do chat e fora de Smart API gratuito. Modelos e chave devem pertencer à conta do usuário. Nunca utilizar cookies, tokens de sessão web ou chaves de outro usuário. A configuração da API não conecta a sessão de ChatGPT ao Claude.

## Registro do Claude — branch `claude-development` (base: `chatgpt-backend-v1`, v0.9.43)
Equipe: ChatGPT (geral/UI/voz/avatar), Mistral (segurança, auditoria, falhas de compilação), Claude (Nova Code, arquitetura, IA, otimização). Só PRs para `chatgpt-backend-v1`; sem push direto nela.

### Problema encontrado (para o Mistral) — CI não compila o app
- O job `windows` falha no passo **Build local avatar renderer** (`npm audit --audit-level=high` em `windows/avatar3d`: vite <=6.4.3 alto + esbuild moderado; `vite` está fixo em 5.4.21).
- Esse passo vem **antes** de `dotnet publish`, então o código C# **não é compilado** nas últimas execuções da `chatgpt-backend-v1` (run 46797432718). Sem build verde, nenhum commit recente tem evidência de compilação.
- Sugestão (decisão do Mistral): vite/esbuild são só ferramentas de build (devDependencies, não vão no pacote); usar `npm audit --omit=dev --audit-level=high`, e/ou atualizar o vite com teste do build do avatar. Não alterei workflow nem `package.json` para não colidir.

### Tarefas assumidas pelo Claude
- Nova Code: auditoria de botões e fluxo de diagnóstico/correção de erros.
- Pendentes (ver CLAUDE-HANDOFF.md): revisão de arquitetura, roteamento/cota de IA, MCP.

### Decisão de segurança a confirmar
- O Nova Code usa "comandos predefinidos, sem shell livre" por desenho. **Não** adicionei terminal livre; qualquer terminal digitável deve continuar com allowlist + consentimento por comando. Se o usuário quiser, proponho a allowlist em PR separado para o Mistral revisar.

### Alterações do Claude (esta branch)
- `CodeIdeWindow.Diagnostics.cs` (novo) + 4 linhas em `RunCommand` (`CodeIdeWindow.xaml.cs`) + botão "Corrigir erro com a Nova" (`CodeIdeWindow.xaml`): após comando com código de saída > 0, o fim da saída (6 mil caracteres, caminho do projeto substituído por `<projeto>`) vai para o campo do agente. Nada é enviado automaticamente; "Trabalhar no projeto" mantém a revisão de contexto.
- Testes: verificação estática de que todo `Click`/evento dos XAML tem handler (CodeIdeWindow 42, MainWindow 129, VoiceStage 9: nenhum ausente). **Não compilado nem executado** (sem dotnet aqui; CI bloqueado como descrito).

### Caça a bugs (Claude, revisão estática — nada executado)
Verificado sem achados: eventos XAML sem handler (nenhum), `.Result/.Wait` (só em objetos Vosk), `HttpClient` (todos estáticos, sem redirecionamento), captura/saída de áudio (`using`/`Dispose`), contenção de caminhos (`Within`, `Resolve`, `SafeJarvisPath`).
Achados:
1. **Nova Code bloqueia nomes legítimos** (`CodeWorkspace.cs`, `CodeFileAllowed`): a regex de nomes sem âncora rejeita `TokenService.cs`, `Tokenizer.cs`, `PasswordBox.xaml`, `SecretsManager.cs`; e `Resolve` rejeita qualquer parte do caminho que comece com `.` (`.github/`, `.gitignore`, `.eslintrc`). É conservador por desenho, mas atrapalha projetos reais. Proposta (decisão do Mistral/usuário): manter o filtro de nome só para extensões de dados/config (`.json .yaml .yml .toml .txt .env*`) e confiar em `LooksSensitive` (conteúdo) + consentimento antes de enviar código-fonte; liberar `.gitignore` e `.github/`.
2. **Gravação de preferências não atômica** (`File.WriteAllText` direto, ~9 pontos: `SavePreferences`, `SaveAudioDevice`, `SaveVoiceOptions`, `SaveHistoryChoice`, `SaveUiLanguage`, `SaveName`, Avatar, Experience, `UiTheme`): queda de energia no meio do arquivo corrompe a preferência. Proposta: helper `AtomicFile.WriteAllText` (temp + `File.Replace`).
3. `Persist` (Nova Code) cria `.nova-*.tmp` na pasta do projeto; se o app cair entre criar e substituir, o arquivo sobra no projeto do usuário.
4. Timers permanentes (menor): `voiceStageTimer` (80 ms) e `stepTimer` (300 ms) rodam o tempo todo com trabalho trivial; poderiam parar quando a tela está oculta.
5. Já corrigido pelo ChatGPT: tela de voz aparecia durante o carregamento do ditado (`localLoading` sem `!localDictation`).
