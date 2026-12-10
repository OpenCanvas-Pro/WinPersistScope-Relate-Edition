using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
namespace RelatePreview;
public sealed class ReadinessCards:StackPanel
{
    public ResponsiveColumnsPanel Cards{get;}=new(){MaximumColumns=2,MinimumColumnWidth=280,Gap=12};
    public ReadinessCards(ReadinessObservation observation,Action<DependencyReadiness,StackPanel>? addActions=null)
    {
        int ready=observation.Dependencies.Count(d=>d.State=="READY");
        bool action=observation.Dependencies.Any(d=>PolishVisuals.StatusKind(d.State)=="ACTION");string state=ready==observation.Dependencies.Length?"READY":action?"CHECK_FAILED":"UNKNOWN";
        var summary=new Grid();summary.ColumnDefinitions.Add(new(){Width=new GridLength(36)});summary.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});summary.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
        var icon=PolishVisuals.StatusIcon(state);icon.VerticalAlignment=VerticalAlignment.Center;summary.Children.Add(icon);
        var words=new StackPanel();words.Children.Add(PolishVisuals.Text(state=="READY"?"Environment ready":action?"Action required":"Verification pending",16,true));words.Children.Add(PolishVisuals.Text(state=="READY"?"All optional local AI runtime identities verified. Graph exploration has separate prerequisites.":action?"Review the dependency states below.":"Check the local environment to verify runtime identities.",13,false,"Muted"));Grid.SetColumn(words,1);summary.Children.Add(words);
        var count=PolishVisuals.Text($"{ready}/{observation.Dependencies.Length}",26,true);count.Margin=new Thickness(12,0,0,0);count.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(count,2);summary.Children.Add(count);
        var banner=new Border{Child=summary,CornerRadius=new CornerRadius(8),Padding=new Thickness(12),Margin=new Thickness(0,10,0,12)};banner.SetResourceReference(Border.BackgroundProperty,"Selected");Children.Add(banner);
        foreach(var d in observation.Dependencies)
        {
            var body=new StackPanel();var header=new Grid();header.ColumnDefinitions.Add(new(){Width=new GridLength(32)});header.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});header.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
            var component=PolishVisuals.ComponentIcon(d.Id);component.VerticalAlignment=VerticalAlignment.Center;header.Children.Add(component);
            var title=PolishVisuals.Text(d.Id=="python"?"Python — SMITH Runtime":d.Title,17,true);Grid.SetColumn(title,1);header.Children.Add(title);var status=PolishVisuals.StatusIcon(d.State);status.Margin=new Thickness(10,0,0,0);status.VerticalAlignment=VerticalAlignment.Center;Grid.SetColumn(status,2);header.Children.Add(status);body.Children.Add(header);
            string required=d.Id switch{"python"=>"3.13.0","ollama"=>"0.40.2","gemma"=>"gemma4:e4b-it-q4_K_M",_=>d.Required};body.Children.Add(PolishVisuals.Text("Required: "+required,13,false,"Muted"));
            string observed=d.Observed.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()??"Not observed";
            if(d.Id=="gemma")observed=d.State=="READY"?"Approved model name and digest verified":d.Observed;
            // Display observed runtime identity, never substitute the required version.
            body.Children.Add(PolishVisuals.Text(observed,13));
            var label=PolishVisuals.Text(d.State switch{"READY"=>"Ready","INSTALLED_NOT_RUNNING"=>"Installed · service stopped","NOT_INSTALLED"=>"Not installed","VERSION_INCOMPATIBLE"=>"Version incompatible","MODEL_NOT_AVAILABLE"=>"Model not available","MODEL_IDENTITY_MISMATCH"=>"Model identity mismatch","CHECK_FAILED"=>"Check failed","NOT_CHECKED"=>"Not checked",_=>"Not verified"},13,true);label.Foreground=PolishVisuals.StatusBrush(d.State);label.Margin=new Thickness(0,10,0,6);body.Children.Add(label);
            var technical=new StackPanel();technical.Children.Add(new SelectableText{Text="Required: "+d.Required+"\nObserved: "+d.Observed+"\n"+d.Explanation,TextWrapping=TextWrapping.Wrap});
            var identityDetails=new Expander{Header="Identity details",IsExpanded=false,Content=technical,Margin=new Thickness(0,3,0,6)};identityDetails.SetResourceReference(Control.ForegroundProperty,"Muted");if(d.Explanation.Length+d.Observed.Length>350)TechnicalDetails.Attach(identityDetails,technical);body.Children.Add(identityDetails);addActions?.Invoke(d,body);
            var card=new Border{Child=body,Padding=new Thickness(14),BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(8)};card.SetResourceReference(Border.BorderBrushProperty,"Line");card.SetResourceReference(Border.BackgroundProperty,"Sidebar");AutomationProperties.SetName(card,d.Title+": "+label.Text);Cards.Children.Add(card);
        }
        Children.Add(Cards);
        string checkedAt=observation.CheckedAt==DateTimeOffset.MinValue?"Not checked this session":"Last check: "+observation.CheckedAt.ToLocalTime().ToString("g");
        Children.Add(PolishVisuals.Text(checkedAt+" · Runtime readiness does not authorize investigations.",12,false,"Muted"));
    }
}
