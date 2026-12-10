using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace RelatePreview;
public partial class MainWindow
{
    bool d002Initialized;
    void InitializeD002Presentation()
    {
        d002Initialized=true;
        var raw=new StackPanel();RawReceiptExpander.Content=null;raw.Children.Add(EvidenceText);RawReceiptExpander.Content=raw;TechnicalDetails.Attach(RawReceiptExpander,raw);
        RefreshD002Presentation();
    }
    internal static string AiObservationLabel(bool checking,bool observed,bool ready,bool preflightChecking,bool preflightReady,bool uncertain,bool preparing,string residency,DateTimeOffset? at)
    {
        if(checking||preflightChecking)return "Verifying environment";
        if(uncertain)return "Local AI unavailable · completion uncertain";
        if(preparing)return "Preparing local AI";
        if(!observed)return "Not checked";
        if(!ready||!preflightReady)return "Verification failed · see Settings";
        if(residency=="Model loaded"&&at.HasValue)return "Model loaded at last observation";
        if(residency=="Model not loaded")return "Verified — model not loaded";
        return "Identity verified · residency not verified";
    }
    void RefreshD002Presentation()
    {
        if(!d002Initialized||integrationPaths is null)return;
        bool active=datasetCoordinator?.Current is not null&&graph.ValueKind==JsonValueKind.Object;
        bool observed=environmentObservation?.CheckedAt>DateTimeOffset.MinValue;
        AiState.FontSize=14;
        AiState.Text=AiObservationLabel(checkingEnvironment,observed,environmentObservation?.Ready==true,modelPreflightChecking,modelPreflightReady,localAi.CompletionUncertain,localAi.IsBusy,localAi.State,localAi.ObservedAt);
        var ollama=environmentObservation?.Dependencies.FirstOrDefault(d=>d.Id=="ollama");
        AiRuntimeIdentity.Text=ollama?.State=="READY"?"Observed Ollama: "+ollama.Observed:"Ollama identity not verified this session";
        DatasetState.Text=active?bundledDatasets!.Datasets.Single(d=>d.Id==datasetCoordinator!.Current!.DatasetId).Name:"No active dataset";
        GraphState.Text=active?$"{graph.GetProperty("nodes").GetArrayLength()} nodes · {graph.GetProperty("edges").GetArrayLength()} directed relationships":"Not loaded";
        IntegratedCorpusBadge.Visibility=Visibility.Visible;
        IntegratedCorpusBadge.Text=active?"Active: "+bundledDatasets!.Datasets.Single(d=>d.Id==datasetCoordinator!.Current!.DatasetId).Name:"No active dataset";
        WorkspaceMetrics.Text=active?GraphState.Text+(IntegratedVariant?" · Experimental":""):"Choose a dataset to explore recorded evidence.";
        DatasetGraphEmpty.Visibility=active?Visibility.Collapsed:Visibility.Visible;
        if(!active)GraphEmpty.Visibility=Visibility.Collapsed;
        SmithEmptyNotice.Visibility=active?Visibility.Collapsed:Visibility.Visible;
        SmithModes.IsEnabled=active;
        // Hide content, retain mode headers (disabled) and independently enforced execution guards.
        foreach(TabItem mode in SmithModes.Items)if(mode.Content is FrameworkElement content)content.Visibility=active?Visibility.Visible:Visibility.Collapsed;
        GuidedModeTab.ToolTip=!active?"Activate G02 to access deterministic Guided investigation. No local model is required.":IntegratedVariant?"Guided investigation is available only for G02 — Reference Synthetic Corpus. VAR supports graph exploration and optional Agent SMITH.":IntegratedGuidedAvailable?"Use a canonical Guided question on G02. No local model is required.":"Guided investigation is currently unavailable; review the operational status.";
        NextStep.Text=active?"Explore the evidence graph":"Choose a dataset to begin";
        NextAction.Content=active?"Open Investigation Workspace →":"Choose a dataset →";
        PreparationSteps.Children.Clear();
        void Step(string title,string description,string state,RoutedEventHandler action){var row=new StackPanel{Margin=new Thickness(0,4,0,8)};var button=new Button{Content=title,HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(10,6,10,6),Margin=new Thickness(0,0,0,4)};button.Click+=action;row.Children.Add(button);row.Children.Add(PolishVisuals.Text(description+" · "+state,12,false,"Muted"));PreparationSteps.Children.Add(row);}
        Step("01  Choose a dataset","Activate a verified synthetic evidence corpus",active?"Activated":"Not activated",GoDatasets);
        Step("02  Explore the evidence graph","Inspect nodes, relationships and recorded evidence",active?"Loaded":"Not loaded",active?GoWorkspace:GoDatasets);
        Step("03  Guided investigation","Deterministic investigation available on G02",active?(IntegratedVariant?"Available only on G02":"Available"):"Activate G02",active&&!IntegratedVariant?GoWorkspace:GoDatasets);
        PreparationSteps.Children.Add(PolishVisuals.Text("Optional local AI · "+AiState.Text+". Check the environment and prepare the pinned model in Settings. Readiness and residency are reported separately in Settings.",12,false,"Muted"));
        bool receipt=RawReceiptExpander.IsEnabled;
        RawReceiptExpander.Visibility=receipt?Visibility.Visible:Visibility.Collapsed;
        ExplorerAction.Content=active?"Open Investigation Workspace →":"Choose a dataset →";
        if(ExplorerEmpty.Child is StackPanel empty&&empty.Children.OfType<TextBlock>().Skip(1).FirstOrDefault() is TextBlock explanation)
            explanation.Text=(IntegratedVariant?"Guided investigation is available only on G02. ":"Complete a Guided investigation on G02 to inspect its original execution record here. ")+"Agent SMITH evidence and execution details are available in the Investigation Workspace.";
        if(!active){Properties.Text="Activate a dataset, then select a node or relationship to inspect its recorded properties.";if(PropertyFields.Children.Count==0)PropertyFields.Children.Add(FieldCard("No active dataset",Properties.Text));ExploreSummary.Text="Activate a dataset, then select an eligible node to explore recorded connections.";}
        RefreshMI6Presentation();
        EnvironmentState.Text=checkingEnvironment?"Verifying environment":!observed?"Not checked in this session":environmentObservation?.Ready==true?"Identities verified at last check":"Attention required";
    }
    void ExplorerActionClick(object sender,RoutedEventArgs e){if(datasetCoordinator?.Current is null)GoDatasets(sender,e);else GoWorkspace(sender,e);}
}
