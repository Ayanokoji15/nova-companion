NOVA COMPANION v0.9.21 — ATUALIZAÇÃO
1. Feche a Nova completamente.
2. Faça uma cópia de segurança da pasta da versão anterior.
3. Extraia Nova-Update-Windows-x64 por cima da pasta que já contém NovaCompanion.exe, preservando as subpastas voice-pack e avatar-pack. Substitua arquivos do aplicativo quando solicitado. Não exclua a pasta antiga.
4. Se ainda não tiver avatar-pack/model.vrm, extraia Nova-Avatar-Pack na mesma pasta. O arquivo de licença deve ficar junto ao modelo.
5. Abra NovaCompanion.exe. Em Configurações > Companion, habilite Usar avatar 3D, caso necessário.
6. Se já tiver o voice-pack da v0.8.12 ou posterior, não precisa baixar o pacote de voz novamente. Para instalação nova, use Nova-Companion-Windows-COMPLETO.
O pacote padrão contém o runtime .NET; o opcional Lite exige .NET 10 Desktop Runtime x64 previamente instalado. O WebView2 Runtime do Windows é necessário para 3D. Não há instalação automática de runtime, cobrança ou download do modelo durante a execução.
A atualização é modular, não um patch binário diferencial. O tamanho final é mostrado no GitHub Actions.
Modelo padrão: Nova por VTubeMe (https://vtubeme.com), CC BY 4.0. Aparência e movimentos dependem do modelo.

Para pesquisar: Nova, pesquise notícias de War Thunder. Para abrir resultados no Google: Nova, pesquise no Google War Thunder. Para abrir um site: Nova, abra War Thunder Live. Navegação exige automação autorizada e confirmação do endereço.

NOVA INTELLIGENCE: abra Configurações > Inteligência. Groq 20B/120B continuam usando a chave antiga, também utilizada por Whisper/Vision. Selecione Gemini gratuito ou OpenRouter Free e salve a chave própria de cada serviço. Gemini gratuito exige projeto sem faturamento habilitado. Gratuito automático tenta Groq, Gemini, OpenRouter e Ollama local configurados; confirma o envio a novos provedores na sessão. Premium: escolha OpenAI GPT, Grok, Claude, Gemini premium ou DeepSeek; altere o ID do modelo se necessário e salve sua chave. Cada solicitação paga exige confirmação, até o limite de requisições da sessão. Não é um limite em dinheiro: configure o orçamento no próprio provedor. Ollama precisa estar instalado separadamente com um modelo local já baixado e nuvem desativada. Não há download automático nem fallback pago. Os provedores adicionais trabalham inicialmente com chat de texto; as ferramentas locais explícitas permanecem, e voz/visão continuam na Groq. Nenhum teste com credenciais reais foi realizado.

Padrão: gratuito automático, Gemini 3.8 Flash primeiro, depois Gemini 3.5 Flash-Lite (mesma chave Google), Qwen 3.8 27B, GPT-OSS 120B, GPT-OSS 20B, OpenRouter Free e Ollama local. Se não houver chave Gemini, pule para Groq ou outro provedor configurado. Use somente contas sem faturamento. Nenhum modelo premium entra nessa rota.


CONTAS CONECTADAS — v0.9.22 (experimental)
Configurações > Inteligência > Contas conectadas. Continue with ChatGPT abre o navegador oficial para autorizar a franquia de uma conta elegível. Escolha o modelo liberado, confira limites em Gerenciar uso e desative créditos adicionais se desejar custo extra zero. Não pede senha ou cookies e não importa histórico do ChatGPT. A Nova protege tokens neste Windows, usa a API Responses oficial em modo stream e não usa API paga como fallback. Desconectar tenta revogar a sessão; se a revogação falhar, desconecte também pelo ChatGPT. A opção OpenRouter conecta a conta via autorização PKCE e fixa a rota openrouter/free. Para os demais provedores, Abra portal do provedor e configure a chave própria. O login não transforma assinatura de chat em créditos da API. Esta integração é experimental: requer validação real de OAuth, descoberta de modelos, uso da franquia e revogação em Windows. Não compartilhe tokens, senhas ou códigos com o desenvolvedor.


NOVA CODE — v0.9.23
Configurações > Inteligência: 20 opções fixas, mais catálogo de modelos :free do OpenRouter. Configure Cerebras Free Trial, Mistral Experiment e SambaNova sem faturamento/método de pagamento. Cada provedor possui limites próprios e disponibilidade variável; não são tokens ilimitados. A chave SambaNova também atende Gemma; o catálogo OpenRouter gratuito aceita somente IDs :free ou openrouter/free. O modo automático nunca seleciona premium nem ChatGPT conectado. Em Nova Code, ative o modo programação, cole objetivos e trechos do projeto, salve/carregue opcionalmente o contexto local protegido e prossiga com a mesma conversa quando trocar o modelo. Contexto de até 24 mensagens e orçamento de caracteres limitado, saída solicitada de até 4096 tokens em adaptadores compatíveis; limites reais variam. Não há agente de edição/execução de código, apenas sugestões no chat. Cotas, OAuth e compilação não validados nesta rodada.


v0.9.24: Nova Code > Projeto local. Escolha uma pasta de projeto em disco local, selecione um arquivo, visualize e revise seu conteúdo, depois anexe a prévia à próxima consulta. A Nova não envia a pasta inteira, não modifica arquivos e não executa código. Os filtros não garantem remoção de informações privadas. O anexo é limitado e usado em uma consulta, inclusive alternativas autorizadas nessa consulta. Vibe Coding passa a ser a prioridade do produto.


v0.9.26 — Nova Code abre maximizada ao iniciar. A Companion e os ajustes ficam acessíveis no cabeçalho da IDE. Selecione uma pasta para começar. Confirme VERSAO.txt e o título da janela antes de testar; o ZIP inclui o nome da branch. A IDE usa uma janela modal e os ajustes fecham o espaço atual (alterações não salvas exigem confirmação). Build e teste de interface ainda não confirmados.
