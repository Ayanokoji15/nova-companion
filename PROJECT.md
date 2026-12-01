# Nova Companion v0.5.1 — correções
Windows: página de configurações com abas Geral, Inteligência, Voz e Privacidade; preferências locais persistentes sem credenciais; teste de disponibilidade do modelo e chave; teste de voz; instruções de ditado Windows + H se reconhecimento local ausente; permissões por sessão e confirmação para cada abertura; atalhos e chat reorganizado. Android: configurações em área própria, preferências salvas manualmente, diagnóstico de microfone. Chave Windows protegida por DPAPI, Android em sessão; histórico opcional sem criptografia. IA online depende da cota gratuita e não muda para serviços pagos. Ditado do sistema pode exigir internet e idioma instalado. Captura de tela e automação geral ainda não implementadas. Compilação e testes reais pendentes.

## v0.5.2
Whisper Large V3 Turbo via Groq, gravações autorizadas de até 30 segundos, transcrição revisável, idioma selecionado ou automático. Windows grava WAV em memória com NAudio; Android grava AAC em cache e exclui após envio/cancelamento. Reconhecimento nativo alternativo; síntese de voz continua dependente do dispositivo. Cota gratuita depende do provedor e da conta. Sem fallback pago. Compilação e testes pendentes.

## v0.5.8 (Windows)
Reconhecimento de variações explícitas de comandos locais em português, mantendo confirmação. Consulta pública PTAX USD/BRL do Banco Central, com data e fonte, somente quando online autorizado; não representa cotação de mercado ao vivo. Pesquisa geral e integração ampla de ferramentas ainda pendentes. Compilação e testes pendentes.

## v0.6 Nova Vision (Windows)
Captura manual de monitor selecionado, minimização temporária, prévia local em memória e confirmação de envio por imagem. Qwen 3.8 27B via chave Groq existente, apenas conta gratuita confirmada pelo usuário; sem fallback pago. Imagem descartada após análise. Sem captura contínua ou Android Vision nesta etapa. Compilação e testes pendentes.

## v0.6.1 (Windows)
Prévia contínua local opcional (1, 3, 5 ou 10 segundos), um quadro em memória, captura em thread de trabalho, resolução máxima 1280 px no lado maior, indicador e parada no menu lateral. Sem envio automático à IA; análise manual continua exigindo confirmação por imagem. Pode capturar a própria janela da Nova. Compilação e validação no Windows pendentes.

## v0.6.2 (Windows)
Perguntas sobre tela pelo chat ou transcrição de voz com visão contínua ativa e autorização explícita de sessão. Captura nova a cada solicitação, intervalo mínimo de 15 segundos, modelo visual existente, sem envio periódico. Parar visão revoga autorização e cancela análise pendente. Resposta utiliza fluxo de chat e voz já existente. Compilação e validação pendentes.

## v0.6.3 (Windows)
Identificação opcional do processo em primeiro plano no monitor compartilhado, catálogo inicial de jogos e aplicativos, contexto local aproximado nas solicitações visuais autorizadas. Não lê memória de jogos, não usa títulos de janelas, não executa comandos em jogos. Reconhecimento de outros processos por nome. Compilação e testes pendentes.

## v0.6.4 (Windows)
Comparação de amostras de tela em tons de cinza (64 × 36), percentual de pixels com alteração de intensidade >= 24, limiar ajustável de 5–60%, intervalo mínimo de 10 segundos para eventos visuais, registro de até 12 eventos em RAM e transições de aplicativos quando autorizadas. Nenhum envio adicional à IA. Não identifica semanticamente eventos de jogos. Compilação e testes pendentes.

## v0.6.5 (Windows)
Comentários espontâneos opcionais, autorização separada para envio automático de imagens, limitação de cinco consultas por sessão e intervalo de 1/2/5 minutos. Respostas silenciosas quando não há observação útil; comentários falados opcionais, pausados durante conversa por voz e consultas do usuário. Sem fallback pago. Parar visão revoga autorização. Compilação e testes pendentes.

## v0.6.6 (Windows)
Memória visual opcional em RAM: oito observações textuais, quatro últimas como contexto em análises autorizadas pelo chat e comentários proativos, consulta local do histórico e limpeza manual ou ao parar visão. Capturas não persistidas. Perguntas visuais e respostas correspondentes excluídas do histórico persistente do chat. Compilação e validação pendentes.

## v0.6.7 (Windows)
Qualidade ajustável de captura (800/1280/1600 px), prévia atualizada somente quando visível, limite compartilhado de 30 consultas visuais por execução e intervalo de 15 segundos, bloqueio após HTTP 429, cancelamento ao revogar permissões, exclusão de consultas de identificação de apps do histórico persistente e revisão de status de fala. Limites locais não garantem cota do provedor. Validação de compilação e desempenho pendentes.

## v0.6.8 Windows
Diálogo local e nome persistente compartilhado com ativação, clima direto via Open-Meteo para uso educacional não comercial (consentimento de pesquisa online), diagnóstico do catálogo visual, tratamento de HTTP e Retry-After, histórico enviado reduzido a 12 mensagens e limite de saída reduzido. Sem fallback automático pago ou alternativo. Testes pendentes.

## v0.6.9 (Windows)
Comandos naturais, pesquisa direta, seleção manual GPT-OSS 20B/120B, diagnóstico e pausa após limite de API. O usuário aprovou os oito testes finais.

## v0.6.10 (Windows)
Resultados de busca com título, fonte, data e hiperlinks HTTPS com rótulos curtos; confirmação antes de abrir navegador. URLs removidas da leitura por voz no chat. Pesquisa de notícias prioriza RSS, com ordenação dos resultados retornados por data. Nenhum encurtador externo ou custo adicional. Compilação e teste pendentes.

## v0.7.7 (Windows; atualização cumulativa da Nova Voice)
Preserva v0.6.10; Piper portátil 2023.11.14-2 com voz pt_BR-faber-medium (modelo opcional), reprodução PCM progressiva em RAM, fallback local SAPI, Vosk 0.3.38 com modelo português pequeno, ativação por nome e comando subsequente ou na mesma frase, interrupção por botão e palavra 'pare' em modo fones, bloqueio de reconhecimento durante reprodução no modo padrão e proteção de 650 ms, pausa Whisper configurável, seleção de saída e estilos de velocidade/pausas, diagnóstico de pacote e tempo até o primeiro áudio. Não implementa AEC acústico, emoção neural avançada, reconhecimento de qualquer palavra com precisão garantida ou streaming de tokens do LLM. Android inalterado. O pacote opcional é produzido no workflow Build Nova Companion quando executado manualmente na branch v0.7.7. Baixe o ZIP Nova-Voice-Pack-PT e extraia a pasta voice-pack ao lado de NovaCompanion.exe. Não instale Python. Use Configurações > Voz para selecionar Piper e iniciar escuta local. Preserve todas as DLLs do artefato Windows. Não mova arquivos de terceiros isoladamente. Pipeline e execução ainda precisam ser validados. Licenças: Piper upstream e modelo Faber (card CC0 dataset); Vosk Apache 2.0. Sem nova API paga.

## v0.7.8 (Windows — interface)
Redesign WPF: navegação lateral com indicação da página ativa, avatar reduzido, chat com separação de mensagens e campo de entrada, atalhos recolhíveis, configurações organizadas em Geral/Inteligência/Voz/Microfone/Privacidade, Vision em Tela/Automação/Desempenho e controles agrupados em seções. Preserva nomes de controles e eventos da v0.7.7. Workflow manual também gera o pacote opcional na branch v0.7.8. Sem novos serviços. Novos rótulos ainda não possuem traduções completas. Compilação e validação visual pendentes.

## v0.7.9
Artefato Windows COMPLETO em execução manual, consultas meteorológicas de até quatro cidades com siglas estaduais, diagnóstico do caminho do pacote de voz, interrupção local por resultado parcial e status de voz que preserva bloqueio de cota. Compilação e testes de execução pendentes; causas de falhas visuais e de IA não confirmadas.

## v0.8.9 — Nova JARVIS (Windows, candidata)
Atualização cumulativa: entrada supervisionada (mouse e texto no Bloco de notas), foco/fechamento normal de janela escolhida, abertura de aplicativos de lista fixa, arquivos limitados à pasta escolhida (sem sobrescrita/exclusão/execução de scripts), navegador HTTPS mediante confirmação, programação por chat e criação de código-fonte local, planos explícitos de até seis etapas, leitura de CPU/RAM/discos e RAM da Nova, inicialização opcional HKCU Run, autorização de sessão, registro em RAM e parada Ctrl+Alt+F12 ou botão. Não há automação irrestrita, navegação interna de páginas, execução de código, autonomia de fundo ou medição GPU. Comandos JARVIS não são enviados ao modelo nem salvos no histórico. Interrupção Vosk dedicada com fones e consentimento, meteorologia em paralelo com diagnóstico por cidade. Android inalterado. Compilação e validação funcional pendentes. Utilize workflow manual e artefato Windows COMPLETO. Sem nova API paga.

Planejador opcional com Groq: objetivo enviado com consentimento, proposta JSON de até seis comandos permitidos, sem executar automaticamente. O plano passa pelo mesmo controle de permissões e confirmação. Não usa dados do monitor ou conteúdo da pasta como contexto automático.

## v0.8.10 — Online prioritário
IA e pesquisa ativadas por padrão conforme preferência do usuário, preferências e modelo persistidos localmente ao alterar e ao fechar. Chave permanece protegida por DPAPI quando salva pelo usuário. Status diferencia falta de chave, ausência de conexão, falha da IA e cota. Comandos locais e pesquisas diretas permanecem disponíveis independentemente da IA. Nenhuma consulta automática na abertura. Permissões de visão, microfone e JARVIS permanecem por sessão. Compilação pendente.

## v0.8.11
Permissão geral persistente para automações locais supervisionadas, incluindo JARVIS e ações rápidas. Uma autorização inicial; confirmação individual das ações mantida. Parada de emergência revoga também a preferência persistente. Captura e microfone não são iniciados automaticamente. Compilação pendente.

## v0.8.12
Abertura por atalhos instalados no menu Iniciar, protocolos registrados para War Thunder (Steam) e Roblox, fechamento normal pelo nome quando houver janela única, localização automática do Bloco de notas e espera de foco confirmado, seleção de pasta quando necessária, diagnóstico de erros de arquivos e interrupção Vosk inicializada antes da reprodução. Comando direto no chat ou voz: Nova, crie um bloco de notas escrito: TEXTO. Abre nova janela e digita apenas se o alvo puder ser confirmado. Não garante jogos instalados fora dos atalhos, fechamento de processos elevados nem reconhecimento de fala. Compilação e testes pendentes.

## v0.9.0 — Companion inicial
Correção de criação e abertura de pastas com confirmação do caminho completo. Destinos explícitos: disco por letra, área de trabalho ou documentos. Perfil de personalidade livre e modos adicionais, memória explícita até 50 itens protegidos por DPAPI, comandos lembrar/listar/esquecer e exclusão pelo painel. Até 15 lembranças acompanham a IA quando habilitada. Sem captura ou memorização automática. Avatar avançado e comportamento espontâneo ficam para próximas etapas. Compilação pendente; Android inalterado.

## v0.9.9 — Companion cumulativa
Avatar vetorial WPF desenhado em tempo real, quatro paletas, respiração/piscadas, expressões ligadas aos estados da interface, boca por intensidade RMS do áudio PCM reproduzido (aproximação, não fonemas), janela flutuante arrastável com Chat e Parar. Preferências visuais persistidas. Presença espontânea local opcional por sessão, até três mensagens predefinidas, após 15 minutos de inatividade e 30 minutos entre mensagens; não usa IA nem coleta dados. Memória seleciona até 15 lembranças explícitas por relevância lexical e recência. Parada de emergência desativa presença espontânea. Android inalterado. Compilação e testes práticos pendentes. Não é avatar 3D nem Live2D; não possui emoções reais. Sem novos serviços pagos.

## v0.9.10 — Realistic Avatar engine
Renderizador VRM local com Three.js, three-vrm, Vite e WebView2; modelo importado pelo usuário, limite 100 MB, sem modelo humano incluído. Iluminação, câmera de busto, expressões suportadas pelo modelo, piscadas, movimentos leves e abertura labial por RMS. Qualidade 30/60 FPS alvo. Rede externa bloqueada no WebView, modelo local e fallback 2D. Avatar flutuante ainda 2D. Dependências compiladas no GitHub Actions. Runtime WebView2 necessário. Não há cobrança de API gráfica. Build e testes pendentes.

## v0.9.17 — Avatar 3D e atualização modular (candidata)
Motor VRM local aprimorado, pacote padrão Nova/VTubeMe (CC BY 4.0, créditos e SHA-256) obtido e validado no CI, sem download automático no PC. Importação local, restauração do padrão, enquadramento busto/corpo, qualidade e pausa gráfica, movimentos leves de cabeça, olhar e tórax, piscadas, sorriso, boca suavizada por RMS, personalização experimental de tonalidade por material. Avatar flutuante usa um único WebView2 (alternado com a janela principal), fallback neutro sem o rosto vetorial antigo. Recursos locais servidos por allowlist, rede externa e permissões bloqueadas. Seletor de pasta com janela proprietária e abertura da última pasta criada. Pacotes separados Nova-Update-Windows-x64, Nova-Avatar-Pack, Nova-Voice-Pack-PT (no workflow completo), opcional Lite com .NET 10 Desktop Runtime preinstalado, e COMPLETO. Não é patch binário diferencial: reutiliza voz e avatar. O VRM de origem não possui spring bones, portanto não tem cabelo/roupa com movimento independente, nem sincronização por fonemas. Não corresponde exatamente aos conceitos fotográficos. Build, download efetivo do VRM e testes no Windows ainda não confirmados. Android inalterado.

## v0.9.19 — Web e correções (candidata)
Reconhecimento local de navegação natural por chat/voz, resolução de sites conhecidos ou HTTPS explícito, desambiguação temporária e confirmação de endereço completo. Busca por texto independente de IA, Bing RSS, Wikipedia e Google News em paralelo, limites de tempo/tamanho e links reais, fallback Google no navegador, pesquisa explícita no Google por comando. Fontes externas não podem autorizar ações locais. Sem APIs pagas adicionais. Testes de regras de intenção adicionados ao CI; manifesto SHA-256 no pacote. Redução da iluminação, ajuste de tamanho CSS do canvas e enquadramento por proporção; fallback ao falhar. Modelo feminino personalizado da branch experimental não foi validado e não foi incluído. Compilação e testes Windows pendentes; não há garantia de eliminação de todos os bugs.

## v0.9.21 — Nova Intelligence (candidata)
Seletor de 11 modos, incluindo GPT-OSS, Gemini gratuito, OpenRouter Free, modo automático gratuito, Ollama local e cinco provedores/modelos premium. Credenciais por opção DPAPI CurrentUser; Groq original preservada. Premium exige chave, ID de modelo e confirmação a cada chamada; limite configurável de tentativas por sessão (não monetário), sem fallback premium. Free Gemini só para projeto sem faturamento, mediante confirmação do usuário. Novos adaptadores de texto; ferramentas Groq permanecem no modo Groq manual, comandos explícitos locais em todos. Ollama requer instalação e modelo local; a Nova não baixa nem inicia serviço. Ainda sem validação com chaves reais ou build Windows confirmado.

Revisão do padrão v0.9.21: gratuito automático prioriza Gemini 3.8 Flash, Flash-Lite, Qwen 3.8 27B, GPT-OSS 120B, GPT-OSS 20B, OpenRouter Free e Ollama. Novos índices 11/12 mantêm compatibilidade das preferências premium. A chave Gemini é compartilhada entre os dois modelos gratuitos; Qwen utiliza a chave Groq existente. Referências de IDs e disponibilidade: https://ai.google.dev/gemini-api/docs/pricing e https://console.groq.com/docs/models. Cotas e acesso reais não foram testados.

## v0.9.22 — Contas conectadas (experimental)
14 opções de inteligência. Sign in with ChatGPT por OAuth local oficialmente documentado: estado/nonce/PKCE, registro dinâmico por instalação, JWKS e validação de ID token, DPAPI, renovação/revogação, descoberta dos modelos permitidos e streaming Responses com store=false. Plano selecionado explicitamente, não integra fallback automático. OpenRouter OAuth PKCE gera chave própria restrita pela aplicação à rota openrouter/free. Portais e chaves para demais provedores. Sem login real, build Windows ou testes de consumo confirmados. Referências: https://developers.openai.com/siwc/token-sharing-open-source e https://openrouter.ai/docs/guides/overview/auth/oauth. Não publicar o fluxo como validado até teste ponta a ponta.

## v0.9.23 — Nova Code (candidata)
20 opções fixas; Cerebras, Mistral Experiment, SambaNova GPT-OSS/Gemma e seleção específica OpenRouter free/premium. Catálogo público OpenRouter filtra IDs :free, preço de entrada/saída zero, saída textual e contexto >=8192; rota gratuita exclui premium e assinatura. Contexto de programação manual, persistência DPAPI opcional, até 24 mensagens e orçamento de caracteres. Respostas de até 4096 tokens solicitados onde compatível. Sem editor de projeto ou execução autônoma. Planos gratuitos exigem confirmação de ausência de faturamento, sem verificação remota pela chave. Referências: https://inference-docs.cerebras.ai/support/rate-limits ; https://docs.sambanova.ai/docs/en/models/rate-limits ; https://docs.mistral.ai/admin/billing-usage/usage-limits ; https://openrouter.ai/collections/free-models. Build e acesso reais pendentes.

## Direção do produto — Vibe Coding primeiro (v0.9.24)
Decisão do usuário: a Nova é prioritariamente uma ferramenta de desenvolvimento com IA, também capaz de conversar naturalmente sobre diversos assuntos. Avatar e voz são complementares. Prioridades: 1) entendimento de projetos e contexto persistente, 2) edição supervisionada com diff e restauração, 3) execução de testes e correção em ciclos com autorização e limites, 4) Git/GitHub e distribuição, 5) polimento de avatar/voz. Na seleção de modelos, avaliar qualidade real de programação, raciocínio, conversação, tamanho de contexto, disponibilidade, preço e limites; validar IDs e documentação oficial e usar benchmarks comparáveis, não número de parâmetros isolado. Priorizar o melhor modelo disponível dentro da faixa gratuita ou plano explicitamente escolhido, nunca ativar cobrança automática. Não confundir modelo configurado com integração testada. Nesta versão: explorador local somente leitura com pasta explícita, limites, exclusões de nomes, prévia e anexo de uma consulta mediante consentimento. Não edita nem executa arquivos; filtro não garante remoção de segredos. Compilação e testes Windows ainda pendentes.

## Ecossistema modular e catálogo público
Nova Code é o núcleo do produto: IDE inspirada no VS Code, com árvore de arquivos, editor com abas, realce de sintaxe, chat contextual, diffs, terminal supervisionado, testes e Git como metas prioritárias. Nova Intelligence concentra provedores e pesquisa; Nova JARVIS concentra automação; Nova Companion concentra voz, memória e avatar. Nova Creative (imagem/design) e Nova Studio (áudio/vídeo) são módulos planejados, sem desviar a prioridade da IDE. O arquivo docs/product-catalog.json registra as 23 plataformas/modelos sugeridos pelo usuário com estado real de integração e observações; não representa 23 APIs disponíveis. O site deve separar experimental, em desenvolvimento e planejado, sem inventar links de download, disponibilidade ou preços. Windows e Android têm código no projeto; demais plataformas não estão validadas. Manter API, conta/assinatura e catálogo externo separados. Nenhum gasto ou publicação pública automática.

## v0.9.25 — Nova Code IDE (candidata experimental)
Nova Code abre uma janela dedicada inspirada no VS Code, com explorador em árvore, filtro de caminhos, até 12 abas AvalonEdit com realce de sintaxe e linhas, painel de agente e seletor de IA, criação de arquivo e salvamento explícitos, verificação de conflitos externos e recuperação da versão anterior em memória. Comparação lado a lado com proposta editável; não é diff semântico e não aplica automaticamente. Chat separado por projeto; conteúdo de arquivo enviado somente com autorização por consulta. Testes .NET --no-restore e git status supervisionados, quando SDK/Git já estiverem instalados; teste executa código confiável com permissões do usuário, sem sandbox. Sem instalação automática, terminal arbitrário, commit/push automático ou agente autônomo. Website/index.html (pasta website/) contém página PT-BR, catálogo filtrável, módulos, disponibilidade por plataforma e FAQ estático; robots.txt incluído. Domínio, sitemap real, deploy, downloads públicos, indexação e suporte com IA ainda pendentes. Build Windows e validação ponta a ponta não confirmados.


## v0.9.27 — Interface unificada (candidata Windows)
Nova Code incorporada como UserControl na janela principal WPF, com navegação Chat/Code/Configurações e atalhos. Preserva abas, projeto e agente em memória entre módulos; modelos compartilham a seleção e parada de emergência solicita cancelamento da IDE. Fechamento respeita alterações não salvas e operações pendentes. A IDE mantém o espaço total da janela, com barra superior adaptável. Avatar flutuante opcional e diálogos continuam separados. Não altera integrações, permissões, persistência ou Android. Build e testes de interface pendentes.
Polimento: ícone próprio multirresolução, foco restaurado ao abrir editor, sincronização do seletor durante operações locais e proteção do rascunho do agente quando a IA está ocupada.

## v0.9.28 — Avatar padrão incluso (Windows)
O pipeline de Windows exige pacote VRM padrão Nova de VTubeMe (CC BY 4.0, créditos incluídos) validado e com checksum antes de disponibilizar o artefato. O mesmo modelo integra ZIP comum, leve e completo; pacote separado mantido para reparo. A primeira instalação abre Chat com avatar, preservando inicialização normal da IDE nas sessões seguintes. Preferências e VRMs importados são preservados. Falhas gráficas mantêm fallback e opção de nova tentativa sem desativar permanentemente o avatar. Renderização pausa quando o painel está oculto. Requer WebView2 Runtime e GPU compatível. Voz offline completa permanece opcional. Android não alterado. Build e testes manuais pendentes.

## v0.9.29 — Navegação fixa e retrato do avatar (Windows)
Botão explícito de retorno ao Code fixado acima do avatar e independente da rolagem; retorno ao Chat destacado na IDE. Avatar com card compacto, câmera adaptativa aos dois eixos e luz neutra mais suave. Modelo VTubeMe e personalizações preservados. Evita encerrar voz quando não há sessão ativa. Testes manuais visuais e build pendentes.


## v0.9.30 — Nova Smart API (candidata Windows)
Base v0.9.29 (avatar e navegação preservados). Rota gratuita automática OpenRouter primeiro, detecção de modelo Ollama instalado, importação opcional de chaves existentes de variáveis de ambiente para DPAPI, estado de configuração/cooldown, fallback opcional habilitado para IA gratuita escolhida. O OAuth OpenRouter existente ativa Smart API; ChatGPT continua uso explícito do plano. Sem captura de cookies/senhas, criação automática de contas ou credenciais sem consentimento, sem fallback para modelos pagos e sem promessa de cota infinita. Verificar funcionamento real de login, modelos e cotas. Android não modificado.

Polimento UX: iniciar no chat, navegação baseada em tarefas, ações principais acima do avatar, exemplos de mensagens e guia local; configurações IA simplificadas com detalhes técnicos recolhidos. A interface nova permanece em português e requer teste visual.


## v0.9.31 — Nova Offline (candidata Windows)
Instalação assistida via WinGet oficial, download de modelo local permitido com confirmação, escolha de três tamanhos, progresso, cancelamento e verificação de espaço. O modelo e a autorização de iniciar serviço são persistidos localmente; processos iniciados pela Nova encerrados ao fechar. Ollama portátil opcional na build manual, porta loopback separada, modelo Qwen2.5 1.5B e licenças incluídas. Download Standard não aumenta vários GB. Sem instalação ou downloads silenciosos e sem uso de modelos cloud. Teste manual, build e compatibilidade do pacote offline pendentes. Android inalterado.


## v0.9.32 — Chat redesign
Interface escura inspirada em chats modernos, entrada central e seletor de IA junto ao compositor, menu recolhível, sugestões e cópia de resposta. Cancelamento lógico de turno, preservação do editor e do Smart API. Testes de compilação e visual pendentes.


## v0.9.33 — consolidação candidata
Histórico por conversa e opt-in DPAPI, anexos individuais com prévia, limite de 10 MB e 16 mil caracteres/10 páginas, sem salvar conteúdo anexado no histórico. Imagens em rota Groq visual explícita; PDF via PdfPig 0.1.16. Transporte de IA cancelável, contexto IDE separado, salvar todos e proteção de aplicação da proposta. Instalador per-user Inno Setup e verificação opt-in de releases. Sem assinatura digital, atualização silenciosa, OCR ou teste manual confirmado. Requer revisão antes de V1.0.


## v0.9.34 — projeto e voz
Agente supervisionado multi-arquivo com contexto revisável, propostas JSON, validação de caminhos e conflitos; código aplicado apenas às abas até salvar. A conversa falada oferece modo contínuo online ou Vosk português, painel de estado e cancelamento; ajuste de detecção de voz e respostas concisas. Geração do pacote completo de voz na branch. Ainda não há teste real de latência, qualidade de reconhecimento, geração de propostas ou hardware.


## v0.9.35 — Claude e distribuição de voz
Integração da API oficial Anthropic já existente com fluxo de configuração dedicado, catálogo validado por chave própria, credencial protegida, modelo IDE independente e saídas estruturadas para propostas. Limites e confirmação pagos permanecem; nenhum login de terceiros com tokens Claude.ai. Corrigido empacotamento Vosk para layouts com final.mdl na raiz ou am/. Windows e pacote completo precisam de validação. Não há chamada real Anthropic sem credenciais.


## v0.9.36 — revisão de experiência
Preserva a v0.9.35 (Claude e correção do layout Vosk). Propostas multi-arquivo agora podem usar edições pontuais de correspondência única, com testes de conflitos e CRLF; revisão abre automaticamente. Voz recebe seletor claro de reconhecimento, medidor de áudio e interrupção, teste CI de processamento de áudio sintetizado. Sem execução automática de código ou cobrança automática. Testes reais de microfone, precisão, tempo de resposta, aplicação das propostas e assinatura do instalador permanecem critérios para estabilidade.


## v0.9.37 — Nova Analyze
REA 7.0.0 via stdio MCP, lista fixa de inspeção .NET, fronteiras nativas declaradas e inventário. Arquivo escolhido e confirmado, resultados locais, explicação separada com evidência revisada e IA de programação. Sem execução de alvo ou ferramentas arbitrárias. Pacote REA opcional integrado ao completo, Node portátil e teste de integração real, limite de 990 MB do ZIP; não inclui Ollama nem backends externos. Compatibilidade e tamanho dependem da build. O processo REA de terceiros não é sandboxed.


## v0.9.38 — Universal e MCP Hub
Conector de provedores Chat Completions HTTPS ou loopback HTTP com perfis DPAPI, sem chave universal mágica; APIs próprias existentes permanecem. MCP local stdio com registro manual de executáveis confiáveis, descoberta, chamada explícita e evidência para IA após revisão; não é sandbox nem agente autônomo. Correção de compilação e validação de caminho da REA. Limite de download completo REA permanece 990 MB.
