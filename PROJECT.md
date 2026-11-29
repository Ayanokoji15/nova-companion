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
