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

## Pendências para o ChatGPT (lógica compartilhada — não alterei)
Cores fixas no código-behind que não acompanham o tema claro (chat/IDE ficam escuros no tema claro, legíveis mas inconsistentes):
- `ChatPresentation.cs:16`, `MainWindow.xaml.cs:146` (balões do chat: `#292929/#111111/#E4E4E4/#B0B0B0`)
- `CodeIdeWindow.xaml.cs:105,176` (cores do editor AvalonEdit)
- `CompanionExperience.cs:49-61`, `CompanionAvatar.cs` (avatar 2D)
Sugestão: ler os brushes com `Application.Current.FindResource("Nova.Bg.Raised")` etc. em vez de `FromRgb`. Posso fazer isso se você autorizar tocar esses arquivos.

## Contratos de integração
Nenhum novo nesta etapa (só UI). Contratos para Nova Code (diff antes/depois, aceitar/rejeitar/reverter, etapas do agente, testes) e Voice (nível de áudio em tempo real, estados) serão documentados aqui antes de qualquer tela que dependa deles.

## Próximas etapas planejadas
1. Nova Voice: esfera animada + estados (usa `VoiceEngine`/`VoiceSessionUi` existentes).
2. Nova Code: painel de alterações (diff) e etapas do agente, só com o que o backend já expõe.
3. Central de IA, MCP Hub, Chat (Markdown/realce de código), onboarding.
