using System.Windows;
using System.Windows.Controls;
namespace NovaCompanion;
public partial class MainWindow {
    private Window ModuleWindow(string title,double width=740,double height=620){
        var w=new Window{Owner=this,Title=title,Width=Math.Min(width,SystemParameters.WorkArea.Width-40),Height=Math.Min(height,SystemParameters.WorkArea.Height-40),MinWidth=480,MinHeight=340,WindowStartupLocation=WindowStartupLocation.CenterOwner};
        w.SetResourceReference(Window.BackgroundProperty,"Nova.Bg.App");w.SetResourceReference(Window.ForegroundProperty,"Nova.Fg.Primary");return w;
    }
    private static TextBlock ModuleNote(string text)=>new(){Text=text,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,8)};
    private static Button ModuleButton(Panel panel,string title,Action click){
        var b=new Button{Content=title,HorizontalContentAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,4,0,4)};b.Click+=(_,_)=>click();panel.Children.Add(b);return b;
    }
    private static StackPanel ModulePanel(Window w,string title,string subtitle){
        var panel=new StackPanel{Margin=new Thickness(20)};
        panel.Children.Add(new TextBlock{Text=title,FontSize=26,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,4)});
        panel.Children.Add(ModuleNote(subtitle));w.Content=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};return panel;
    }
    private void OpenNovaCenter(object sender,RoutedEventArgs e){
        if(busy||listening||conversation||localFreeTalk||localLoading)return;
        var w=ModuleWindow("Nova • central de recursos",800,710);var p=ModulePanel(w,"Central Nova","Escolha o que deseja fazer. Os recursos avançados continuam opcionais.");
        void Entry(string label,string description,Action action){var box=new StackPanel{Margin=new Thickness(0,4,0,4)};ModuleButton(box,label,()=>{w.Close();action();});box.Children.Add(ModuleNote(description));p.Children.Add(box);}
        Entry("Preparar apresentação • TCC","Confira os recursos disponíveis e abra um projeto demonstrativo local.",OpenTccCenter);
        Entry("Inteligência e conexão","Escolher IA, conectar conta, verificar conexão ou configurar modo local.",()=>OpenSmartApi(this,new RoutedEventArgs()));
        Entry("Nova Memory • minhas lembranças","Pesquisar, editar e remover lembranças explicitamente autorizadas.",OpenMemoryCenter);
        Entry("Nova Swarm • colaboração","Duas IAs diferentes analisam, revisam e produzem uma resposta conjunta.",OpenSwarm);
        Entry("Nova Study • estudar","Preparar explicações, simulados, revisões e planos de estudo.",()=>OpenPromptCenter(false));
        Entry("Nova Deep Research • pesquisa","Consultar até três buscas independentes com fontes públicas.",OpenResearchCenter);
        Entry("Nova Rotinas • lembretes","Criar lembretes locais para quando a Nova estiver aberta.",OpenRoutineCenter);
        Entry("Nova Gaming • orientação","Ajuda por texto ou análise da tela autorizada; sem jogar automaticamente.",()=>OpenPromptCenter(true));
        Entry("Nova Code • programar","Editor, arquivos, agente e revisão de alterações.",()=>LaunchCodeIde(this,new RoutedEventArgs()));
        Entry("Nova Guardian • privacidade","Ver permissões e interromper atividades.",OpenGuardian);
        w.ShowDialog();
    }
    private void OpenPromptCenter(bool gaming){
        var w=ModuleWindow(gaming?"Nova Gaming":"Nova Study",650,550);
        var p=ModulePanel(w,gaming?"Nova Gaming":"Nova Study",gaming?"Peça explicações ou estratégias. Não controla o jogo, não fornece leitura de memória nem contorna anti-cheat.":"Escolha uma atividade e descreva o conteúdo. A pergunta será preparada no chat para você revisar.");
        var modes=new[]{gaming?"Explicar uma mecânica":"Explicar um assunto",gaming?"Melhorar estratégia":"Criar um simulado",gaming?"Analisar uma decisão":"Revisar e corrigir respostas",gaming?"Explicar configurações":"Criar um plano de estudo"};
        var mode=new ComboBox{ItemsSource=modes,SelectedIndex=0};p.Children.Add(mode);p.Children.Add(ModuleNote(gaming?"Jogo e contexto":"Matéria, nível e conteúdo"));
        var input=new TextBox{AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=120,MaxLength=5000,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};p.Children.Add(input);
        ModuleButton(p,"Preparar no chat",()=>{if(string.IsNullOrWhiteSpace(input.Text)||!CanSwitchChat())return;var task=(string)mode.SelectedItem;w.Close();ShowChat(this,new RoutedEventArgs());Input.Text=task+" — "+input.Text.Trim()+(gaming?"\nExplique de forma educativa, sem afirmar que vê meu jogo.":"\nAdapte ao meu nível e explique passo a passo. Se for simulado, separe o gabarito.");Input.Focus();});
        if(gaming)ModuleButton(p,"Abrir Nova Vision",()=>{w.Close();ShowVision(this,new RoutedEventArgs());});
        w.ShowDialog();
    }
    private void OpenGuardian(){
        var w=ModuleWindow("Nova Guardian",680,570);
        var p=ModulePanel(w,"Privacidade e atividades","Status local das permissões. Ativado não significa que uma captura ou consulta foi enviada.");
        string StatusLine(bool value,string name)=> (value?"● Ativado — ":"○ Desativado — ")+name;
        p.Children.Add(ModuleNote(string.Join("\n",new[]{
            StatusLine(Online.IsChecked==true,"IA online"),
            StatusLine(WebSearch.IsChecked==true,"pesquisa externa"),
            StatusLine(Memory.IsChecked==true,"salvar histórico"),
            StatusLine(CompanionMemoryEnabled.IsChecked==true,"usar lembranças"),
            StatusLine(liveVision,"visão contínua"),
            StatusLine(chatVisionAllowed,"envio de tela por pergunta"),
            StatusLine(JarvisAllowed,"automação local"),
            StatusLine(conversation||localFreeTalk||listening,"sessão de microfone"),
            "Chamadas pagas nesta sessão: "+paidAttempts+" / "+PaidLimit,
            "Chamadas Voxtral: "+voxtralCalls+" / "+VoxtralRules.MaxCalls
        })));
        ModuleButton(p,"Configurações de privacidade",()=>{w.Close();ShowSettings(this,new RoutedEventArgs());SettingsTabs.SelectedItem=PrivacyTab;});
        ModuleButton(p,"Gerenciar lembranças",()=>{w.Close();OpenMemoryCenter();});
        ModuleButton(p,"Parar atividades e revogar automação",()=>{w.Close();EmergencyStop(this,new RoutedEventArgs());});
        w.ShowDialog();
    }
}
