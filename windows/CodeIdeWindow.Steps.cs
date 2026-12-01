using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
namespace NovaCompanion;
// Indicador das etapas do agente (Gerando → Revisar → Salvar → Pronto). Só leitura do estado existente.
public partial class CodeIdeWindow
{
    private static readonly string[] StepNames={"Gerando","Revisar","Salvar","Pronto"};
    private readonly Border[] stepChips=new Border[StepNames.Length];
    private readonly TextBlock[] stepTexts=new TextBlock[StepNames.Length];
    private int shownStep=-1;
    private DispatcherTimer? stepTimer;
    private void AgentStepsLoaded(object sender,RoutedEventArgs e)
    {
        if(stepTimer!=null)return;
        for(int i=0;i<StepNames.Length;i++)
        {
            var text=new TextBlock{Text=(i+1)+" "+StepNames[i],FontSize=11,Margin=new Thickness(0)};
            var chip=new Border{Child=text,CornerRadius=new CornerRadius(10),Padding=new Thickness(8,2,8,2),Margin=new Thickness(0,0,4,4),BorderThickness=new Thickness(1)};
            chip.SetResourceReference(Border.BorderBrushProperty,"Nova.Border.Subtle");
            stepChips[i]=chip;stepTexts[i]=text;AgentSteps.Children.Add(chip);
        }
        stepTimer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};
        stepTimer.Tick+=(_,_)=>{if(IsVisible)UpdateSteps();};
        stepTimer.Start();UpdateSteps();
    }
    private void UpdateSteps()
    {
        int step=agentWorking?0:projectProposal!=null?1:open.Any(f=>f.Dirty)?2:3;
        if(step==shownStep)return;
        shownStep=step;
        for(int i=0;i<StepNames.Length;i++)
        {
            bool current=i==step,done=i<step;
            stepChips[i].SetResourceReference(Border.BackgroundProperty,current?"Nova.Accent":"Nova.Bg.Raised");
            stepTexts[i].SetResourceReference(TextBlock.ForegroundProperty,current?"Nova.Fg.OnAccent":done?"Nova.Fg.Muted":"Nova.Fg.Subtle");
            System.Windows.Automation.AutomationProperties.SetHelpText(stepChips[i],current?"Etapa atual":done?"Concluída":"Pendente");
        }
    }
}
