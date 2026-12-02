# NOVA 0.9.44 — alterações ChatGPT

- Retrato 2D aprovado (JPEG 224 × 224, cópia compacta), incluído como recurso local; o modelo VRM da VTubeMe continua alternativo e não representa a mesma personagem. Não há rig/lip sync 3D do retrato. Verificar direitos de distribuição antes da release pública.
- Tela de voz com retrato, VRM, esfera, janela flutuante, retorno à conversa; mantém controles de áudio e privacidade.
- Intenção de notícias de hoje, testes de regressão, apresentação básica de Markdown no chat, versão 0.9.44.
- Segurança: nenhuma auditoria foi desativada. Vite atualizado de 5.4.21 para 6.4.6 (GHSA-p4f5-76q4-ffq7); auditoria integral preservada. O npm audit precisa ser executado novamente para confirmar o resultado.
- Labels da tela de voz em dez idiomas, aviso antes de encerrar a sessão ao trocar idioma, navegação de tarefas e abertura de site com confirmação; versão exibida atualizada.
- Não foi executada compilação Windows nem teste do VRM/voz nesta sessão. A versão é candidata, não release estável.

## Aceitação

1. Abrir conversa por voz: retrato aparece, estados de ouvindo/pensando/falando e transcrição funcionam.
2. Alternar visual para VRM, esfera e retrato; VRM ausente retorna ao retrato sem travar. Abrir avatar flutuante, voltar à conversa e encerrar.
3. Testar Piper, SAPI, Vosk e Voxtral conforme chaves e permissões. Confirmar ausência de rótulos duplicados na fala.
4. Testar notícia de hoje e notícia de War Thunder, sem inventar fontes. Testar negação.
5. Rodar todos os testes existentes, npm audit e build Windows; só distribuir após validação.

## Integração das branches
Vite 7.3.8 substitui a tentativa anterior 6.4.6; auditoria completa mantida. Vosk nativo, SDK 10, Actions, diagnóstico e animações VRM integrados. CI conjunto pendente.
