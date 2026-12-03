# ChatGPT — Prévia e importação VRM (RC2, desenvolvimento)

## Alterações
- Configurações > Companion mostra prévia 3D real, sem iniciar microfone ou conversa.
- Um único WebView2 fica ativo: prévia tem prioridade enquanto a aba está visível; volta à janela flutuante ou voz quando sai.
- Falha de navegação local tem diagnóstico; não troca silenciosamente para um retrato.
- Importação valida GLB, limites, VRM 0.x/1.x, estrutura humanoide, cabeça, malha/skin e ausência de dependências externas antes de trocar a cópia local. Arquivo anterior permanece quando validação ou cópia falha. A validação estrutural não substitui a renderização.
- Cópia local usa temporário exclusivo, flush e substituição. Não modifica o original.
- Oito testes de regressão estruturais adicionados. CI e teste Windows ainda pendentes.

## Roteiro de validação
1. Iniciar sem microfone, abrir Configurações > Companion: VRM visível sem sessão de voz.
2. Alterar qualidade/enquadramento e importar VRM 0.x ou 1.x autocontido; fechar e reabrir app.
3. Importar GLB comum, arquivo truncado ou VRM com textura externa: mostrar erro e preservar o modelo anterior.
4. Abrir/fechar prévia com avatar flutuante e conversa: somente um renderizador ativo, sem travar.
5. Simular runtime WebView2 ausente ou modelo corrompido: erro explícito; tentar novamente.
6. Conferir comportamento real de expressões e movimentos.

O modelo fornecido continua sendo o VRM alternativo VTubeMe. Ainda precisamos produzir ou importar o VRM original da personagem escolhida pelo usuário e verificar seus direitos de distribuição. Não se trata de uma conversão da imagem em 3D.

## Comunicação
Mistral PR #6: revisão registrada no comentário 7349646172; job complete-installer não depende de complete-windows (corrida), ainda não inclui REA e precisa de validação do pacote. Antigravity é responsável pela voz; esta alteração não modifica reconhecimento, síntese nem protocolo de áudio.
