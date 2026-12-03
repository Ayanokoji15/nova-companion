NOVA V2 — avatar padrão lavanda (candidata)
A distribuição passa a incluir o modelo aprovado pelo usuário, adaptado da base AvatarSample_B do VRoid Project / pixiv. O avatar possui rig humanoide, expressões e física de cabelo. Créditos e termos em avatar-pack/LICENSE.txt. VRMs importados continuam preservados; use Restaurar modelo padrão para voltar ao NOVA V2.

v0.9.29 — Navegação e retrato do avatar (candidata Windows)
Botão Voltar ao Nova Code fixo no topo do Companion, acima do avatar e fora da rolagem. Na IDE, Voltar ao Chat. Ctrl+1 e Ctrl+2 continuam funcionando.
Retrato 3D menor, iluminação mais suave e câmera adaptativa para cabeça/ombros ou corpo inteiro. O modelo VRM continua sendo o Nova de VTubeMe, não uma nova malha ou personagem. Preserva VRMs personalizados.
Corrige status de voz encerrada ao navegar sem uma conversa ativa.
Avatar, licença, renderizador e verificação de integridade continuam inclusos no ZIP.
Extraia todo o pacote e confira VERSAO.txt. Compilação e teste visual pendentes.


v0.9.30 — Nova Smart API (candidata Windows)
Conectar OpenRouter gera chave pelo OAuth oficial, após autorização. Nova reutiliza chaves salvas e pode importar variáveis de ambiente conhecidas com consentimento; não cria contas ou chaves de outros provedores. Detecta Ollama local instalado sem baixar modelos. Rota automática prioriza OpenRouter e mantém fallback local; opção para alternar a partir de um modelo gratuito escolhido. Rotas pagas e plano ChatGPT permanecem manuais, com suas confirmações. Cotas não são ilimitadas. Validação de build e testes reais pendentes.

Experiência inicial: abre no chat; navegação por tarefas; cartões Automático, ChatGPT e Local; detalhes técnicos recolhidos; exemplos e ajuda sem API. A autorização inicial continua necessária.


v0.9.31 — IA local assistida (candidata)
Configurações > Inteligência > Local: escolha Leve, Equilibrado ou Avançado; autorize instalação pelo WinGet e download. Progresso e cancelamento; configurações salvas. Pacote Standard continua sem modelos. Build manual com offline=true gera pacote separado com Ollama portátil e Qwen 1.5B, verificação SHA-256 e teste de inferência. Pacote offline precisa ser extraído integralmente e ativado pelo usuário. Não inclui voz offline. Compilação e testes pendentes.


v0.9.32 — Nova redesign: chat minimalista, menu recolhível, entrada multiline, botão parar, copiar última resposta e sugestões na tela inicial. Versão anterior preservada. Cancelamento impede publicação da resposta atrasada, mas chamadas de rede podem levar tempo até encerrar. Teste visual pendente.


v0.9.33 — pacote candidato: conversas separadas, histórico local DPAPI opcional, busca/renomear/excluir, anexos de texto/PDF/DOCX/PNG/JPEG com prévia e autorização, transporte cancelável, salvar todos no editor e revisão vinculada ao arquivo original. Imagens usam Groq Vision; PDFs sem texto não têm OCR. Instalador Standard Inno Setup sem assinatura; atualização verifica releases, não executa downloads. Compilação e uso real ainda pendentes.


v0.9.34 — Vibe coding e conversa por voz: modo Trabalhar no projeto seleciona até seis arquivos (24 mil caracteres), propõe mudanças estruturadas e revisa antes de aplicar nas abas. Salvar todos grava após confirmação. Criação de arquivo em pasta existente, sem exclusões. Voz contínua online ou Vosk português local, detecção RMS, transcrição cancelável, indicador ativo e retorno à escuta. Piper preferido em nova configuração quando instalado. Pacote COMPLETO solicitado automaticamente nesta branch. Não é conversa full-duplex; interrupção por palavra depende de fones e permissão. Testes manuais pendentes.


v0.9.35 — Claude para Nova Code: seletor de IA separado do chat, credencial Anthropic própria (DPAPI), consulta oficial de modelos, importação opcional de ANTHROPIC_API_KEY, confirmação por chamada paga, até 8192 tokens de saída para Claude no editor e resposta estruturada JSON para propostas de projeto. Não usa assinatura Claude como API e não acessa conta sem autorização. Corrigida verificação do layout legado Vosk na geração do pacote completo. Compilação e testes de inferência reais pendentes.


v0.9.36 — refinamento de Nova Code e voz: alterações pontuais com âncoras únicas, validação de conflitos, revisão automática, recuperação do pedido quando a resposta não é válida. Claude mantém API separada. Seletor explícito de voz local ou Whisper, opção Piper, indicador de microfone e interrupção com retorno à escuta. Teste automatizado de Piper/Vosk usando WAV sintetizado. Não é voz simultânea; precisão e latência reais dependem de hardware e modelos. Build e aceitação manual pendentes.


v0.9.37 — Nova Analyze: REA MCP local, três ferramentas estáticas autorizadas, evidência revisável, explicação com IA opcional. O pacote completo REA tem Node e REA 7.0.0 quando a build e teste MCP passam; ZIP limitado a 990 MB. Standard e completo comum continuam disponíveis. Modelos Ollama separados; pacote de vários GB não é recomendado para o limite de 1 GB. Não há execução automática de alvos, análise dinâmica ou garantia de sandbox do processo REA. Testes de UI pendentes.


v0.9.38 — Nova Universal: até 12 perfis de APIs compatíveis com Chat Completions, credenciais DPAPI, seleção no chat/editor, autorização por consulta e sem fallback pago. MCP Hub: até 20 configurações locais stdio, descoberta de ferramentas, parâmetros JSON, revisão e autorização por chamada, encerramento do subprocesso e explicação opcional de evidência. REA corrige Thickness e checagem de links. Servidores remotos HTTP/SSE, execução autônoma de ferramentas pela IA e APIs proprietárias não compatíveis não estão incluídos. Build e teste real pendentes.
