# NOVA — ChatGPT: estabilização de voz e Companion

Base central: 1947589 (v0.9.44). Mistral responsável por Nova Code, segurança e infraestrutura; ChatGPT responsável por voz, Companion, interface, provedores, visão e automação. Preservar contribuições do Claude. Sem bump de versão independente.

## Alterações
- Persistência do modo visual da conversa (retrato/VRM/esfera) com compatibilidade para preferências antigas. Retrato permanece durante preparação do VRM; falha volta ao retrato.
- Transcrição recebe mensagens quando são adicionadas ao chat, mesmo com tela de voz recolhida ou avatar flutuante; evita depender da contagem dos blocos. Inicialização única dos eventos.
- Seletores de áudio não exibem falsamente o primeiro dispositivo se não houver seleção real.
- Verificação de Vosk usa a resolução de DLLs da assembly, inclusive para pacote single-file; sem biblioteca, modo local não é oferecido como disponível. Interrupção por botão continua disponível.
- Retrato e avatar flutuante respeitam a preferência de animação do Windows.

## Testes de aceitação (pendentes de execução Windows)
1. Escolher cada modo visual, fechar/reabrir app, verificar preferência; VRM inválido retorna ao retrato.
2. Conversar, voltar ao chat, continuar falando, reabrir tela de voz, confirmar mensagens em ordem e sem duplicatas.
3. Testar com pacote Vosk completo, sem DLL e sem modelo; confirmar estado coerente e interrupção manual.
4. Desabilitar animações no Windows e conferir retrato estático.
5. Validar fluxo com fones, microfone mudo, troca de idioma, Piper/SAPI/Voxtral. Não alegar aprovação sem teste real.

Sem alteração na infraestrutura do Mistral e sem mudança de versão. CI da integração anterior aprovado; este lote ainda exige compilação.
