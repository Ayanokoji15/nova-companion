# NOVA Companion 1.0.0 — candidata RC2

## Estado
- 1.0.0-rc.2: candidata de estabilização, Windows e Android alinhados (Android versionCode 11).
- Integração: ChatGPT (voz, Companion, experiência, regressões e integração) + Mistral (Nova Code, infraestrutura, segurança). Preservadas contribuições anteriores do Claude.
- Base: central 2897d5c + Mistral fdf1a06; conflitos resolvidos preservando gravação atômica de preferências e entrada de voz isolada. Otimização do diagnóstico de delimitadores por revisão de texto.
- Não é uma release pública. Sem tag estável, assinatura ou alegação de aprovação de antivírus.

## Critérios de aprovação V1.0
- [ ] CI central do commit candidato: Windows, avatar-pack, voice-pack, complete-windows, complete-rea, Android; nenhum job obrigatório falho.
- [ ] Testes de regras e regressões, npm audit integral e NuGet audit transitivo aprovados.
- [ ] Instalação nova/atualização/desinstalação Windows; pacote leve e completo; dependências e modelo de voz local; Android build de teste. Validar offline separadamente.
- [ ] Voz: microfone selecionado, Vosk/Piper, interrupção, silenciamento, eco, idiomas, cancelamento, rascunhos e anexos preservados.
- [ ] Chat e provedores: conexão, cotas, fallback explícito, pesquisa com fontes, memória, privacidade e exclusão.
- [ ] Avatar: retrato/VRM/esfera, flutuante, retorno ao chat, falha WebView2, persistência.
- [ ] Nova Code: abrir/editar/salvar/restaurar, atalhos, prévia, revisão de mudanças, comandos com confirmação, MCP/REA.
- [ ] Vision/automação: autorização de tela e ações, troca de foco, parada de emergência, arquivos e pastas.
- [ ] Conferir hashes dos pacotes, registro de commit/run, Defender/VirusTotal reais e licença dos recursos redistribuídos.
- [ ] Assinatura digital Windows e assinatura Android de produção (credenciais e autorização do responsável; APK debug não é distribuição final).
- [ ] Manual, requisitos, privacidade, changelog, roteiro TCC e aprovação humana para publicação.

## Promoção
Somente após aprovação: atualizar versão Windows/Android/instalador e textos para 1.0.0, aumentar versionCode Android, executar nova compilação da central, validar os artefatos exatos, assinar e distribuir no site oficial. Não utilizar a mesma versão para binários diferentes. Não desativar verificações para obter CI verde.

## Regressões introduzidas neste ciclo
O avatar VRM alternativo inicia por padrão na RC2; o modelo 3D da personagem do retrato ainda não existe neste pacote. Confirmar carregamento, migração das preferências, erro explícito, recuperação e janela flutuante.
O teste de balanceamento de delimitadores é heurístico, não um parser. A gramática Vosk de interrupção depende do modelo e exige teste físico. O ditado nativo Windows só utiliza o dispositivo padrão; demais motores permitem escolha.
