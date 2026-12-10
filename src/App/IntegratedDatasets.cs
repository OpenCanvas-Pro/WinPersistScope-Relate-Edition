using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace RelatePreview;

public partial class MainWindow
{
    ApplicationPaths? integrationPaths;
    BundledDatasetRegistry? bundledDatasets;
    DatasetActivationCoordinator? datasetCoordinator;
    bool activatingDataset;
    bool closeAfterActivation;
    CancellationTokenSource? datasetCancellation;
    readonly Dictionary<string,string> datasetVerification=new();
    internal bool IntegratedVariant=>integrationPaths is not null && datasetCoordinator?.Current?.DatasetId=="wps-synthetic-g02-var-01";
    internal bool IntegratedGuidedAvailable=>integrationPaths is null || (datasetCoordinator?.Current?.DatasetId=="wps-known-synthetic-g02"&&!activatingDataset&&!blocked);
    internal void InitializeIntegratedCandidate(ApplicationPaths paths)
    {
        integrationPaths=paths;bundledDatasets=new(paths.Resources);datasetCoordinator=new(paths,bundledDatasets);
        NaturalLanguage.ProductGovernedReadOnly=paths.ProductGoverned;
        if(paths.ProductGoverned&&environmentObservation is not null)environmentObservation=environmentObservation with{Dependencies=environmentObservation.Dependencies.Take(1).Concat(new[]{new DependencyReadiness("workspace-python","Python — Workspace Runtime","3.14.0","Not observed","NOT_CHECKED","Verify the separate workspace interpreter.")}).Concat(environmentObservation.Dependencies.Skip(1)).ToArray()};
        RenderReadiness(); // Refresh the initial cards after adding the separate Workspace Python role.
        NaturalLanguage.ModelReady=()=>environmentObservation?.Ready==true&&modelPreflightReady&&modelPreflightGeneration==datasetCoordinator.Current?.Generation&&!modelPreflightChecking&&!localAi.IsBusy&&!localAi.CompletionUncertain;
        NaturalLanguage.ManagedStateRoot=paths.State;
        NaturalLanguage.ConfigureProcess=p=>{
            if(paths.ProductGoverned&&p.ArgumentList.Any(a=>a.EndsWith("product_nl_host.py",StringComparison.Ordinal)))
            {
                var runtime=readiness.ObservedOllama;
                if(runtime?.Executable is null||runtime.Sha256 is null||BundledDatasetRegistry.Hash(runtime.Executable)!=runtime.Sha256||!OllamaDiscovery.ListenerMatches(runtime.Executable,runtime.Sha256))throw new IOException("Ollama runtime/API identity changed; check Environment again.");
            }
            paths.Configure(p,datasetCoordinator.Current?.Generation??throw new IOException("No active dataset generation."));
        };
        NaturalLanguage.PresentationIdentity=()=>datasetCoordinator.Current is null?null:datasetCoordinator.Current.Generation+"|"+graph.GetRawText();
        NaturalLanguage.CanStart=()=>!activatingDataset&&!busy&&!importing&&!blocked&&!offlineGraphPreview&&!graphClosed&&datasetCoordinator.Current is not null;
        LegacyDatasetCard.Visibility=LegacyDatasetDescription.Visibility=Visibility.Collapsed;IntegratedDatasetCards.Visibility=Visibility.Visible;
        Title="WinPersistScope — Relate Edition · Checkpoint "+(paths.ProductGoverned?"C":"B")+" Research Preview";
        Status.Text="Select a bundled dataset. No query, model call or import is performed by activation.";
        Closed+=(_,_)=>{datasetCancellation?.Cancel();datasetCoordinator.Dispose();};
        Closing+=(_,e)=>{if(activatingDataset){e.Cancel=true;closeAfterActivation=true;datasetCancellation?.Cancel();}};
        RenderDatasetCards();UpdateIntegratedAvailability();
        Loaded+=async(_,_)=>{
            try
            {
                if(datasetCoordinator.RecoveryRequired){Status.Text="An interrupted activation was found. Select a verified dataset explicitly to recover; old authority is not restored.";return;}
                string? preferred=datasetCoordinator.Preferred();if(preferred is not null)await ActivateIntegratedDataset(preferred);
            }
            catch(Exception e) when(IntegrationError(e)){Status.Text="Dataset preference was not restored: "+e.Message;}
        };
    }
    static bool IntegrationError(Exception e)=>e is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or KeyNotFoundException or OperationCanceledException;
    bool CanSwitchDataset()=>!busy&&!importing&&!checkingEnvironment&&!localAi.IsBusy&&!localAi.CompletionUncertain&&!NaturalLanguage.IsWorking&&!NaturalLanguage.HasPendingSubmission&&!blocked&&!graphClosed;
    void UpdateIntegratedAvailability()
    {
        if(integrationPaths is null)return;
        ImportButton.IsEnabled=false;
        GuidedModeTab.IsEnabled=IntegratedGuidedAvailable;
        GuidedModeTab.Opacity=IntegratedGuidedAvailable?1:0.55;
        GuidedUnavailableNotice.Visibility=IntegratedVariant?Visibility.Visible:Visibility.Collapsed;
        if(IntegratedVariant&&SmithModes.SelectedIndex!=1)
        {
            bool saved=preservingAgentWorkspace;preservingAgentWorkspace=true;
            try{lastSmithMode=1;SmithModes.SelectedIndex=1;}finally{preservingAgentWorkspace=saved;}
        }
        InvestigateButton.IsEnabled=IntegratedGuidedAvailable&&!busy&&!importing&&!NaturalLanguage.IsWorking&&datasetCoordinator?.Current is not null;
        Questions.IsEnabled=InvestigateButton.IsEnabled;
        CheckButton.IsEnabled=SettingsCheckButton.IsEnabled=!activatingDataset&&!busy&&!importing&&!NaturalLanguage.IsWorking&&!localAi.IsBusy;
        CancelButton.IsEnabled=busy||activatingDataset;RefreshD002Presentation();
    }
    void UpdateIntegratedSessionCards()
    {
        if(integrationPaths is null)return;
        var session=datasetCoordinator?.Current;bool active=session is not null&&graph.ValueKind==JsonValueKind.Object;
        DatasetState.Text=active?bundledDatasets!.Datasets.Single(d=>d.Id==session!.DatasetId).Name+" · integrity verified":"Bundled · no active dataset";
        ReadyState.Text=blocked?"Blocked · stop unconfirmed":activatingDataset?"Dataset activation in progress":!active?"Select a dataset":IntegratedVariant?"G02-VAR-01 · Guided unavailable":"G02 · Guided available";
        WorkspaceMetrics.Text=active?$"{session!.DatasetId} · {graph.GetProperty("nodes").GetArrayLength()} nodes · {graph.GetProperty("edges").GetArrayLength()} stored directed relationships · Guided {(IntegratedVariant?"unavailable":"G02 only")} · {investigationState}":"No admitted dataset";
        NextStep.Text=active?(IntegratedVariant?(integrationPaths.ProductGoverned?(NaturalLanguage.ModelReady?.Invoke()==true?"Explore the graph or ask Agent SMITH":"Explore the graph now; prepare optional Agent SMITH in Settings"):"Explore the graph or use Agent SMITH with existing environment and authorization guards"):"Explore the graph, use G02 Guided or optional Agent SMITH"):"Select an existing bundled dataset";
        NextAction.Content=active?"Open Investigation Workspace →":"Open Datasets →";
        ContextLegendMarker.Fill=IntegratedVariant?new SolidColorBrush(Color.FromRgb(136,120,195)):new SolidColorBrush(Color.FromRgb(77,107,129));
        PreparationSteps.Children.Clear();PreparationSteps.Children.Add(PolishVisuals.Text(active?"Ready to explore · "+ReadyState.Text:"Choose a dataset to verify its immutable artifacts and open the graph.",13,false,"Muted"));
        PreparationSteps.Children.Add(PolishVisuals.Text(NaturalLanguage.ModelReady?.Invoke()==true?"Agent SMITH is ready for a bounded read-only question.":localAi.IsBusy?"Local AI preparation is in progress. Graph exploration remains available.":"Agent SMITH is optional. Open Settings to check its local dependencies and prepare the model.",13,false,"Muted"));
    }
    internal async Task ActivateIntegratedDataset(string id)
    {
        if(activatingDataset||!CanSwitchDataset()){Status.Text="Finish or safely cancel the current operation before switching datasets.";return;}
        bool revalidateModel=integrationPaths?.ProductGoverned==true&&environmentObservation?.Ready==true&&modelPreflightReady;
        activatingDataset=true;datasetCancellation=new();RenderDatasetCards();Availability();
        try
        {
            var session=await datasetCoordinator!.Activate(id,CanSwitchDataset,()=>NaturalLanguage.RetireDatasetContext(),datasetCancellation.Token);
            datasetVerification[id]="Verified — exact bundled identity and artifacts";
            if(profile!=session.Profile)
            {
                profile=session.Profile;
                NaturalLanguage.Initialize(root,profile,integrationPaths!.SmithPython);
                PublishIntegratedGraph(session);
                if(revalidateModel)
                {
                    Status.Text="Dataset activated. Verifying local AI identity for the new dataset generation…";
                    await VerifyProductModel();UpdateProductModelReadiness();
                }
            }
            Status.Text=""; // The active corpus is identified once in the Workspace header.
        }
        catch(Exception e) when(IntegrationError(e))
        {
            datasetVerification[id]="Not activated — "+(e is OperationCanceledException?"cancelled":e.Message);
            if(datasetCoordinator?.Current is null){ClearIntegratedView();Status.Text="No operational dataset. Activation stopped; select a verified dataset explicitly to recover. "+e.Message;}
            else Status.Text="Activation stopped; previous dataset retained. "+e.Message;
        }
        finally{activatingDataset=false;datasetCancellation.Dispose();datasetCancellation=null;RenderDatasetCards();Availability();if(closeAfterActivation)Close();}
    }
    JsonElement ReadIntegratedActiveState()
    {
        var session=datasetCoordinator?.Current??throw new IOException("No active bundled dataset.");
        var context=SafePath.ReadJson(SafePath.Child(session.Work,"context.json"));
        if(context.GetProperty("retired").GetBoolean()||context.GetProperty("generation").GetString()!=session.Generation)throw new IOException("Dataset generation retired.");
        var active=SafePath.ReadJson(SafePath.Child(session.Work,"active.json"));
        var dataset=bundledDatasets!.Datasets.Single(d=>d.Id==session.DatasetId);
        string engine=active.GetProperty("engine").GetString()!;
        if(engine!=SafePath.Child(session.Work,"engine"))throw new IOException("Mixed execution workspace.");
        bundledDatasets.VerifyActive(active,dataset,engine);
        return JsonSerializer.SerializeToElement(new{snapshot=active.GetProperty("snapshot"),graph=active.GetProperty("graph")});
    }
    void ClearIntegratedView()
    {
        modelPreflightReady=false;modelPreflightGeneration=null;automaticRadialCenter=null;
        viewportFitOperation?.Abort();viewportFitOperation=null;StopProductEvidencePulse();StopDynamicGraph();CloseNodeMenu();EndDraggedNode();
        pan=null;viewportFitDeferred=false;if(GraphCanvas.IsMouseCaptured)GraphCanvas.ReleaseMouseCapture();
        ClearGuidanceContext();ClearInvestigationGuidance();ClearRelationshipSelection();ClearGhostFrontier();
        productView=null;productEvidence=null;activeProductPlan="";returnedIds.Clear();citedPointers.Clear();
        exploration.Clear();exploration.Enabled=false;ProgressiveToggle.IsChecked=false;
        layoutSnapshot=null;graphPoints.Clear();selectedNode=null;graph=default;offlineGraphPreview=true;
        Answer.Text="No result in this dataset generation.";EvidenceText.Text="";EvidenceSections.Children.Clear();SupportingLinks.Children.Clear();AgentBlocks.Children.Clear();PropertyFields.Children.Clear();
        RawReceiptExpander.IsEnabled=false;ExplorerEmpty.Visibility=Visibility.Visible;lastResponse=default;lastImport=default;lastRawReceipt="";
        lastGuidedState=lastNlpState="Not run";investigationState="Not run";
        DrawGraph();
    }
    void PublishIntegratedGraph(DatasetSession session)
    {
        ClearIntegratedView();graph=session.Active.GetProperty("graph").Clone();offlineGraphPreview=false;
        InitializeRecordedOpposingContext(graph);
        RadialCenter.ItemsSource=graph.GetProperty("nodes").EnumerateArray().Select(n=>n.GetProperty("id").GetString()!).OrderBy(x=>x,StringComparer.Ordinal).ToArray();RadialCenter.SelectedIndex=-1;
        CategoryFilter.ItemsSource=new[]{"All categories"}.Concat(graph.GetProperty("nodes").EnumerateArray().SelectMany(n=>n.GetProperty("labels").EnumerateArray().Select(l=>l.GetString()!)).Distinct().OrderBy(x=>x,StringComparer.Ordinal)).ToArray();
        CategoryFilter.SelectedIndex=0;GraphMode.SelectedIndex=0;
        IntegratedCorpusBadge.Visibility=Visibility.Visible;IntegratedCorpusBadge.Text=IntegratedVariant?"G02-VAR-01 · EXPERIMENTAL · Guided unavailable":"G02 · REFERENCE SYNTHETIC CORPUS";
        IntegratedCorpusBadge.Foreground=IntegratedVariant?new SolidColorBrush(Color.FromRgb(216,204,255)):(Brush)FindResource("Muted");
        Properties.Text="Select a node or relationship. This is a new dataset generation.";
        DrawGraph();UpdateSessionCards();UpdateLayout();ResetGraph(this,new RoutedEventArgs());
        NaturalLanguage.SetWorkspaceNotice(integrationPaths?.ProductGoverned==true?"Check Environment to prepare local AI, then ask SMITH.":"Active "+session.DatasetId+" · read-only. Environment readiness and investigation authorization are required.");
    }
    void RenderDatasetCards()
    {
        if(bundledDatasets is null)return;IntegratedDatasetCards.Children.Clear();
        IntegratedDatasetCards.Children.Add(PolishVisuals.Text("Activate an existing immutable synthetic snapshot; no import or database rebuild.",13,false,"Muted"));
        foreach(var dataset in bundledDatasets.Datasets)
        {
            bool active=datasetCoordinator?.Current?.DatasetId==dataset.Id;
            var body=new StackPanel();body.Children.Add(PolishVisuals.Text(active?"● Active dataset":"Inactive",13,true,active?"Mint":"Muted"));var corpusTitle=PolishVisuals.Text(dataset.Name,20,true);corpusTitle.Foreground=CorpusAccent(!dataset.Guided);body.Children.Add(corpusTitle);
            body.Children.Add(PolishVisuals.Text(dataset.Description,13,false,"Muted"));
            var e=dataset.Entry;var metrics=new WrapPanel{Margin=new Thickness(0,10,0,4)};
            metrics.Children.Add(DatasetMetric(e.GetProperty("nodeCount").ToString(),"Nodes",false,CorpusAccent(!dataset.Guided)));
            metrics.Children.Add(DatasetMetric(e.GetProperty("edgeCount").ToString(),"Directed relationships",true,CorpusAccent(!dataset.Guided)));body.Children.Add(metrics);
            body.Children.Add(PolishVisuals.Text(datasetVerification.GetValueOrDefault(dataset.Id,"Integrity not checked in this session"),12,false,"Muted"));
            body.Children.Add(PolishVisuals.Text((active?"Active dataset":"Inactive")+" · Guided "+(dataset.Guided?"G02 qualified paths":"unavailable")+" · Agent SMITH: "+(active?(integrationPaths?.ProductGoverned==true?"governed read-only · check Environment":"existing environment and authorization guards apply"):"activate to admit context"),12,false,"Muted"));
            var activate=new Button{Content=active?"Active — Verify Again":"Activate Dataset",IsEnabled=!activatingDataset&&CanSwitchDataset(),HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,12,0,0)};
            activate.Click+=async(_,_)=>await ActivateIntegratedDataset(dataset.Id);
            var actions=new WrapPanel();
            if(active)
            {
                activate.Content="↻ Verify Again";activate.Margin=new Thickness(8,12,0,0);
                var openGraph=new Button{Content="Open Workspace →",Style=(Style)FindResource("PrimaryButton"),IsEnabled=!activatingDataset&&!blocked&&!graphClosed,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,12,0,0),ToolTip="Open the active dataset in Investigation Workspace. No investigation is run."};
                openGraph.Click+=(_,_)=>{if(!activatingDataset&&!blocked&&!graphClosed&&datasetCoordinator?.Current?.DatasetId==dataset.Id)Tabs.SelectedIndex=2;};
                actions.Children.Add(openGraph);
            }
            actions.Children.Add(activate);body.Children.Add(actions);
            var border=new Border{Child=body,Padding=new Thickness(20),Margin=new Thickness(0,10,0,12),CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1)};border.SetResourceReference(Border.BackgroundProperty,"Panel");border.BorderBrush=dataset.Guided?(Brush)FindResource("Muted"):new SolidColorBrush(Color.FromRgb(182,165,235));IntegratedDatasetCards.Children.Add(border);
        }
        if(activatingDataset){var cancelSwitch=new Button{Content="Cancel Dataset Activation",HorizontalAlignment=HorizontalAlignment.Left};cancelSwitch.Click+=(_,_)=>datasetCancellation?.Cancel();IntegratedDatasetCards.Children.Add(new ProgressBar{IsIndeterminate=true,Height=4});IntegratedDatasetCards.Children.Add(cancelSwitch);}
    }
}
