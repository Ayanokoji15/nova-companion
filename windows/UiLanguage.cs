using System.Windows;
using System.Windows.Controls;
namespace NovaCompanion;
public partial class MainWindow {
private int uiLanguage;
private bool uiReady;
private readonly Dictionary<DependencyObject,string> originals=new();
private static readonly string[][] Labels = new string[][] {new string[] {"Conversas","Chats","대화","对话","Conversaciones","会話","Conversations","Unterhaltungen","Беседы","Conversazioni"},
new string[] {"Ações rápidas","Quick actions","빠른 작업","快捷操作","Acciones rápidas","クイック操作","Actions rapides","Schnellaktionen","Быстрые действия","Azioni rapide"},
new string[] {"Configurações","Settings","설정","设置","Configuración","設定","Paramètres","Einstellungen","Настройки","Impostazioni"},
new string[] {"Ajuda","Help","도움말","帮助","Ayuda","ヘルプ","Aide","Hilfe","Помощь","Aiuto"},
new string[] {"Nova conversa","New chat","새 대화","新对话","Nueva conversación","新しい会話","Nouvelle conversation","Neuer Chat","Новый чат","Nuova chat"},
new string[] {"Sua assistente pessoal, online ou offline.","Your personal assistant, online or offline.","온라인과 오프라인에서 함께하는 개인 비서.","在线或离线的个人助手。","Tu asistente personal, en línea o sin conexión.","オンラインでもオフラインでも使えるアシスタント。","Votre assistante personnelle, en ligne ou hors ligne.","Deine persönliche Assistentin, online oder offline.","Ваш личный помощник, онлайн или офлайн.","La tua assistente personale, online o offline."},
new string[] {"Hora atual","Current time","현재 시간","当前时间","Hora actual","現在時刻","Heure actuelle","Aktuelle Uhrzeit","Текущее время","Ora attuale"},
new string[] {"Calculadora","Calculator","계산기","计算器","Calculadora","電卓","Calculatrice","Rechner","Калькулятор","Calcolatrice"},
new string[] {"Traduzir texto","Translate text","텍스트 번역","翻译文本","Traducir texto","テキスト翻訳","Traduire le texte","Text übersetzen","Перевести текст","Traduci testo"},
new string[] {"Encerrar voz","End voice","음성 대화 종료","结束语音","Finalizar voz","音声終了","Terminer la voix","Sprachmodus beenden","Завершить голос","Termina voce"},
new string[] {"Microfone","Microphone","마이크","麦克风","Micrófono","マイク","Microphone","Mikrofon","Микрофон","Microfono"},
new string[] {"Enviar","Send","보내기","发送","Enviar","送信","Envoyer","Senden","Отправить","Invia"},
new string[] {"← Voltar ao Nova Code","← Back to Nova Code","← Nova Code로 돌아가기","← 返回 Nova Code","← Volver a Nova Code","← Nova Code に戻る","← Retour à Nova Code","← Zurück zu Nova Code","← Назад в Nova Code","← Torna a Nova Code"},
new string[] {"Voltar à conversa","Back to chat","대화로 돌아가기","返回对话","Volver al chat","会話に戻る","Retour au chat","Zurück zum Chat","Вернуться к чату","Torna alla chat"},
new string[] {"Personalize a Nova do seu jeito.","Make Nova your own.","Nova를 원하는 대로 설정하세요.","按你的喜好设置 Nova。","Personaliza Nova a tu gusto.","Novaを自分好みに設定。","Personnalisez Nova.","Passe Nova an deine Wünsche an.","Настройте Nova под себя.","Personalizza Nova."},
new string[] {"Geral","General","일반","常规","General","一般","Général","Allgemein","Общие","Generale"},
new string[] {"Personalidade e idioma","Personality and language","성격 및 언어","性格和语言","Personalidad e idioma","性格と言語","Personnalité et langue","Persönlichkeit und Sprache","Характер и язык","Personalità e lingua"},
new string[] {"Personalidade","Personality","성격","性格","Personalidad","性格","Personnalité","Persönlichkeit","Характер","Personalità"},
new string[] {"Amigável","Friendly","친근함","友好","Amigable","親しみやすい","Amicale","Freundlich","Дружелюбная","Amichevole"},
new string[] {"Profissional","Professional","전문적","专业","Profesional","プロフェッショナル","Professionnelle","Professionell","Профессиональная","Professionale"},
new string[] {"Descontraída","Casual","편안함","轻松","Relajada","カジュアル","Décontractée","Locker","Непринуждённая","Informale"},
new string[] {"Idioma da conversa e voz","Chat and voice language","대화 및 음성 언어","对话和语音语言","Idioma de conversación y voz","会話と音声の言語","Langue du chat et de la voix","Chat- und Sprachsprache","Язык чата и голоса","Lingua di chat e voce"},
new string[] {"Idioma da interface","Interface language","인터페이스 언어","界面语言","Idioma de la interfaz","表示言語","Langue de l’interface","Oberflächensprache","Язык интерфейса","Lingua dell’interfaccia"},
new string[] {"Automático","Automatic","자동","自动","Automático","自動","Automatique","Automatisch","Автоматически","Automatico"},
new string[] {"Manter janela sempre visível","Keep window on top","항상 위에 표시","窗口始终置顶","Mantener ventana visible","常に最前面","Toujours au premier plan","Immer im Vordergrund","Поверх всех окон","Sempre in primo piano"},
new string[] {"Inteligência","Intelligence","지능","智能","Inteligencia","知能","Intelligence","Intelligenz","Интеллект","Intelligenza"},
new string[] {"Inteligência artificial","Artificial intelligence","인공지능","人工智能","Inteligencia artificial","人工知能","Intelligence artificielle","Künstliche Intelligenz","Искусственный интеллект","Intelligenza artificiale"},
new string[] {"Permitir IA online","Allow online AI","온라인 AI 허용","允许在线 AI","Permitir IA en línea","オンラインAIを許可","Autoriser l’IA en ligne","Online-KI erlauben","Разрешить онлайн-ИИ","Consenti IA online"},
new string[] {"Nível de raciocínio","Reasoning level","추론 수준","推理级别","Nivel de razonamiento","推論レベル","Niveau de raisonnement","Denkstufe","Уровень рассуждения","Livello di ragionamento"},
new string[] {"Rápido","Fast","빠름","快速","Rápido","高速","Rapide","Schnell","Быстрый","Rapido"},
new string[] {"Equilibrado","Balanced","균형","均衡","Equilibrado","バランス","Équilibré","Ausgewogen","Сбалансированный","Bilanciato"},
new string[] {"Avançado","Advanced","고급","高级","Avanzado","高度","Avancé","Erweitert","Продвинутый","Avanzato"},
new string[] {"Chave pessoal Groq","Personal Groq key","개인 Groq 키","个人 Groq 密钥","Clave personal Groq","個人 Groq キー","Clé Groq personnelle","Persönlicher Groq-Schlüssel","Личный ключ Groq","Chiave Groq personale"},
new string[] {"Guardar chave","Save key","키 저장","保存密钥","Guardar clave","キーを保存","Enregistrer la clé","Schlüssel speichern","Сохранить ключ","Salva chiave"},
new string[] {"Esquecer chave","Forget key","키 삭제","删除密钥","Eliminar clave","キーを削除","Supprimer la clé","Schlüssel löschen","Удалить ключ","Elimina chiave"},
new string[] {"Testar conexão","Test connection","연결 테스트","测试连接","Probar conexión","接続テスト","Tester la connexion","Verbindung testen","Проверить соединение","Testa connessione"},
new string[] {"Voz","Voice","음성","语音","Voz","音声","Voix","Stimme","Голос","Voce"},
new string[] {"Voz e microfone","Voice and microphone","음성 및 마이크","语音和麦克风","Voz y micrófono","音声とマイク","Voix et microphone","Stimme und Mikrofon","Голос и микрофон","Voce e microfono"},
new string[] {"Reconhecimento multilíngue Whisper (online)","Multilingual Whisper recognition (online)","Whisper 다국어 음성 인식 (온라인)","Whisper 多语言识别（在线）","Reconocimiento Whisper multilingüe (en línea)","Whisper 多言語認識（オンライン）","Reconnaissance Whisper multilingue (en ligne)","Mehrsprachige Whisper-Erkennung (online)","Многоязычное распознавание Whisper (онлайн)","Riconoscimento Whisper multilingue (online)"},
new string[] {"Enviar transcrição automaticamente","Send transcription automatically","자동으로 전사문 보내기","自动发送转录","Enviar transcripción automáticamente","文字起こしを自動送信","Envoyer la transcription automatiquement","Transkription automatisch senden","Отправлять расшифровку автоматически","Invia trascrizione automaticamente"},
new string[] {"Conversa contínua (escuta após a resposta)","Continuous conversation (listen after reply)","연속 대화 (응답 후 듣기)","连续对话（回复后聆听）","Conversación continua (escuchar tras responder)","連続会話（応答後に聞く）","Conversation continue (écoute après réponse)","Fortlaufendes Gespräch (nach Antwort zuhören)","Непрерывный разговор (слушать после ответа)","Conversazione continua (ascolta dopo risposta)"},
new string[] {"Responder com voz","Speak replies","음성으로 답변","语音回复","Responder con voz","音声で回答","Répondre à voix haute","Antworten vorlesen","Озвучивать ответы","Rispondi a voce"},
new string[] {"Voz instalada","Installed voice","설치된 음성","已安装语音","Voz instalada","インストール済み音声","Voix installée","Installierte Stimme","Установленный голос","Voce installata"},
new string[] {"Velocidade","Speed","속도","速度","Velocidad","速度","Vitesse","Geschwindigkeit","Скорость","Velocità"},
new string[] {"Volume","Volume","볼륨","音量","Volumen","音量","Volume","Lautstärke","Громкость","Volume"},
new string[] {"Testar voz","Test voice","음성 테스트","测试语音","Probar voz","音声テスト","Tester la voix","Stimme testen","Проверить голос","Testa voce"},
new string[] {"Idiomas do Windows","Windows languages","Windows 언어","Windows 语言","Idiomas de Windows","Windowsの言語","Langues Windows","Windows-Sprachen","Языки Windows","Lingue Windows"},
new string[] {"Privacidade","Privacy","개인정보 보호","隐私","Privacidad","プライバシー","Confidentialité","Datenschutz","Конфиденциальность","Privacy"},
new string[] {"Memória e privacidade","Memory and privacy","기억 및 개인정보 보호","记忆和隐私","Memoria y privacidad","記憶とプライバシー","Mémoire et confidentialité","Speicher und Datenschutz","Память и конфиденциальность","Memoria e privacy"},
new string[] {"Salvar histórico local (sem criptografia)","Save local history (unencrypted)","로컬 기록 저장 (암호화 없음)","保存本地历史（未加密）","Guardar historial local (sin cifrar)","ローカル履歴を保存（暗号化なし）","Enregistrer l’historique local (non chiffré)","Lokalen Verlauf speichern (unverschlüsselt)","Сохранять историю локально (без шифрования)","Salva cronologia locale (non cifrata)"},
new string[] {"Apagar conversa e histórico","Delete chat and history","대화 및 기록 삭제","删除对话和历史","Eliminar conversación e historial","会話と履歴を削除","Supprimer le chat et l’historique","Chat und Verlauf löschen","Удалить чат и историю","Elimina chat e cronologia"},
new string[] {"Permitir abertura de aplicativos e pastas nesta sessão","Allow opening apps and folders this session","이 세션에서 앱 및 폴더 열기 허용","允许本次会话打开应用和文件夹","Permitir abrir aplicaciones y carpetas en esta sesión","このセッションでアプリとフォルダーを開くことを許可","Autoriser l’ouverture des applications et dossiers","Apps und Ordner in dieser Sitzung öffnen erlauben","Разрешить открывать приложения и папки в этой сессии","Consenti apertura di app e cartelle in questa sessione"},
new string[] {"Bloco de notas","Notepad","메모장","记事本","Bloc de notas","メモ帳","Bloc-notes","Editor","Блокнот","Blocco note"},
new string[] {"Documentos","Documents","문서","文档","Documentos","ドキュメント","Documents","Dokumente","Документы","Documenti"},
new string[] {"Downloads","Downloads","다운로드","下载","Descargas","ダウンロード","Téléchargements","Downloads","Загрузки","Download"},
new string[] {"Informações do computador","Computer information","컴퓨터 정보","电脑信息","Información del equipo","コンピューター情報","Informations système","Computerinformationen","Сведения о компьютере","Informazioni computer"},
new string[] {"Offline • pronta","Offline • ready","오프라인 • 준비됨","离线 • 就绪","Sin conexión • lista","オフライン • 準備完了","Hors ligne • prête","Offline • bereit","Офлайн • готова","Offline • pronta"},
new string[] {"v0.9.38  •  Modo gratuito","v0.9.38  •  Free mode","v0.9.38  •  무료 모드","v0.9.38  •  免费模式","v0.9.38  •  Modo gratuito","v0.9.38  •  無料モード","v0.9.38  •  Mode gratuit","v0.9.38  •  Kostenlos","v0.9.38  •  Бесплатный режим","v0.9.38  •  Modalità gratuita"}};
private static readonly string[][] AudioLabels = new string[][] {
new string[]{"Iniciar visão contínua","Start continuous vision","연속 화면 보기 시작","开始连续视觉","Iniciar visión continua","連続ビジョン開始","Démarrer la vision continue","Kontinuierliche Ansicht starten","Запустить непрерывный просмотр","Avvia visione continua"},
new string[]{"Parar visão","Stop vision","화면 보기 중지","停止视觉","Detener visión","ビジョン停止","Arrêter la vision","Ansicht stoppen","Остановить просмотр","Ferma visione"},
new string[]{"Iniciar conversa por voz","Start voice conversation","음성 대화 시작","开始语音对话","Iniciar conversación por voz","音声会話を開始","Démarrer la conversation vocale","Sprachgespräch starten","Начать голосовой разговор","Avvia conversazione vocale"},
new string[]{"Dispositivo de entrada","Input device","입력 장치","输入设备","Dispositivo de entrada","入力デバイス","Périphérique d’entrée","Eingabegerät","Устройство ввода","Dispositivo di ingresso"},
new string[]{"Atualizar dispositivos","Refresh devices","장치 새로 고침","刷新设备","Actualizar dispositivos","デバイス更新","Actualiser les appareils","Geräte aktualisieren","Обновить устройства","Aggiorna dispositivi"},
new string[]{"Testar microfone","Test microphone","마이크 테스트","测试麦克风","Probar micrófono","マイクテスト","Tester le microphone","Mikrofon testen","Проверить микрофон","Prova microfono"},
new string[]{"Parar teste","Stop test","테스트 중지","停止测试","Detener prueba","テスト停止","Arrêter le test","Test stoppen","Остановить тест","Interrompi test"},
new string[]{"Configurações de som","Sound settings","소리 설정","声音设置","Configuración de sonido","サウンド設定","Paramètres audio","Soundeinstellungen","Настройки звука","Impostazioni audio"},
new string[]{"Dispositivo padrão do Windows","Windows default device","Windows 기본 장치","Windows 默认设备","Dispositivo predeterminado de Windows","Windows の既定デバイス","Périphérique Windows par défaut","Windows-Standardgerät","Устройство Windows по умолчанию","Dispositivo Windows predefinito"}
};
private static readonly string[][] ExtraLabels={new string[]{"Histórico de conversas","Chat history","대화 기록","聊天记录","Historial de chats","チャット履歴","Historique des chats","Chatverlauf","История чатов","Cronologia chat"},
new string[]{"Pesquisar conversa...","Search chats...","대화 검색...","搜索聊天…","Buscar chats...","チャットを検索…","Rechercher…","Chats suchen…","Поиск чатов…","Cerca chat..."},
new string[]{"Renomear","Rename","이름 변경","重命名","Renombrar","名前を変更","Renommer","Umbenennen","Переименовать","Rinomina"},
new string[]{"Duplicar","Duplicate","복제","复制","Duplicar","複製","Dupliquer","Duplizieren","Дублировать","Duplica"},
new string[]{"Excluir","Delete","삭제","删除","Eliminar","削除","Supprimer","Löschen","Удалить","Elimina"},
new string[]{"+ Nova conversa","+ New chat","+ 새 대화","+ 新建聊天","+ Nuevo chat","+ 新しいチャット","+ Nouveau chat","+ Neuer Chat","+ Новый чат","+ Nuova chat"},
new string[]{"Conversar","Chat","대화하기","聊天","Conversar","チャット","Discuter","Chatten","Чат","Chat"},
new string[]{"Programar (Nova Code)","Code (Nova Code)","코딩 (Nova Code)","编程 (Nova Code)","Programar (Nova Code)","コード (Nova Code)","Coder (Nova Code)","Programmieren (Nova Code)","Код (Nova Code)","Programma (Nova Code)"},
new string[]{"Ver minha tela","View my screen","화면 보기","查看我的屏幕","Ver mi pantalla","画面を見る","Voir mon écran","Bildschirm ansehen","Посмотреть экран","Vedi schermo"},
new string[]{"Ações no computador","Computer actions","컴퓨터 작업","电脑操作","Acciones del equipo","PC 操作","Actions sur le PC","Computeraktionen","Действия на ПК","Azioni sul PC"},
new string[]{"Ferramentas avançadas","Advanced tools","고급 도구","高级工具","Herramientas avanzadas","高度なツール","Outils avancés","Erweiterte Werkzeuge","Расширенные инструменты","Strumenti avanzati"},
new string[]{"Como usar","How to use","사용 방법","使用方法","Cómo usar","使い方","Mode d’emploi","Anleitung","Как пользоваться","Guida"},
new string[]{"Parar atividades","Stop activities","작업 중지","停止活动","Detener actividades","活動を停止","Arrêter les activités","Aktivitäten stoppen","Остановить действия","Interrompi attività"},
new string[]{"Companion e atividade","Companion and activity","컴패니언 및 활동","伴侣与活动","Companion y actividad","コンパニオンと活動","Compagnon et activité","Companion und Aktivität","Компаньон и активность","Companion e attività"},
new string[]{"Como posso ajudar?","How can I help?","무엇을 도와드릴까요?","我能帮你什么？","¿Cómo puedo ayudarte?","何をお手伝いしましょうか？","Comment puis-je aider ?","Wie kann ich helfen?","Чем помочь?","Come posso aiutarti?"},
new string[]{"Pergunte qualquer coisa...","Ask anything...","무엇이든 질문하세요...","随便问点什么…","Pregunta lo que quieras...","何でも聞いてください…","Posez une question…","Frag mich etwas…","Спросите что угодно…","Chiedi qualsiasi cosa..."},
new string[]{"Enviar ↑","Send ↑","보내기 ↑","发送 ↑","Enviar ↑","送信 ↑","Envoyer ↑","Senden ↑","Отправить ↑","Invia ↑"},
new string[]{"Pesquisar","Search","검색","搜索","Buscar","検索","Rechercher","Suchen","Поиск","Cerca"},
new string[]{"+ Anexar","+ Attach","+ 첨부","+ 附件","+ Adjuntar","+ 添付","+ Joindre","+ Anhängen","+ Вложить","+ Allega"},
new string[]{"Configurar IA","Configure AI","AI 설정","配置 AI","Configurar IA","AI 設定","Configurer l’IA","KI konfigurieren","Настроить ИИ","Configura IA"},
new string[]{"Sobre e atualizações","About and updates","정보 및 업데이트","关于与更新","Acerca de y actualizaciones","情報と更新","À propos et mises à jour","Info und Updates","О программе и обновления","Info e aggiornamenti"},
new string[]{"Tema da interface","Interface theme","인터페이스 테마","界面主题","Tema de interfaz","インターフェーステーマ","Thème de l’interface","Oberflächenthema","Тема интерфейса","Tema interfaccia"},
new string[]{"Nome da assistente e de ativação","Assistant and wake name","어시스턴트 및 호출 이름","助手与唤醒名称","Nombre de asistente y activación","アシスタントと起動名","Nom et mot d’activation","Assistenten- und Aktivierungsname","Имя помощника и активации","Nome assistente e attivazione"},
new string[]{"Baixar atualização no site oficial","Download update on official site","공식 사이트에서 업데이트 다운로드","在官网下载更新","Descargar actualización en sitio oficial","公式サイトで更新をダウンロード","Télécharger la mise à jour officielle","Update auf offizieller Website","Скачать обновление на сайте","Scarica aggiornamento dal sito"},
new string[]{"Abrir pasta do projeto","Open project folder","프로젝트 폴더 열기","打开项目文件夹","Abrir carpeta del proyecto","プロジェクトフォルダーを開く","Ouvrir le dossier projet","Projektordner öffnen","Открыть папку проекта","Apri cartella progetto"},
new string[]{"Configurar modelos de IA","Configure AI models","AI 모델 설정","配置 AI 模型","Configurar modelos de IA","AI モデル設定","Configurer les modèles IA","KI-Modelle konfigurieren","Настроить модели ИИ","Configura modelli IA"},
new string[]{"Salvar","Save","저장","保存","Guardar","保存","Enregistrer","Speichern","Сохранить","Salva"},
new string[]{"Salvar todos","Save all","모두 저장","全部保存","Guardar todo","すべて保存","Tout enregistrer","Alles speichern","Сохранить всё","Salva tutto"},
new string[]{"Novo arquivo","New file","새 파일","新建文件","Nuevo archivo","新規ファイル","Nouveau fichier","Neue Datei","Новый файл","Nuovo file"},
new string[]{"Central Nova","Nova Center","Nova 센터","Nova 中心","Centro Nova","Nova センター","Centre Nova","Nova-Zentrale","Центр Nova","Centro Nova"},
new string[]{"Controle a assistente, os modelos, o áudio e a privacidade.","Manage your assistant, models, audio and privacy.","어시스턴트, 모델, 오디오 및 개인정보를 관리합니다.","管理助手、模型、音频和隐私。","Controla el asistente, los modelos, el audio y la privacidad.","アシスタント、モデル、音声、プライバシーを管理します。","Gérez l’assistant, les modèles, l’audio et la confidentialité.","Assistent, Modelle, Audio und Datenschutz verwalten.","Управляйте помощником, моделями, звуком и приватностью.","Gestisci assistente, modelli, audio e privacy."}};
private static readonly string[][] VoiceStageLabels=new string[][]{
new string[]{"Atividade e privacidade","Activity and privacy","활동 및 개인정보 보호","活动与隐私","Actividad y privacidad","アクティビティとプライバシー","Activité et confidentialité","Aktivität und Datenschutz","Активность и конфиденциальность","Attività e privacy"},
new string[]{"Conversa por voz","Voice conversation","음성 대화","语音对话","Conversación por voz","音声会話","Conversation vocale","Sprachgespräch","Голосовой разговор","Conversazione vocale"},
new string[]{"← Voltar ao chat","← Back to chat","← 채팅으로","← 返回聊天","← Volver al chat","← チャットに戻る","← Retour au chat","← Zurück zum Chat","← Назад в чат","← Torna alla chat"},
new string[]{"Avatar flutuante","Floating avatar","플로팅 아바타","悬浮头像","Avatar flotante","フローティングアバター","Avatar flottant","Schwebender Avatar","Плавающий аватар","Avatar flottante"},
new string[]{"Visual: retrato","Visual: portrait","화면: 초상화","外观：肖像","Visual: retrato","表示：ポートレート","Visuel : portrait","Ansicht: Porträt","Вид: портрет","Visuale: ritratto"},
new string[]{"Visual: VRM","Visual: VRM","화면: VRM","外观：VRM","Visual: VRM","表示：VRM","Visuel : VRM","Ansicht: VRM","Вид: VRM","Visuale: VRM"},
new string[]{"Visual: esfera","Visual: orb","화면: 구체","外观：球体","Visual: esfera","表示：球体","Visuel : sphère","Ansicht: Kugel","Вид: сфера","Visuale: sfera"},
new string[]{"Retrato 2D • NOVA","2D portrait • NOVA","2D 초상화 • NOVA","2D 肖像 • NOVA","Retrato 2D • NOVA","2Dポートレート • NOVA","Portrait 2D • NOVA","2D-Porträt • NOVA","2D-портрет • NOVA","Ritratto 2D • NOVA"},
new string[]{"Modelo VRM • alternativo","VRM model • alternative","VRM 모델 • 대체","VRM 模型 • 备用","Modelo VRM • alternativo","VRMモデル • 代替","Modèle VRM • alternatif","VRM-Modell • alternativ","Модель VRM • альтернатива","Modello VRM • alternativo"},
new string[]{"VRM indisponível ou flutuante • retrato 2D","VRM unavailable or floating • 2D portrait","VRM 사용 불가 또는 플로팅 • 2D 초상화","VRM 不可用或悬浮 • 2D 肖像","VRM no disponible o flotante • retrato 2D","VRM利用不可またはフローティング • 2Dポートレート","VRM indisponible ou flottant • portrait 2D","VRM nicht verfügbar oder schwebend • 2D-Porträt","VRM недоступен или плавает • 2D-портрет","VRM non disponibile o flottante • ritratto 2D"},
new string[]{"Esfera","Orb","구체","球体","Esfera","球体","Sphère","Kugel","Сфера","Sfera"},
new string[]{"Silenciar microfone","Mute microphone","마이크 음소거","静音麦克风","Silenciar micrófono","マイクをミュート","Couper le micro","Mikrofon stummschalten","Выключить микрофон","Disattiva microfono"},
new string[]{"Ativar microfone","Unmute microphone","마이크 음소거 해제","启用麦克风","Activar micrófono","マイクをオン","Activer le micro","Mikrofon aktivieren","Включить микрофон","Attiva microfono"},
new string[]{"Interromper","Interrupt","중단","打断","Interrumpir","中断","Interrompre","Unterbrechen","Прервать","Interrompi"},
new string[]{"Encerrar conversa","End conversation","대화 종료","结束对话","Finalizar conversación","会話を終了","Terminer la conversation","Gespräch beenden","Завершить разговор","Termina conversazione"},
new string[]{"Áudio e voz","Audio and voice","오디오 및 음성","音频与语音","Audio y voz","音声とオーディオ","Audio et voix","Audio und Stimme","Аудио и голос","Audio e voce"},
new string[]{"Saída de áudio","Audio output","오디오 출력","音频输出","Salida de audio","音声出力","Sortie audio","Audioausgabe","Аудиовыход","Uscita audio"},
new string[]{"Idioma","Language","언어","语言","Idioma","言語","Langue","Sprache","Язык","Lingua"},
new string[]{"Preparando reconhecimento...","Preparing recognition...","인식 준비 중...","正在准备识别…","Preparando reconocimiento...","認識を準備中…","Préparation de la reconnaissance…","Erkennung wird vorbereitet…","Подготовка распознавания…","Preparazione riconoscimento…"},
new string[]{"Aguarde um instante.","Please wait.","잠시 기다려 주세요.","请稍候。","Espera un momento.","少々お待ちください。","Veuillez patienter.","Bitte kurz warten.","Подождите немного.","Attendi un momento."},
new string[]{"está falando","is speaking","말하는 중","正在说话","está hablando","が話しています","parle","spricht","говорит","sta parlando"},
new string[]{"está pensando","is thinking","생각하는 중","正在思考","está pensando","が考えています","réfléchit","denkt nach","думает","sta pensando"},
new string[]{"está ouvindo","is listening","듣는 중","正在聆听","está escuchando","が聞いています","écoute","hört zu","слушает","sta ascoltando"},
new string[]{"Microfone silenciado","Microphone muted","마이크 음소거됨","麦克风已静音","Micrófono silenciado","マイクはミュート中","Micro coupé","Mikrofon stumm","Микрофон выключен","Microfono disattivato"},
new string[]{"Ative o microfone para continuar.","Unmute the microphone to continue.","계속하려면 마이크를 켜세요.","启用麦克风以继续。","Activa el micrófono para continuar.","続けるにはマイクをオンにしてください。","Activez le micro pour continuer.","Aktiviere das Mikrofon, um fortzufahren.","Включите микрофон, чтобы продолжить.","Attiva il microfono per continuare."},
new string[]{"Fale naturalmente.","Speak naturally.","자연스럽게 말하세요.","自然地说话。","Habla con naturalidad.","自然に話してください。","Parlez naturellement.","Sprich ganz natürlich.","Говорите естественно.","Parla naturalmente."},
new string[]{"Preparando próximo turno","Preparing next turn","다음 대화 준비 중","准备下一轮","Preparando siguiente turno","次のターンを準備中","Préparation du tour suivant","Nächste Runde wird vorbereitet","Подготовка следующего хода","Preparazione prossimo turno"},
new string[]{"Toque em Interromper para falar agora.","Press Interrupt to speak now.","지금 말하려면 중단을 누르세요.","按打断即可说话。","Pulsa Interrumpir para hablar ahora.","今話すには中断を押してください。","Appuyez sur Interrompre pour parler.","Drücke Unterbrechen, um jetzt zu sprechen.","Нажмите «Прервать», чтобы говорить.","Premi Interrompi per parlare."},
new string[]{"Trocar o idioma encerra a conversa atual para reconfigurar o reconhecimento.","Changing the language ends the current conversation to reconfigure recognition.","언어를 바꾸면 인식을 다시 설정하기 위해 현재 대화가 종료됩니다.","更改语言将结束当前对话以重新配置识别。","Cambiar el idioma termina la conversación actual para reconfigurar el reconocimiento.","言語を変更すると認識の再設定のため現在の会話が終了します。","Changer la langue termine la conversation actuelle pour reconfigurer la reconnaissance.","Ein Sprachwechsel beendet das Gespräch, um die Erkennung neu einzurichten.","Смена языка завершит текущий разговор для перенастройки распознавания.","Cambiare lingua termina la conversazione per riconfigurare il riconoscimento."}
};
private string T(string value){var row=VoiceStageLabels.Concat(ExtraLabels).Concat(Labels).Concat(AudioLabels).FirstOrDefault(r=>r[0]==value);return row==null?value:row[Math.Clamp(uiLanguage,0,9)];}
private void ConversationLanguageChanged(object sender,SelectionChangedEventArgs e){if(!uiReady||closed)return;if(conversation||localFreeTalk||localLoading||listening||localWakeCapture!=null)EndConversation(this,new RoutedEventArgs());else StopVoiceEngine();SavePreferences();UpdateLanguageVoiceStatus();}
private void UpdateLanguageVoiceStatus(){if(LanguageVoiceStatus==null)return;try{var language=System.Globalization.CultureInfo.GetCultureInfo(SpeechLanguage);bool installed=speech?.GetInstalledVoices().Any(v=>v.Enabled&&v.VoiceInfo.Culture.TwoLetterISOLanguageName==language.TwoLetterISOLanguageName)==true;LanguageVoiceStatus.Text=language.NativeName+" • "+(installed?"voz Windows disponível":"voz Windows não instalada")+(language.TwoLetterISOLanguageName=="pt"?" • Piper/Vosk em português":" • Piper/Vosk incluídos apenas em português; Voxtral/Whisper são opções online.");}catch{LanguageVoiceStatus.Text="Confira o idioma e os motores instalados.";}}
private void InterfaceChanged(object sender,SelectionChangedEventArgs e){if(!uiReady)return;uiLanguage=Math.Clamp(UiLanguage.SelectedIndex,0,9);if(LanguageChoice!=null&&!VoiceStageActive&&!listening&&!localLoading&&localWakeCapture==null&&!awaitingSpeech&&!busy)LanguageChoice.SelectedIndex=NovaInteractionRules.ConversationIndex(uiLanguage);SaveUiLanguage();SavePreferences();ApplyInterface(this);}
private void ApplyInterface(DependencyObject node){
if(node is CodeIdeWindow code){code.LocalizeCode(T);return;}
if(node is VoiceStage stage){stage.Localize(T);return;}
if(node is TextBlock t && t!=VoiceSessionHeading && t!=VoiceSessionStatus && t!=UpdateStatus && t!=AttachmentLabel && t!=OfflineStatus && t!=SmartEasyStatus && t!=SmartApiStatus && t!=ChatConnectionSummary && t!=EasyPlanState && t!=RouterConnectionState && t!=ChatGptAccountStatus && t!=HistoryState && t!=LanguageVoiceStatus && t!=CurrentChatTitle && t!=Status && t!=AudioInfo && t!=VisionState && t!=VisionResult && t!=AppContextLabel && t!=AppContextSide && t!=ChangeLabel && t!=EventLog && t!=ProactiveStatus && t!=ProactiveLast && t!=VisualMemoryStatus && t!=VisualMemoryLog && t!=VisionBudgetLabel && t!=LocalWakeStatus && t!=VoicePackStatus && t!=VoiceLatency && t!=VoiceInterruptStatus && t!=JarvisState && t!=JarvisFolder && t!=JarvisResult && t!=JarvisLog && t!=JarvisStartupStatus && t!=CompanionFacts && t!=CompanionMemoryStatus && t!=Avatar3DStatus){if(!System.Windows.Data.BindingOperations.IsDataBound(t,TextBlock.TextProperty)){if(!originals.ContainsKey(node))originals[node]=t.Text;t.Text=T(originals[node]);}}
else if(node is HeaderedContentControl tab && tab.Header is string header){if(!originals.ContainsKey(node))originals[node]=header;tab.Header=T(originals[node]);}
else if(node is ContentControl c && c.Content is string value && c!=VoiceSessionButton && c!=OfflineSetupButton && c!=SmartStartButton && c!=EasyPlanButton && c!=EasyRouterButton && c!=AdvancedRouterConnect && c!=AdvancedPlanConnect && c!=ChatModeButton && c!=Mic && c!=MicTestButton && c!=LocalWakeButton){if(!originals.ContainsKey(node))originals[node]=value;c.Content=T(originals[node]);}
foreach(var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())ApplyInterface(child);
}
private void LoadUiLanguage(){try{var file=System.IO.Path.Combine(System.IO.Path.GetDirectoryName(PreferencesPath)!,"ui-language.txt");if(System.IO.File.Exists(file)&&int.TryParse(System.IO.File.ReadAllText(file),out var n))uiLanguage=Math.Clamp(n,0,9);}catch{}UiLanguage.SelectedIndex=uiLanguage;uiReady=true;ApplyInterface(this);UpdateLanguageVoiceStatus();Status.Text=T("Offline • pronta");}
private void SaveUiLanguage(){try{var dir=System.IO.Path.GetDirectoryName(PreferencesPath)!;System.IO.Directory.CreateDirectory(dir);NovaPreferenceFile.WriteAllText(System.IO.Path.Combine(dir,"ui-language.txt"),uiLanguage.ToString());}catch{}}
}