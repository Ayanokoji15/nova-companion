# CLAUDE-HANDOFF — branch `claude-ui-v1` (base: v0.9.38)

Colaboração Claude (interface) + ChatGPT (backend). Nenhuma branch de versão foi alterada; nada foi mesclado na `main`.

## Estado real do repositório (verificado)
- `main` ainda é o protótipo v0.1. O código atual está nas branches de versão; a mais recente é `v0.9.38`, base desta branch.
- Interface atual: `windows/MainWindow.xaml` (único, ~60 KB) com páginas Chat, Configurações e Visão; `windows/CodeIdeWindow.xaml` (UserControl do Nova Code). Backend em arquivos `.cs` separados.

## Etapa 1 — Sistema de design (tema escuro/claro)
**Feito**
- `windows/Themes/NovaDark.xaml` (padrão) e `NovaLight.xaml`: 22 tokens de cor (`Nova.Bg.*`, `Nova.Fg.*`, `Nova.Border.*`, `Nova.Accent*`, `Nova.Focus`) com os mesmos nomes nos dois temas.
- `MainWindow.xaml` e `CodeIdeWindow.xaml`: todas as cores fixas (205+24 ocorrências) trocadas por `DynamicResource Nova.*`. Nenhum `#RRGGBB` restou nesses dois arquivos. Nomes, eventos e `x:Name` preservados.
- `windows/UiTheme.cs` (novo): aplica/salva o tema (`%LocalAppData%\NovaCompanion\ui-theme.txt`, só a escolha). Modos: escuro, claro, seguir o Windows.
- `windows/MainWindow.Theme.cs` (novo, `partial`): handlers do seletor.
- Configurações → Geral: seletor "Tema da interface".
- Texto sobre fundo de acento usa `Nova.Fg.OnAccent` (inclui item selecionado do ComboBox).

**Arquivos compartilhados tocados (mudança mínima)**
- `windows/App.xaml`: dicionário de tema mesclado.
- `windows/App.xaml.cs`: `OnStartup` chama `UiTheme.ApplySaved()` antes de criar a janela.
- `windows/MainWindow.xaml`: além das cores, o ComboBoxItem ganhou `x:Name="ItemText"` e o seletor de tema.

## Testes executados (somente o que foi feito)
- Todos os XAML novos/alterados são XML bem formado (script Python).
- Todo `DynamicResource Nova.*` usado existe nos dois dicionários, e os dois têm as mesmas chaves (script).
- **Não compilado nem executado**: este ambiente é Linux sem `dotnet`/WPF. É preciso rodar o workflow `Build Nova Companion` e abrir o app no Windows. Não há evidência visual do tema claro.

## Etapa 2 — Interface dedicada de voz (esfera animada)
**Feito (arquivos novos)**
- `windows/VoiceOrb.cs`: esfera animada (só desenho). Estados: preparando, ouvindo, pensando (órbita), falando, mudo. Coroa de barras = intensidade do áudio em tempo real (não é espectro). Respeita "mostrar animações" do Windows; anima só enquanto visível.
- `windows/VoiceStage.xaml(.cs)`: tela cheia sobre o chat com esfera, título de estado, transcrição, botões Silenciar microfone (Ctrl+M), Interromper, Encerrar conversa, Voltar ao chat (Esc; a conversa continua) e painel "Áudio e voz" (microfone, saída, voz, idioma).
- `windows/MainWindow.VoiceStage.cs` (partial): liga a tela ao estado já existente (`conversation`, `localFreeTalk`, `localLoading`, `listening`, `busy`, `awaitingSpeech`, `VoiceMicLevel`, `avatarLevel`) e aos handlers existentes (`EndConversation`, `InterruptVoiceTurn`). Os seletores apenas definem `SelectedItem` nas listas já existentes (`AudioInput`, `AudioOutput`, `VoiceChoice`, `Language`), então a lógica atual de salvar/aplicar continua valendo. A transcrição é lida dos parágrafos que `Add()` já coloca no chat.

**Alterações em arquivos compartilhados (mínimas)**
- `MainWindow.xaml`: `ContentRendered="VoiceStageStart"` no Window; o controle `<local:VoiceStage x:Name="VoiceStageView">`; botão "Abrir tela de voz" no painel de voz existente.
- `LocalWake.cs`, `UpdateLocalGate()`: **uma condição** — `voiceMicMuted||` no início do cálculo de `mode`. Quando mudo, a escuta local ignora o áudio (mode 0). Revisar.

**Limitações / contratos para o ChatGPT**
1. **Mudo (corrigido na base):** o `chatgpt-backend-v1` já trata `voiceMicMuted` também no caminho online (`StartWhisper`, `DataAvailable`, `StopRecording`); a nota anterior de que o mudo só valia na conversa local ficou obsoleta.
2. **Nível do microfone no modo online:** o `DataAvailable` do `recorder` já calcula `voiceLevel` (RMS) por conta própria, então a esfera reage ao microfone nos dois modos. A nota anterior estava errada.
3. **Troca de microfone durante a conversa:** a captura local já aberta mantém o dispositivo; vale na próxima conversa. Contrato opcional: reiniciar a captura ao trocar `AudioInput` com a conversa ativa.
4. A transcrição é um espelho do chat; se `Add()` passar a atualizar parágrafos existentes (streaming), ela só mostrará o texto do momento em que o parágrafo apareceu.

**Testes desta etapa (nada executado em Windows)**
- Verificado por script: XAML bem formado e nomes (`x:Name`) referenciados existem; chaves/parênteses balanceados nos `.cs` novos.
- **Não compilado nem executado.** Checklist manual pendente: abrir conversa local → tela aparece; falar → barras reagem; Nova responde → estado "falando" com barras; Interromper; Silenciar/Ativar (Ctrl+M); Voltar ao chat (Esc) e "Abrir tela de voz"; trocar tema claro/escuro com a tela aberta; Encerrar fecha a tela; redimensionar até 820×590.

## Pendências para o ChatGPT (lógica compartilhada — não alterei)
Cores fixas no código-behind que não acompanham o tema claro (chat/IDE ficam escuros no tema claro, legíveis mas inconsistentes):
- `ChatPresentation.cs:16`, `MainWindow.xaml.cs:146` (balões do chat: `#292929/#111111/#E4E4E4/#B0B0B0`)
- `CodeIdeWindow.xaml.cs:105,176` (cores do editor AvalonEdit)
- `CompanionExperience.cs:49-61`, `CompanionAvatar.cs` (avatar 2D)
Sugestão: ler os brushes com `Application.Current.FindResource("Nova.Bg.Raised")` etc. em vez de `FromRgb`. Posso fazer isso se você autorizar tocar esses arquivos.

## Contratos de integração
Nenhum novo nesta etapa (só UI). Contratos para Nova Code (diff antes/depois, aceitar/rejeitar/reverter, etapas do agente, testes) e Voice (nível de áudio em tempo real, estados) serão documentados aqui antes de qualquer tela que dependa deles.

## Próximas etapas planejadas
1. Cores fixas do código C# ligadas aos temas.
2. Nova Code: painel de alterações (diff) e etapas do agente, só com o que o backend já expõe.
3. Central de IA, MCP Hub, Chat (Markdown/realce de código), onboarding.


## Continuação ChatGPT (branch chatgpt-backend-v1)
Base sincronizada: fb14e692, CI do Claude aprovado. Mudo na conversa Whisper: descarta áudio pendente, cancela transcrição em andamento e bloqueia reinício até reativar; o áudio já enviado não pode ser recuperado. Reconhecimento local continua com gate. Medidor Whisper já calculava RMS no código existente. Interrupção por microfone fica bloqueada durante mudo. Timer da tela de voz encerrado com janela. Nova Code: diff real de linhas com limites de complexidade, visão de mudanças e arquivos integrais, botão de descartar proposta; aplicar ainda prepara abas, não salva. Testes unitários adicionados; execução Windows pendente. Sem mudança na main ou na branch do Claude.


### Voxtral 3 (ChatGPT)
Integração opcional com endpoints oficiais Mistral de transcrição de arquivo por turno e síntese WAV, voz Gabriela em português por padrão. Chave separada DPAPI, consentimento específico para áudio e texto, 20 chamadas por sessão compartilhadas e sem fallback online. Não é streaming realtime; testes de API real precisam de chave e autorização. Vosk/Whisper/Piper preservados.


### Voxtral Realtime (ChatGPT)
Modelo oficial de arquivo corrigido para voxtral-mini-transcribe-3. Nova opção Realtime conecta via WebSocket oficial, envia PCM 16 kHz mono enquanto microfone grava, mostra deltas no painel de voz e usa transcription.done para o turno. Latência de transcrição solicitada 480 ms (não garantia). Limite 20 chamadas combinado, consentimento separado para streaming, fila limitada, timeout, cancelamento e sem fallback pago. Geração de fala continua WAV por resposta; não há full-duplex nem streaming TTS neste commit. Validar API real com chave autorizada. Referências: https://docs.mistral.ai/studio/audio/speech-to-text/transcribe-in-realtime e https://docs.mistral.ai/studio/audio/speech-to-text/transcribe-files .


## v0.9.39 — correções de teste de usuário
Tema compartilhado em janelas auxiliares, histórico com datas e pesquisa, duplicação, escolha de persistência lembrada e proteção contra substituir arquivo antigo não restaurado. Navegação avançada recolhida, cabeçalho com modelo e estado, cartões de contas com verificação não generativa. Callback OAuth agora utiliza TCP exclusivamente loopback, porta mantida aberta até 10 minutos, state/PKCE preservados; OpenRouter state no callback_url. Notícias consultam fontes adicionais em paralelo, filtram dia local quando pedido hoje, mostram falha real. Build completo habilitado na branch de desenvolvimento. Teste de login real, contraste e pesquisa na rede do usuário pendente. Nenhuma alteração na main ou claude-ui-v1.

Complemento: notícias gerais em português também consultam RSS direto de Agência Brasil, G1 e BBC Brasil; não misturam manchetes gerais em pesquisas específicas. Status de chave OpenRouter volta a não verificado após alteração manual. Histórico preservado pode ser restaurado diretamente da barra lateral.


## v0.9.40 — primeira central de recursos
Central Nova com Memory (CRUD e busca do perfil existente), Swarm (dois provedores de famílias distintas, até três chamadas gratuitas/locais com consentimento e cancelamento, sem contexto oculto), Study e Gaming (preparam prompts no chat; Gaming abre Vision supervisionada), Deep Research (até três consultas públicas com referências, sem leitura integral), Rotinas (lembretes locais persistidos via DPAPI, somente app aberto), Guardian (status de permissões e parada). Nenhuma instalação ou serviço obrigatório adicional. Testes de regras adicionados. Não há colaboração de agentes com execução de código, pesquisa de páginas integrais, notificações com app fechado nem automação de jogos.

Complemento Nova Code: planejamento separado da execução, sugestão de trecho IA com contexto limitado e revisão antes de inserir, autocompletar local por Ctrl+Espaço, checkpoint em memória do último lote não salvo (não reverte disco, bloqueia conflitos e é invalidado ao salvar). Guardian abre Privacidade; pesquisa respeita cancelamento global. GitHub completo, terminal genérico, prévia web, agente multi-etapas com execução e streaming de TTS ainda são pendências.

Revisão de privacidade: planejamento e sugestões isolam histórico do IDE e memória/perfil de projeto no prompt. Git ganhou consultas locais de diferenças (estatísticas), commits e branches; não realiza push/commit. Lembretes aguardam a Nova estar ativa para evitar sobrepor outros apps.


## v0.9.41 — feedback de interface e seleção de IA
Link do site oficial, contraste explícito em botões e template de lista, dicionário ampliado e vínculo do idioma de conversa ao alterar interface; seletor separado continua disponível. Comando local de troca de provedor sem chamada externa e sem seleção de credencial ausente, chat e IDE independentes. Configuração modal do Code, atalhos identificados e mensagens quando faltam pasta/Git/SDK. Tradução integral de mensagens dinâmicas e telas auxiliares ainda não concluída; motores de voz dependem do idioma disponível. Teste visual e de áudio no Windows pendente.

Complemento: comando aceita pedidos informais e educados, seleção explícita desativa fallback no chat e Code usa provedor específico sem fallback (Automático mantém rotas). Seletor de fala salva imediatamente e mostra disponibilidade do Windows/Piper/Vosk; saudação local acompanha idioma. ComboBox editável recupera campo de texto para IDs de modelo. Não há tradução completa de todos os erros locais.


## v0.9.42 — foco TCC
Projeto exemplo criado em pasta nova escolhida pelo usuário (template local, não IA); prévia estática de HTML com scripts, rede, navegação e downloads bloqueados; checkpoint explícito por arquivo com DPAPI, revisão antes de restaurar na aba; painel de comandos predefinidos, diagnóstico e roteiro TCC. Sem nova dependência. Testes de regras adicionados. Validar WebView2, UI e APIs no Windows. Sem terminal livre ou GitHub remoto.


## v0.9.43 — reforço de segurança
Proteção de gravações DPAPI e leituras limitadas, OAuth mais estrito, anexos com limites prévios, transporte HTTP sem redirecionamento/cookies, ambiente reduzido de processos, auditoria NuGet e npm bloqueando advisories altos/críticos. Testes de regras e política SECURITY.md. Não é sandbox, não é pentest e não atualiza dependências cegamente; CI deve identificar advisories para revisão. Mantém formato de armazenamento existente.

## Sessão `claude-development` (base `chatgpt-backend-v1`, v0.9.43)
- Detalhes, problema do CI e decisões em `docs/AI-COLLABORATION.md` (seção "Registro do Claude").
- Feito: diagnóstico de erro no Nova Code (`CodeIdeWindow.Diagnostics.cs`, botão "Corrigir erro com a Nova"); auditoria estática de handlers (nenhum ausente).
- Pendente: revisão de arquitetura (duplicação, condições de corrida), roteamento de IA (seleção automática, cota, fallback), MCP, terminal livre (decisão de segurança), testes automatizados.
- Verificação: nenhuma compilação/execução (CI da base bloqueado no avatar renderer).

- Avatar 3D (`windows/avatar3d/src.js`): piscar irregular, visemas (aa/ih/ou/ee/oh) na fala, pose suavizada entre estados. Só `node --check` (sintaxe) e o build do CI; sem teste visual.
