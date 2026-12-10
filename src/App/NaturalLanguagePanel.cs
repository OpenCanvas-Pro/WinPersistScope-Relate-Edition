using System.Diagnostics;
using System.IO;
using Path = System.IO.Path;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Automation;
using Microsoft.Win32;
namespace RelatePreview;

public sealed class NaturalLanguagePanel : UserControl
{
    internal const double ConversationCornerRadius=10;
    readonly TextBox question = new() { MaxLength = 1000, MinHeight = 65, MaxHeight = 130, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, ToolTip = "Ask an English question with an explicit node ID. Enter to send; Shift+Enter for a new line." };
    readonly Button interpret = new() { Content = "Ask SMITH", Margin = new Thickness(0, 6, 6, 4) };
    readonly Button approve = new() { Content = "Authorize & retrieve", IsEnabled = false, Margin = new Thickness(0, 4, 6, 4) };
    readonly Button cancel = new() { Content = "Cancel", IsEnabled = false, Margin = new Thickness(0, 4, 0, 4) };
    readonly CheckBox automatic = new() { Content = "Automatic Read-Only · preferred", IsChecked = true, Margin = new Thickness(0, 8, 0, 8), ToolTip = "Preferred workflow; no execution without explicit session consent. Explicit authorization for this snapshot, 30 minutes, at most 20 investigations. Manual mode remains available." };
    readonly Button authorizeSession=new(){Content="Authorize session",Margin=new Thickness(0,4,6,4)};
    readonly Button revokeSession=new(){Content="Revoke session",Margin=new Thickness(0,4,0,4),Visibility=Visibility.Collapsed};
    int scopeRemaining=20;
    readonly TextBlock questionPlaceholder=new(){Text="Ask about your evidence graph…",IsHitTestVisible=false,Focusable=false,Margin=new Thickness(10,8,6,8),VerticalAlignment=VerticalAlignment.Center,TextWrapping=TextWrapping.Wrap};
    readonly SelectableText state = new() { Text = "Local AI · availability checked when you ask. Guided investigation does not require Ollama.", TextWrapping = TextWrapping.Wrap };
    StackPanel output = new();
    FrameworkElement? turnAnchor;
    readonly DispatcherTimer authorizationClock = new() { Interval=TimeSpan.FromSeconds(10) };
    readonly StackPanel conversation = new();
    readonly ScrollViewer conversationScroll = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    readonly Button jumpLatest=new(){Content="↓",Width=36,Height=36,Padding=new Thickness(4),ToolTip="Jump to latest",HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(0,0,0,10),Visibility=Visibility.Collapsed};
    bool followLatest=true,scrollQueued;
    readonly SelectableText modeNotice = new() { Text = "Gemma 4 · Automatic Read-Only · session consent required" };
    public event Action? InvestigationStarted;
    public event Action<JsonElement, string>? EvidenceAction;
    public Func<JsonElement,EvidenceVisibility>? ResolveEvidenceVisibility {get;set;}
    readonly List<(JsonElement Result,Border Owner,SelectableText Notice,Dictionary<string,Button> Buttons)> evidenceCards=new();
    public void RefreshEvidenceVisibility()
    {
        evidenceCards.RemoveAll(card=>!conversation.IsAncestorOf(card.Owner));
        foreach(var card in evidenceCards)
        {
            var view=ResolveEvidenceVisibility?.Invoke(card.Result)??EvidenceVisibility.Unavailable();
            card.Notice.Text=view.Message+(view.TotalNodes>0?$"\n{view.VisibleNodes}/{view.TotalNodes} answer nodes and {view.VisibleRelationships}/{view.TotalRelationships} exact answer relationships visible.":"");
            card.Buttons["highlight"].IsEnabled=card.Buttons["center"].IsEnabled=view.HighlightEnabled;
            card.Buttons["focus"].IsEnabled=card.Buttons["restore"].IsEnabled=view.FocusEnabled;
        }
    }
    string root = "", profile = "", python = "", planId = "", token = "", reviewedQuestion = "", work = "";
    string scopeId = "", scopeToken = "";
    double scopeExpiry;
    bool changingMode,changingComposer,submitting,closingHooked;
    StackPanel? pendingCard;
    SelectableText? pendingStage;
    TextBlock? pendingElapsed;
    readonly List<Ellipse> processingDots=new();
    readonly Stopwatch executionClock=new();
    public Func<bool>? MotionReduced {get;set;}
    public event Action<string>? OutcomeChanged;
    JsonElement proposal;
    Process? process;
    bool cancellationRequested,sessionBlocked;
    public bool IsWorking { get; private set; }
    public Func<bool>? CanStart { get; set; }
    public Func<bool>? CanUseModel {get;set;}
    public Func<string?>? PresentationIdentity {get;set;}
    internal string? ManagedStateRoot {get;set;}
    internal Action<ProcessStartInfo>? ConfigureProcess {get;set;}
    bool retiringDataset;
    internal bool HasPendingPlan=>token!="";
    internal async Task RetireDatasetContext()
    {
        if(IsWorking||submitting||sessionBlocked)throw new IOException("Current investigation is not safely idle.");
        retiringDataset=true;
        try
        {
            if(scopeToken!="")
            {
                var result=await Call(new{operation="revoke_scope",scopeId,scopeToken},false);
                if(result.GetProperty("state").GetString()!="PRODUCT_SCOPE_REVOKED")throw new IOException("Legacy revocation was not confirmed.");
            }
            if(token!=""&&work!=""&&planId.Length==32)
            {
                string folder=SafePath.Child(work,"nl/"+planId);
                if(Directory.Exists(folder))File.WriteAllText(SafePath.Child(folder,"cancel"),"Pending plan withdrawn by dataset activation; no execution approval.");
            }
            if(work!=""&&Directory.Exists(work)&&conversation.Children.Count>0)
            {
                var text=new List<string>();
                void Capture(DependencyObject node)
                {
                    if(node is TextBox box)text.Add(box.Text);else if(node is TextBlock block)text.Add(block.Text);
                    foreach(var child in LogicalTreeHelper.GetChildren(node).OfType<DependencyObject>())Capture(child);
                }
                Capture(conversation);
                SafePath.AtomicJson(SafePath.Child(work,"conversation-history-"+Guid.NewGuid().ToString("N")+".json"),new{schema="wps.dataset-conversation-archive/1",originProfile=profile,originPresentation=PresentationIdentity?.Invoke(),text,answerRecords=evidenceCards.Select(c=>c.Result).ToArray()});
            }
            presentationSession++;presentationCancellation?.Cancel();authorizationClock.Stop();
            token=planId=reviewedQuestion="";proposal=default;compositionalAssessment=null;showingDerivedView=false;ClearScope(true);HideApproval();
            evidenceCards.Clear();conversation.Children.Clear();output=new StackPanel();var emptyResponse=Bubble(output,false);emptyResponse.Visibility=Visibility.Collapsed;conversation.Children.Add(emptyResponse);question.Text="";work="";
        }
        finally{retiringDataset=false;}
    }
    public bool HasPendingSubmission=>submitting;
    public event Action? RuntimeSessionChanged;
    CancellationTokenSource? presentationCancellation;
    readonly Stopwatch acceptedQuestionClock=new();
    int presentationSession;
    internal Func<TimeSpan,CancellationToken,Task> PresentationDelay {get;set;}=Task.Delay;
    internal JsonElement? PresentationTiming {get;private set;}
    internal static TimeSpan PresentationHold(TimeSpan elapsed)=>elapsed>=TimeSpan.FromMilliseconds(1000)?TimeSpan.Zero:TimeSpan.FromMilliseconds(1000)-elapsed;
    public Func<string[]>? SemanticReferenceIds { get; set; }
    public Func<string, JsonElement?>? ResolveDerivedView { get; set; }
    public bool SchemaAwarenessCandidate {get;set;}
    public bool LanguageUsabilityCandidate {get;set;}
    public bool CompositionalLanguageCandidate {get;set;}
    public bool ProductGovernedReadOnly {get;set;}
    public Func<bool>? ModelReady {get;set;}
    JsonElement? compositionalAssessment;
    internal Func<TimeSpan>? ControlledPresentationElapsed {get;set;}
    TimeSpan PresentationElapsed()=>ControlledPresentationElapsed?.Invoke()??acceptedQuestionClock.Elapsed;
    public Func<string,JsonElement?>? ResolveSchemaDefinition {get;set;}
    bool showingDerivedView;
    public event Action? BusyChanged;
    public event Action<string, string>? NavigateEntity;
    public void InvalidateDerivedView()
    {
        if (!showingDerivedView) return;
        showingDerivedView = false; output.Children.Add(Text("View context changed. This earlier answer describes its captured view; ask again for current view state."));
    }
    internal static Style ConversationFocusStyle()
    {
        var outline=new FrameworkElementFactory(typeof(Border));
        outline.SetValue(Border.BorderBrushProperty,new SolidColorBrush(Color.FromRgb(127,245,225)));
        outline.SetValue(Border.BorderThicknessProperty,new Thickness(1));
        outline.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));
        outline.SetValue(UIElement.IsHitTestVisibleProperty,false);
        var template=new ControlTemplate(typeof(Control)){VisualTree=outline};
        var style=new Style(typeof(Control));style.Setters.Add(new Setter(Control.TemplateProperty,template));return style;
    }
    public NaturalLanguagePanel()
    {
        automatic.SetResourceReference(ForegroundProperty, "Ink");
        approve.SetResourceReference(StyleProperty, "PrimaryButton");
        interpret.SetResourceReference(StyleProperty, "PrimaryButton");
        conversationScroll.FocusVisualStyle = null; // No focus frame around the response container.
        var panel = new Grid();
        foreach(var height in new[]{GridLength.Auto,GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto})panel.RowDefinitions.Add(new RowDefinition{Height=height});
        var settings=Theme(new Expander { Header="Authorization settings",Content=automatic,Margin=new Thickness(0,0,0,6) },Control.ForegroundProperty,"Ink");
        var header=new StackPanel();header.Children.Add(modeNotice);var consentActions=new WrapPanel();consentActions.Children.Add(authorizeSession);consentActions.Children.Add(revokeSession);header.Children.Add(consentActions);header.Children.Add(settings);panel.Children.Add(header);
        Loaded+=(_,_)=>{if(ProductGovernedReadOnly){authorizationClock.Stop();consentActions.Visibility=settings.Visibility=Visibility.Collapsed;modeNotice.Text="Gemma 4 · Product governed read-only";modeNotice.Visibility=Visibility.Collapsed;}};
        state.Background=Brushes.Transparent;state.BorderThickness=new Thickness(0);state.Padding=new Thickness(0);
        state.TextChanged+=(_,_)=>state.Visibility=string.IsNullOrWhiteSpace(state.Text)?Visibility.Collapsed:Visibility.Visible;
        Grid.SetRow(state,1);panel.Children.Add(state);
        conversationScroll.Content=conversation;var conversationHost=new Grid();conversationHost.Children.Add(conversationScroll);conversationHost.Children.Add(jumpLatest);Grid.SetRow(conversationHost,2);panel.Children.Add(conversationHost);
        AutomationProperties.SetName(jumpLatest,"Jump to latest");jumpLatest.Click+=(_,_)=>{followLatest=true;ScrollToTurn();};
        conversationScroll.PreviewMouseWheel+=(_,e)=>{if(e.Delta>0&&conversationScroll.ScrollableHeight>0)followLatest=false;};
        conversationScroll.ScrollChanged+=(_,e)=>{if(e.OriginalSource!=conversationScroll)return;if(e.ExtentHeightChange!=0){if(followLatest)ScrollToTurn();}else if(e.VerticalChange!=0)followLatest=conversationScroll.ScrollableHeight-conversationScroll.VerticalOffset<8;UpdateJumpLatest();};
        conversation.PreviewMouseLeftButtonDown+=(_,e)=>{for(var source=e.OriginalSource as DependencyObject;source is not null&&source!=conversation;source=ConversationInputParent(source)){if(source is System.Windows.Controls.Primitives.ButtonBase)break;if(source is System.Windows.Controls.Primitives.TextBoxBase){followLatest=false;UpdateJumpLatest();break;}}};
        conversation.AddHandler(Expander.ExpandedEvent,new RoutedEventHandler((_,e)=>{if(e.OriginalSource is DependencyObject source&&!output.IsAncestorOf(source))followLatest=false;}));
        var composer=new StackPanel{Margin=new Thickness(0,8,0,0)};
        var input=new Grid();input.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});input.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var shell=new Border{Name="SmithComposerSurface",CornerRadius=new CornerRadius(ConversationCornerRadius),BorderThickness=new Thickness(1),Padding=new Thickness(7),Child=input};shell.SetResourceReference(Border.BackgroundProperty,"Sidebar");shell.SetResourceReference(Border.BorderBrushProperty,"Line");
        question.MinHeight=40;question.Margin=new Thickness(0);question.Padding=new Thickness(10,8,6,8);question.BorderThickness=new Thickness(0);question.Background=Brushes.Transparent;question.VerticalContentAlignment=VerticalAlignment.Center;AutomationProperties.SetName(question,"Ask about your evidence graph");
        input.Children.Add(question);questionPlaceholder.SetResourceReference(TextBlock.ForegroundProperty,"Muted");input.Children.Add(questionPlaceholder);question.TextChanged+=(_,_)=>questionPlaceholder.Visibility=question.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        interpret.Content=new System.Windows.Shapes.Path{Data=Geometry.Parse("M8,15 L8,3 M3,8 L8,3 L13,8"),Stroke=Brushes.Black,StrokeThickness=2,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,Width=16,Height=16,Stretch=Stretch.None};
        interpret.Width=interpret.Height=36;interpret.MinWidth=0;interpret.Padding=new Thickness(0);interpret.Margin=new Thickness(4,2,2,2);interpret.VerticalAlignment=VerticalAlignment.Bottom;interpret.ToolTip="Send question · Enter";AutomationProperties.SetName(interpret,"Send question");
        interpret.Template=(ControlTemplate)System.Windows.Markup.XamlReader.Parse("<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border x:Name='Circle' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' CornerRadius='18' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='Circle' Property='BorderThickness' Value='3'/><Setter TargetName='Circle' Property='BorderBrush' Value='White'/></Trigger><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='Circle' Property='Opacity' Value='.85'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='Circle' Property='Opacity' Value='.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
        cancel.Margin=new Thickness(4,2,2,2);cancel.Padding=new Thickness(10,8,10,8);cancel.VerticalAlignment=VerticalAlignment.Bottom;cancel.Visibility=Visibility.Collapsed;Grid.SetColumn(interpret,1);Grid.SetColumn(cancel,1);input.Children.Add(interpret);input.Children.Add(cancel);composer.Children.Add(shell);
        question.GotKeyboardFocus+=(_,_)=>shell.SetResourceReference(Border.BorderBrushProperty,"Mint");question.LostKeyboardFocus+=(_,_)=>shell.SetResourceReference(Border.BorderBrushProperty,"Line");
        composer.Children.Add(Theme(new TextBlock{Text="Enter to send · Shift+Enter for newline",FontSize=11,Margin=new Thickness(0,5,0,0)},TextBlock.ForegroundProperty,"Muted"));Grid.SetRow(composer,3);panel.Children.Add(composer);Content=panel;

        authorizationClock.Tick+=(_,_)=>{if(scopeToken!=""&&DateTimeOffset.UtcNow.ToUnixTimeSeconds()>=scopeExpiry&&!IsWorking){ClearScope(true);token="";HideApproval();state.Visibility=Visibility.Visible;state.Text="Automatic authorization expired. Explicit session consent is required again; manual mode remains available.";}};
        Loaded+=(_,_)=>authorizationClock.Start();Unloaded+=(_,_)=>{authorizationClock.Stop();foreach(var dot in processingDots)dot.BeginAnimation(OpacityProperty,null);};
        interpret.Click += async (_, _) => await Plan(); approve.Click += async (_, _) => await Execute(false); cancel.Click += (_, _) => RequestCancel();
        authorizeSession.Click+=async(_,_)=>await ChangeMode(true);revokeSession.Click+=async(_,_)=>await ChangeMode(false);
        automatic.Checked += async (_, _) => await ChangeMode(true);
        automatic.Unchecked += async (_, _) => await ChangeMode(false);
        question.PreviewKeyDown += async (_, e) => { if (ShouldSubmitKey(e.Key,Keyboard.Modifiers)) { e.Handled = true; await Plan(); } };
        question.TextChanged += (_, _) => { if(changingComposer)return; if(token!=""){token="";HideApproval();output.Children.Add(Text("Prepared plan withdrawn after editing. Submit the new question to prepare another plan."));} };
        Loaded += (_, _) => { if (!closingHooked&&Window.GetWindow(this) is Window w) { closingHooked=true; w.Closing += (_, _) => { presentationSession++; scopeToken = ""; if (IsWorking) { bool localPresentation=presentationCancellation is not null;RequestCancel(); if(!localPresentation)BlockUncertain(); try { if(!localPresentation)process?.Kill(true); } catch (InvalidOperationException) { } } }; } };
    }
    static DependencyObject? ConversationInputParent(DependencyObject source)
    {
        if(source is ContentElement content)
            return ContentOperations.GetParent(content) ?? (content as FrameworkContentElement)?.Parent;
        if(source is Visual or System.Windows.Media.Media3D.Visual3D)
            return VisualTreeHelper.GetParent(source) ?? LogicalTreeHelper.GetParent(source);
        return LogicalTreeHelper.GetParent(source);
    }
    public event Action? SettingsRequested;
    void ShowLocalAiNotReady()
    {
        ReadableResponse("Local AI is not ready. Check Environment in Settings; deterministic graph features remain available.");
        var settingsLink=new Button{Content="Go to Settings",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,8,0,4),ToolTip="Open Settings · Local Engines"};
        settingsLink.SetResourceReference(StyleProperty,"PrimaryButton");AutomationProperties.SetName(settingsLink,"Go to Settings · Local Engines");
        settingsLink.Click+=(_,_)=>SettingsRequested?.Invoke();output.Children.Add(settingsLink);
        Outcome("Environment verification required");
    }
    public void SetWorkspaceNotice(string message) => state.Text = message;
    public void Initialize(string repositoryRoot, string profilePath, string pythonPath)
    {
        presentationSession++;presentationCancellation?.Cancel();RuntimeSessionChanged?.Invoke();
        root = repositoryRoot; profile = profilePath; python = pythonPath;work="";
        try
        {
            using var d = JsonDocument.Parse(File.ReadAllBytes(profile)); string candidate = Path.GetFullPath(d.RootElement.GetProperty("workRoot").GetString()!);
            if (candidate.StartsWith(Path.GetFullPath(ManagedStateRoot??Path.Combine(root, ".local")) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) {SafePath.NoLinks(candidate);work = candidate;}
        }
        catch (Exception e) when (e is IOException or JsonException or ArgumentException) { }
    }
    void BlockUncertain() { if (work != ""&&!File.Exists(Path.Combine(work,"blocked.json"))) File.WriteAllText(Path.Combine(work, "blocked.json"), "{\"reason\":\"NL UI closed or timed out; completion uncertain\"}"); }
    void RequestCancel()
    {
        if(presentationCancellation is not null){presentationCancellation.Cancel();return;}
        cancellationRequested = true;
        if (work != "" && planId.Length == 32)
        {
            string folder = Path.Combine(work, "nl", planId);
            if (Directory.Exists(folder)) File.WriteAllText(Path.Combine(folder, "cancel"), "cancel requested by UI");
        }
        state.Text = "Cancel requested · waiting for confirmed worker termination";if(pendingStage is not null)pendingStage.Text="Cancelling investigation… Waiting for safe termination of the current stage.";
    }
    static SelectableText Text(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 6) };
    void ReadableResponse(string narrative,string? summary=null)
    {
        string complete=narrative+(string.IsNullOrEmpty(summary)?"":"\n\n"+summary);
        var header=output.Children.OfType<Grid>().FirstOrDefault(g=>Equals(g.Tag,"SmithResponseHeader"));
        if(header is null){header=(Grid)SmithSpeaker.Create();output.Children.Insert(0,header);}
        var text=Text(narrative);AutomationProperties.SetName(text,"SMITH response");output.Children.Add(text);
        var notice=Text("");notice.FontSize=12;notice.SetResourceReference(ForegroundProperty,"Muted");
        SmithSpeaker.BindCopy(header,complete,message=>notice.Text=message);output.Children.Add(notice);
        invocationDiagnostic?.Rendered(complete);
    }
    void Details(string title, object value)
    {
        string json=ResponseArtifacts.DiagnosticJson(new{displayLanguage="English",artifactKind="UI_DIAGNOSTIC_EXPORT_NOT_ORIGINAL_RECEIPT",originalPayload="Preserved in local diagnostic evidence",details=value is JsonElement element?ProductAnswerRenderer.EnglishDetails(element):value});
        var body=new StackPanel();body.Children.Add(Text(json));
        var save=new Button{Content="Save JSON",HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,6,0,4),Padding=new Thickness(10,6,10,6)};var feedback=Text("");
        save.Click+=(_,_)=>{
            string status=ResponseArtifacts.Save(json,()=>{var dialog=new SaveFileDialog{FileName=ResponseArtifacts.Filename(planId,DateTimeOffset.UtcNow),DefaultExt=".json",Filter="JSON files (*.json)|*.json",AddExtension=true,OverwritePrompt=true};return dialog.ShowDialog(Window.GetWindow(this))==true?dialog.FileName:null;},(path,bytes)=>File.WriteAllBytes(path,bytes));
            feedback.Text=status switch{"SAVED"=>"Diagnostic JSON saved.","WRITE_FAILED"=>"Could not save diagnostic JSON. Check the destination and permissions.",_=>""};};
        body.Children.Add(save);body.Children.Add(feedback);var expander=Theme(new Expander{Header=title,IsExpanded=false,Content=body,Margin=new Thickness(0,8,0,4)},Control.ForegroundProperty,"Ink");TechnicalDetails.Attach(expander,body,save);output.Children.Add(expander);
    }
    void BeginTurn(string text)
    {
        followLatest=true;HideApproval();
        while(conversation.Children.Count>22){conversation.Children.RemoveAt(0);conversation.Children.RemoveAt(0);}
        var user=new StackPanel();user.Children.Add(Text("You"));user.Children.Add(Text(text));
        turnAnchor=Bubble(user,true);conversation.Children.Add(turnAnchor);
        output=new StackPanel();output.Children.Add(SmithSpeaker.Create());conversation.Children.Add(Bubble(output,false));
        ScrollToTurn();
    }
    void UpdateJumpLatest()=>jumpLatest.Visibility=!followLatest&&conversationScroll.ScrollableHeight-conversationScroll.VerticalOffset>8?Visibility.Visible:Visibility.Collapsed;
    void ScrollToTurn()
    {
        if(!followLatest||scrollQueued){UpdateJumpLatest();return;}scrollQueued=true;
        Dispatcher.InvokeAsync(()=>{scrollQueued=false;if(followLatest){conversationScroll.ScrollToEnd();}UpdateJumpLatest();},DispatcherPriority.Loaded);
    }
    Border Bubble(StackPanel content,bool user) => Theme(new Border { Child=content,CornerRadius=new CornerRadius(ConversationCornerRadius),Padding=new Thickness(12),Margin=new Thickness(0,5,0,8) },Border.BackgroundProperty,user?"Selected":"Sidebar");
    static T Theme<T>(T element,DependencyProperty property,string key) where T:FrameworkElement {element.SetResourceReference(property,key);return element;}
    public void LeaveMode()
    {
        if(IsWorking)return;
        token="";approve.IsEnabled=false;
        state.Text="Select an earlier answer's evidence actions to revisit it, or ask a new question.";
    }
    internal bool HasAutomaticConsent()=>scopeToken!=""&&scopeRemaining>0&&DateTimeOffset.UtcNow.ToUnixTimeSeconds()<scopeExpiry;
    internal void RefreshConsentUi(){if(ProductGovernedReadOnly){authorizationClock.Stop();authorizeSession.Visibility=revokeSession.Visibility=Visibility.Collapsed;modeNotice.Text="Gemma 4 · Product governed read-only";modeNotice.Visibility=Visibility.Collapsed;return;}authorizeSession.Visibility=automatic.IsChecked==true&&!HasAutomaticConsent()?Visibility.Visible:Visibility.Collapsed;revokeSession.Visibility=scopeToken!=""?Visibility.Visible:Visibility.Collapsed;authorizeSession.IsEnabled=revokeSession.IsEnabled=!IsWorking&&!submitting&&!sessionBlocked;}
    void ClearScope(bool keepPreference=false)
    {
        changingMode = true;if(!keepPreference)automatic.IsChecked = false;changingMode = false;
        scopeId = scopeToken = ""; scopeExpiry = 0;scopeRemaining=0;modeNotice.Text=automatic.IsChecked==true?"Gemma 4 · Automatic Read-Only · session consent required":"Gemma 4 · Manual authorization";RefreshConsentUi();
    }
    internal Func<bool> ConfirmAutomaticConsent {get;set;}=()=>MessageBox.Show("Authorize automatic read-only investigations in this window?\n\nCurrent admitted snapshot only; 30 minutes; maximum 20 executions. Recorded properties, one-hop connections and recorded provenance; maximum 32 facts. Graph consistency reads remain bounded to 64 nodes / 64 relationships.\n\nEach question may call local Gemma for planning and an answer. Host validation, identity checks, refusal, audit and cancellation remain mandatory. No arbitrary Cypher, writes, shell, remediation or retries.\n\nUncheck this mode to revoke it. Closing the app removes the token from this window.", "SMITH · scoped opt-in", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    async Task ChangeMode(bool enabled)
    {
        if (changingMode||IsWorking||submitting) return;
        if(token!="")output.Children.Add(Text("Prepared plan withdrawn after authorization mode change. Submit the question again."));
        token = ""; HideApproval();state.Visibility=Visibility.Visible;
        if (!enabled)
        {
            string oldId = scopeId, oldToken = scopeToken; ClearScope();
            try { if (oldToken != "") await Call(new { operation = "revoke_scope", scopeId = oldId, scopeToken = oldToken }, false); state.Text = "Manual authorization mode · automatic execution is off."; }
            catch (Exception e) when (Handled(e)) { state.Text = "Automatic execution is off in this window. Previous scope expires within 30 minutes; revocation could not be confirmed."; }
            return;
        }
        if (CanStart?.Invoke() != true) { ClearScope(true); state.Text = "Open an admitted active graph before enabling automatic read-only."; return; }
        if (!ConfirmAutomaticConsent()) { ClearScope(true); return; }
        try
        {
            var r = await Call(new { operation = "authorize_scope", approved = true, scope = "PRODUCT_BOUNDED_READ_ONLY" }, false);
            if (r.GetProperty("state").GetString() != "PRODUCT_SCOPE_AUTHORIZED") { ClearScope(true); Failure(r); return; }
            scopeId = r.GetProperty("scopeId").GetString()!; scopeToken = r.GetProperty("scopeToken").GetString()!; scopeExpiry = r.GetProperty("expiresEpoch").GetDouble();scopeRemaining=20;RefreshConsentUi();modeNotice.Text="Gemma 4 · Automatic Read-Only authorized · expires "+DateTimeOffset.FromUnixTimeSeconds((long)scopeExpiry).UtcDateTime.ToString("HH:mm")+" UTC · 20 executions remaining";
            state.Text = "Automatic Read-Only authorized · current snapshot · 30 minutes · up to 20 investigations.";
        }
        catch (Exception e) when (Handled(e)) { ClearScope(true); state.Text = "Could not authorize this snapshot. Check the active workspace and local prerequisites."; }
    }
    static bool Handled(Exception e) => e is IOException or JsonException or InvalidOperationException or System.ComponentModel.Win32Exception or OperationCanceledException or KeyNotFoundException or UnauthorizedAccessException;
    internal Func<JsonElement,Task<JsonElement>>? ControlledTransport {get;set;}
    internal Action<string>? BackendDispatchObserved {get;set;}
    internal string? InvocationDiagnosticDirectory {get;set;}
    internal string InvocationDiagnosticMode {get;set;}="LIVE_WPF";
    InvocationDiagnosticTrace? invocationDiagnostic;
    async Task<JsonElement> Call(object request, bool investigation = true)
    {
        invocationDiagnostic?.CallEntry(request);
        bool revoking=retiringDataset&&JsonSerializer.SerializeToElement(request).GetProperty("operation").GetString()=="revoke_scope";
        if(!revoking&&CanUseModel?.Invoke()==false)throw new InvalidOperationException("Local AI preparation is active or completion is uncertain.");
        BackendDispatchObserved?.Invoke(JsonSerializer.SerializeToElement(request).GetProperty("operation").GetString()!);
        if (IsWorking || (!revoking&&CanStart?.Invoke() == false)) throw new IOException("Another operation is active or the session is blocked.");
        cancellationRequested = false; IsWorking = true;RefreshConsentUi(); BusyChanged?.Invoke(); HideApproval();interpret.IsEnabled = question.IsEnabled = automatic.IsEnabled = false; cancel.IsEnabled = investigation;cancel.Visibility=investigation?Visibility.Visible:Visibility.Collapsed;interpret.Visibility=investigation?Visibility.Collapsed:Visibility.Visible;
        bool planningRequest=request.GetType().GetProperty("operation")?.GetValue(request)?.ToString()=="plan";
        if(investigation)StartPending(planningRequest?"Interpreting your question…":"Executing the reviewed plan…");
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        timer.Tick += (_, _) =>
        {
            if(!investigation)return;UpdatePendingElapsed();
            if (work == "" || planId.Length != 32) return;
            if (cancellationRequested) { RequestCancel(); return; }
            string folder = Path.Combine(work, "nl", planId);
            if (File.Exists(Path.Combine(folder, "cancel"))) return;
            string stage=File.Exists(Path.Combine(folder,"publication.json"))?"Preparing your answer…":File.Exists(Path.Combine(folder,"retrieve-receipt.json"))?"Validating recorded evidence…":File.Exists(Path.Combine(folder,"attempt.json"))?"Retrieving graph evidence…":planningRequest?"Interpreting your question…":"Executing the reviewed plan…";if(pendingStage is not null)pendingStage.Text=stage;
        };
        timer.Start();
        try
        {
            if(ControlledTransport is not null){var controlled=await ControlledTransport(JsonSerializer.SerializeToElement(request));UpdateAuthorizationStatus(controlled);return controlled;}
            var start = new ProcessStartInfo(python) { WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
            if (Path.GetFileNameWithoutExtension(python).Equals("py", StringComparison.OrdinalIgnoreCase)) start.ArgumentList.Add("-3.13");
            foreach (string s in new[] { "-B", Path.Combine(root, "relate-preview", "bridge", "product_nl_host.py"), "--profile", profile }) start.ArgumentList.Add(s);
            start.Environment["PYTHONUTF8"] = "1";
            ConfigureProcess?.Invoke(start);
            invocationDiagnostic?.HostStartAttempt();
            process = Process.Start(start) ?? throw new IOException("NL host unavailable");
            invocationDiagnostic?.HostStartSuccess(process.Id);
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(440));
            var streamFailure = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
            async Task<byte[]> Read(Stream stream, int maximum)
            {
                try { using var bytes = new MemoryStream(); var buffer = new byte[4096]; int n;
                    while ((n = await stream.ReadAsync(buffer, timeout.Token)) > 0) { if (bytes.Length + n > maximum) throw new IOException("NL output too large"); bytes.Write(buffer, 0, n); }
                    return bytes.ToArray(); }
                catch (Exception e) { streamFailure.TrySetResult(e); throw; }
            }
            var stdout = Read(process.StandardOutput.BaseStream, 1048576); var stderr = Read(process.StandardError.BaseStream, 65536);
            await process.StandardInput.WriteAsync(JsonSerializer.Serialize(request)); process.StandardInput.Close();
            var completion = Task.WhenAll(process.WaitForExitAsync(timeout.Token), stdout, stderr);
            if (await Task.WhenAny(completion, streamFailure.Task) == streamFailure.Task) throw await streamFailure.Task;
            await completion;
            using var result = JsonDocument.Parse(new UTF8Encoding(false, true).GetString(await stdout), new JsonDocumentOptions { MaxDepth = 40 });
            if (process.ExitCode != 0 && result.RootElement.GetProperty("state").GetString() is not ("TECHNICAL_FAILURE" or "CANCELLED")) throw new IOException("NL host failed");
            var parsed=result.RootElement.Clone();
            if(cancellationRequested&&!(parsed.GetProperty("state").GetString()=="TECHNICAL_FAILURE"&&parsed.TryGetProperty("reason",out var cancelReason)&&cancelReason.GetString()!.Contains("UNCONFIRMED",StringComparison.Ordinal)))parsed=SuppressCancelledResult(parsed);
            if(parsed.GetProperty("state").GetString()=="CANCELLED"&&(!parsed.TryGetProperty("planId",out var cancelledId)||cancelledId.GetString()!=planId))parsed=JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="SESSION_BLOCKED_CANCELLATION_BINDING"});
            UpdateAuthorizationStatus(parsed);return parsed;
        }
        catch
        {
            sessionBlocked=true;BlockUncertain();
            if (process is { HasExited: false }) { BlockUncertain(); try { process.Kill(true); } catch (InvalidOperationException) { } }
            throw;
        }
        finally { timer.Stop(); StopPending();process?.Dispose(); process = null; IsWorking = false; cancel.IsEnabled = false;cancel.Visibility=Visibility.Collapsed;interpret.Visibility=Visibility.Visible;interpret.IsEnabled = !submitting&&!sessionBlocked; question.IsEnabled = automatic.IsEnabled = true;RefreshConsentUi(); BusyChanged?.Invoke(); }
    }
    internal static JsonElement SuppressCancelledResult(JsonElement parsed)
    {
        bool confirmed=parsed.GetProperty("state").GetString()=="CANCELLED"&&parsed.TryGetProperty("terminationConfirmed",out var stopped)&&stopped.ValueKind==JsonValueKind.True;
        return JsonSerializer.SerializeToElement(new{state=confirmed?"CANCELLED":"TECHNICAL_FAILURE",reason=confirmed?"USER_CANCELLED":"SESSION_BLOCKED_STOP_UNCONFIRMED",planId=parsed.TryGetProperty("planId",out var id)?id.GetString():null,terminationConfirmed=confirmed,executionDiagnostics=parsed.TryGetProperty("executionDiagnostics",out var d)?ProductAnswerRenderer.EnglishDetails(d):null,answerPromoted=false});
    }
    internal static bool ShouldSubmitKey(Key key,ModifierKeys modifiers)=>key==Key.Enter&&(modifiers==ModifierKeys.None||modifiers==ModifierKeys.Control);
    void HideApproval(){if(approve.Parent is Panel parent)parent.Children.Remove(approve);approve.IsEnabled=false;approve.Visibility=Visibility.Collapsed;}
    void Header(){if(output.Parent is Border response)response.Visibility=Visibility.Visible;output.Children.Add(SmithSpeaker.Create());}
    void Outcome(string value){OutcomeChanged?.Invoke(value);state.Text=value;state.Visibility=conversation.Children.Count>0?Visibility.Collapsed:Visibility.Visible;}
    internal bool TryAcceptQuestion()
    {
        if(IsWorking||submitting||sessionBlocked)return false;
        if(string.IsNullOrWhiteSpace(question.Text)){state.Text="Enter a question with an explicit node ID.";state.Visibility=Visibility.Visible;return false;}
        if(token!="")output.Children.Add(Text("Prepared plan superseded by another question; no retrieval was authorized for that plan."));
        token="";HideApproval();reviewedQuestion=question.Text;planId=Guid.NewGuid().ToString("N");
        changingComposer=true;try{question.Clear();}finally{changingComposer=false;}
        PresentationTiming=null;acceptedQuestionClock.Restart();submitting=true;BeginTurn(reviewedQuestion);Outcome("Processing");return true;
    }
    void UpdateAuthorizationStatus(JsonElement result)
    {
        if(ProductGovernedReadOnly){RefreshConsentUi();return;}
        if(!result.TryGetProperty("authorizationStatus",out var auth)||auth.ValueKind!=JsonValueKind.Object||scopeToken=="")return;
        if(auth.TryGetProperty("expiresEpoch",out var expires))scopeExpiry=expires.GetDouble();
        if(auth.TryGetProperty("remaining",out var observedRemaining))scopeRemaining=observedRemaining.GetInt32();
        RefreshConsentUi();
        string remaining=auth.TryGetProperty("remaining",out var count)?count.GetInt32()+" executions remaining":"configured limit: 20 executions";
        modeNotice.Text="Gemma 4 · Automatic Read-Only active · "+remaining+" · expires "+DateTimeOffset.FromUnixTimeSeconds((long)scopeExpiry).ToOffset(TimeSpan.FromHours(-3)).ToString("HH:mm 'UTC-03:00'");
    }
    internal void StartPending(string stage)
    {
        StopPending();HideApproval();output.Children.Clear();Header();pendingCard=new StackPanel();
        var dots=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,4,0,6)};
        for(int i=0;i<3;i++)
        {
            var dot=Theme(new Ellipse{Width=6,Height=6,Margin=new Thickness(0,0,6,0),Opacity=.7},Shape.FillProperty,"Mint");dots.Children.Add(dot);processingDots.Add(dot);
            if(MotionReduced?.Invoke()!=true&&SystemParameters.ClientAreaAnimation)dot.BeginAnimation(OpacityProperty,new DoubleAnimation(.25,1,TimeSpan.FromSeconds(.7)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,BeginTime=TimeSpan.FromSeconds(i*.15)});
        }
        pendingStage=Text(stage);pendingElapsed=new TextBlock{FontSize=11};pendingElapsed.SetResourceReference(TextBlock.ForegroundProperty,"Muted");pendingCard.Children.Add(dots);pendingCard.Children.Add(pendingStage);pendingCard.Children.Add(pendingElapsed);output.Children.Add(pendingCard);executionClock.Restart();UpdatePendingElapsed();Outcome("Processing");ScrollToTurn();
    }
    void UpdatePendingElapsed(){if(pendingElapsed is not null)pendingElapsed.Text=$"Processing locally · {executionClock.Elapsed.TotalSeconds:F1} seconds";if(MotionReduced?.Invoke()==true)foreach(var dot in processingDots)dot.BeginAnimation(OpacityProperty,null);}
    internal void StopPending(){executionClock.Stop();foreach(var dot in processingDots)dot.BeginAnimation(OpacityProperty,null);processingDots.Clear();if(pendingCard is not null)output.Children.Remove(pendingCard);pendingCard=null;pendingStage=null;pendingElapsed=null;}
    void AddMetrics(SmithMetric[] metrics)
    {
        if(metrics.Length==0)return;var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,8,0,8)};
        foreach(var metric in metrics){var body=new StackPanel();var number=Text(metric.Value.ToString());number.FontSize=22;number.FontWeight=FontWeights.SemiBold;number.SetResourceReference(ForegroundProperty,"Mint");body.Children.Add(number);body.Children.Add(Text(metric.Label));grid.Children.Add(Theme(new Border{Child=body,CornerRadius=new CornerRadius(8),Padding=new Thickness(10),Margin=new Thickness(0,0,6,6)},Border.BackgroundProperty,"Selected"));}output.Children.Add(grid);
    }
    internal void Failure(JsonElement r)
    {
        StopPending();HideApproval();output.Children.Clear();Header();var display=ProductAnswerRenderer.Decision(r);ReadableResponse(display.Text);AddMetrics(display.Metrics);
        string code=r.TryGetProperty("reason",out var reason)?reason.GetString()??"":"";
        if(code.StartsWith("SESSION_BLOCKED",StringComparison.Ordinal)||(r.GetProperty("state").GetString()=="CANCELLED"&&display.Origin!="DETERMINISTIC_CONFIRMED_CANCELLATION")){sessionBlocked=true;interpret.IsEnabled=false;}
        if(code.StartsWith("PRODUCT_SCOPE",StringComparison.Ordinal))ClearScope(true);
        Details("Execution details",new{renderingOrigin=display.Origin,authorizationMode=ProductGovernedReadOnly?"PRODUCT_GOVERNED_READ_ONLY":automatic.IsChecked==true?"AUTOMATIC_READ_ONLY":"MANUAL",presentation=PresentationTiming,diagnostic=ProductAnswerRenderer.EnglishDetails(r),languageRouting=compositionalAssessment?.GetProperty("routing")});Outcome(display.Origin=="DETERMINISTIC_ZERO_RESULT_PRESENTATION"?"No matching recorded facts":r.GetProperty("state").GetString() switch {"CLARIFY"=>"Clarification required","INSUFFICIENT_FOR_REQUEST"=>"Unsupported request","INSUFFICIENT"=>"Insufficient evidence","BLOCK"=>"Request refused","CANCELLED"=>display.Origin=="DETERMINISTIC_CONFIRMED_CANCELLATION"?"Investigation cancelled · ready":"Cancellation unconfirmed · blocked",_=>"Technical failure"});ScrollToTurn();
    }
    internal static Dictionary<string,object?> AdmitOriginal(string question,IEnumerable<string> ids)=>SemanticIntentAdmission.Evaluate(question,ids);
    async Task<bool> HoldDeterministic(string stage)
    {
        int session=presentationSession;string? identity=PresentationIdentity?.Invoke();
        using var hold=new CancellationTokenSource();presentationCancellation=hold;
        double processingMs=PresentationElapsed().TotalMilliseconds;
        IsWorking=true;RefreshConsentUi();interpret.IsEnabled=question.IsEnabled=automatic.IsEnabled=false;cancel.IsEnabled=true;cancel.Visibility=Visibility.Visible;interpret.Visibility=Visibility.Collapsed;
        StartPending(stage);BusyChanged?.Invoke();var held=Stopwatch.StartNew();
        try
        {
            while(PresentationHold(PresentationElapsed()) is var remaining&&remaining>TimeSpan.Zero)
            {
                // Fractional timer intervals can resume early. Recheck monotonic time; never round telemetry.
                await PresentationDelay(remaining<TimeSpan.FromMilliseconds(1)?TimeSpan.FromMilliseconds(1):remaining,hold.Token);
                hold.Token.ThrowIfCancellationRequested();
            }
            hold.Token.ThrowIfCancellationRequested();
            if(session!=presentationSession)return false;
            if(PresentationIdentity is not null&&(identity is null||PresentationIdentity()!=identity))
            {Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="VIEW_CONTEXT_STALE"}));return false;}
            PresentationTiming=JsonSerializer.SerializeToElement(new{actualProcessingMs=processingMs,presentationHoldMs=held.Elapsed.TotalMilliseconds,userVisibleCompletionMs=PresentationElapsed().TotalMilliseconds,origin="UX_PRESENTATION_ONLY_NOT_MODEL_OR_RETRIEVAL_TIME"});
            return true;
        }
        catch(OperationCanceledException)
        {
            if(session==presentationSession){StopPending();output.Children.Clear();Header();ReadableResponse("Response presentation cancelled. No downstream operation was executed.");Outcome("Presentation cancelled · ready");}
            return false;
        }
        finally
        {
            presentationCancellation=null;IsWorking=false;StopPending();cancel.IsEnabled=false;cancel.Visibility=Visibility.Collapsed;interpret.Visibility=Visibility.Visible;question.IsEnabled=automatic.IsEnabled=true;BusyChanged?.Invoke();
        }
    }
    async Task Plan()
    {
        if(!TryAcceptQuestion())return;showingDerivedView=false;
        invocationDiagnostic=InvocationDiagnosticTrace.Begin(InvocationDiagnosticDirectory,planId,reviewedQuestion,ProductGovernedReadOnly?"PRODUCT_GOVERNED_READ_ONLY":automatic.IsChecked==true?"AUTOMATIC_PREFERRED":"MANUAL",ControlledTransport is null?InvocationDiagnosticMode:"OFFLINE_TRANSPORT_DOUBLE");
        try
        {
            var ids=SemanticReferenceIds?.Invoke()??Array.Empty<string>();
            compositionalAssessment=CompositionalLanguageCandidate?CompositionalLanguage.Assess(reviewedQuestion,ids):null;
            var meaning=CompositionalLanguageCandidate?CompositionalLanguage.Decision(compositionalAssessment!.Value.GetProperty("decision")):LanguageUsabilityCandidate?LanguageUsability.Evaluate(reviewedQuestion,ids):SchemaAwarenessCandidate?SchemaSemanticAwareness.Evaluate(reviewedQuestion,ids):AdmitOriginal(reviewedQuestion,ids);
            invocationDiagnostic?.Assessment(JsonSerializer.SerializeToElement(meaning),compositionalAssessment?.GetProperty("routing"));
            string? guidance=CompositionalLanguageCandidate?CompositionalLanguage.Guidance(compositionalAssessment!.Value):LanguageUsabilityCandidate?LanguageUsability.Clarification(meaning):null;
            if(!GraphContextResolver.IsFamily((string)meaning["requestedAnswerFamily"]!)&&(string)meaning["requestedAnswerFamily"]! != SchemaSemanticAwareness.Family&&guidance is null)InvestigationStarted?.Invoke();
            if(guidance is not null)
            {
                if(await HoldDeterministic("Clarifying your request...")){output.Children.Clear();Header();ReadableResponse(guidance);Details("Execution details · clarification",new{diagnostic=SemanticIntentAdmission.Refusal(meaning),presentation=PresentationTiming,languageRouting=compositionalAssessment?.GetProperty("routing")});Outcome((string)meaning["disposition"]! == "UNSUPPORTED"?"Unsupported request":"Clarification required");}return;
            }
            if((string)meaning["requestedAnswerFamily"]! == SchemaSemanticAwareness.Family)
            {
                if(!SchemaAwarenessCandidate||CanStart?.Invoke()!=true){Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="VIEW_CONTEXT_UNAVAILABLE"}));return;}
                var captured=ResolveSchemaDefinition?.Invoke(reviewedQuestion);
                if(!captured.HasValue){Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="SEMANTIC_EVALUATION_UNAVAILABLE"}));return;}
                if(!await HoldDeterministic("Explaining evidence schema..."))return;
                var current=ResolveSchemaDefinition?.Invoke(reviewedQuestion);
                if(!current.HasValue||!DerivedViewContext.Same(captured.Value,current.Value)){Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="VIEW_CONTEXT_STALE"}));return;}
                output.Children.Clear();Header();ReadableResponse(current.Value.GetProperty("text").GetString()!);Details("Execution details · schema definition",new{schema=current.Value,presentation=PresentationTiming});Outcome(current.Value.GetProperty("resolutionStatus").GetString()=="DEFINED"?"Completed · schema definition":"Schema definition clarification / unavailable");return;
            }
            if((string)meaning["disposition"]! != "ADMIT"){var refusal=SemanticIntentAdmission.Refusal(meaning);if(await HoldDeterministic("Evaluating your request..."))Failure(refusal);return;}
            if((string)meaning["productDomain"]! == "APPROVED_DERIVED_VIEW"&&(DerivedViewContext.IsRequest(reviewedQuestion)||GraphContextResolver.IsFamily((string)meaning["requestedAnswerFamily"]!)))
            {
                if(CanStart?.Invoke()!=true){Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="VIEW_CONTEXT_UNAVAILABLE"}));return;}
                var captured=ResolveDerivedView?.Invoke(reviewedQuestion);var current=ResolveDerivedView?.Invoke(reviewedQuestion);
                if(!captured.HasValue||!current.HasValue){Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason=GraphContextResolver.IsFamily((string)meaning["requestedAnswerFamily"]!)?"GRAPH_CONTEXT_UNAVAILABLE":"VIEW_CONTEXT_STALE"}));return;}
                if(!DerivedViewContext.Same(captured.Value,current.Value)){Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="VIEW_CONTEXT_STALE"}));return;}
                if(current.Value.GetProperty("state").GetString()!="DERIVED_VIEW_ANSWER"){var refusal=current.Value;if(refusal.GetProperty("state").GetString() is not ("CLARIFY" or "BLOCK" or "INSUFFICIENT_FOR_REQUEST" or "INSUFFICIENT")||await HoldDeterministic("Evaluating your request..."))Failure(refusal);return;}
                if(!await HoldDeterministic((string)meaning["requestedAnswerFamily"]! == "GRAPH_PRIORITIES"?"Reviewing visible observations...":"Checking graph context..."))return;
                var publication=ResolveDerivedView?.Invoke(reviewedQuestion);
                if(!publication.HasValue||!DerivedViewContext.Same(current.Value,publication.Value)){Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="VIEW_CONTEXT_STALE"}));return;}
                current=publication;
                output.Children.Clear();Header();if(current.Value.TryGetProperty("text",out var text)){
                    string? source=current.Value.TryGetProperty("context",out var context)&&context.TryGetProperty("provenance",out var provenance)?provenance.GetString():null;
                    EvidenceMetric[]? metrics=current.Value.TryGetProperty("contextMetrics",out var cm)?cm.EnumerateArray().Select(m=>new EvidenceMetric(m.GetProperty("label").GetString()!,m.GetProperty("value").ToString())).ToArray():null;
                    string narrative=text.GetString()!+(source is null?"":"\n\nSource: "+source.Replace('_',' ').ToLowerInvariant()+".");
                    ReadableResponse(narrative,metrics is null?null:string.Join("  ·  ",metrics.Select(m=>m.Label+": "+m.Value)));if(metrics is not null)output.Children.Add(PolishVisuals.Metrics(metrics));
                }Details("Execution details · derived view",new{context=current.Value,presentation=PresentationTiming});showingDerivedView=true;Outcome("Completed · derived view");return;
            }
            if(ProductGovernedReadOnly)
            {
                if(ModelReady?.Invoke()!=true){ShowLocalAiNotReady();return;}
                string? origin=PresentationIdentity?.Invoke();int session=presentationSession;
                var governed=await Call(new{operation="investigate",question=reviewedQuestion,planId});
                if(session!=presentationSession||origin!=PresentationIdentity?.Invoke())throw new IOException("Dataset generation changed");
                if(governed.GetProperty("state").GetString()!="EXPERIMENTAL_SUPPORTED_TYPED"){Failure(governed);return;}
                if(governed.GetProperty("planId").GetString()!=planId)throw new IOException("Result binding failed");
                string snapshot=governed.GetProperty("snapshot").GetProperty("snapshot_sha256").GetString()!;
                Outcome("Completed");output.Children.Clear();output.Children.Add(SmithSpeaker.Create());RenderAnswer(governed,snapshot,false);return;
            }
            if(automatic.IsChecked==true&&!HasAutomaticConsent()){changingComposer=true;try{question.Text=reviewedQuestion;}finally{changingComposer=false;}ReadableResponse("Automatic Read-Only requires explicit session consent. Select Authorize session, or disable the preferred workflow for manual approval. No backend operation was executed.");Outcome("Session consent required");return;}
            var result=await Call(new{operation="plan",question=reviewedQuestion,planId});
            if(result.GetProperty("state").GetString()!="AWAITING_HUMAN_CONSENT"){Failure(result);return;}
            if(result.GetProperty("planId").GetString()!=planId||result.GetProperty("question").GetString()!=reviewedQuestion)throw new IOException("Plan correlation failed");
            token=result.GetProperty("consentToken").GetString()!;proposal=result.Clone();
            if(automatic.IsChecked==true&&scopeToken!=""&&!cancellationRequested)
            {
                if(DateTimeOffset.UtcNow.ToUnixTimeSeconds()>=scopeExpiry){Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="PRODUCT_SCOPE_EXPIRED_OR_REVOKED"}));return;}
                await Execute(true);
            }
            else ShowManualPlan(result);
        }
        catch(OperationCanceledException){Failure(JsonSerializer.SerializeToElement(new{state="CANCELLED",reason=cancellationRequested?"UI_CANCELLATION_REQUESTED":"DEADLINE_OR_CANCELLATION"}));}
        catch(InvalidOperationException e) when(e.Message is "SEMANTIC_BINDING_INVALID" or "SEMANTIC_CONTRACT_STALE" or "SEMANTIC_EVALUATION_UNAVAILABLE"){Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason=e.Message}));}
        catch(Exception e) when(Handled(e)){Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="LOCAL_RUNTIME_OR_IDENTITY_FAILURE"}));}
        finally{submitting=false;interpret.IsEnabled=!IsWorking&&!sessionBlocked;StopPending();RefreshConsentUi();invocationDiagnostic?.Complete();invocationDiagnostic=null;}
    }
    internal void ShowManualPlan(JsonElement result)
    {
        StopPending();output.Children.Clear();Header();ReadableResponse(ProductAnswerRenderer.Plan(result.GetProperty("plan"))+"\n\nAwaiting your approval · no retrieval executed.");approve.Visibility=Visibility.Visible;approve.IsEnabled=true;output.Children.Add(approve);
        Details("Execution details · plan",new{plan=ProductAnswerRenderer.EnglishDetails(result.GetProperty("plan")),snapshot=result.GetProperty("snapshot"),diagnostics=result.TryGetProperty("executionDiagnostics",out var planDiagnostics)?ProductAnswerRenderer.EnglishDetails(planDiagnostics):null});Outcome("Awaiting authorization");ScrollToTurn();
    }
    internal void RenderAnswer(JsonElement r,string snapshot,bool scoped)
    {
        int originSession=presentationSession;string? originIdentity=PresentationIdentity?.Invoke();
        bool CurrentOrigin()=>originSession==presentationSession&&(PresentationIdentity is null||originIdentity==PresentationIdentity());
        var presentation=ProductAnswerRenderer.Present(r);
        ReadableResponse(presentation.Text,ResponseArtifacts.Coverage(r,presentation.SummarizedFacts));
        output.Children.Add(PolishVisuals.Metrics(ResponseArtifacts.Metrics(r,presentation.SummarizedFacts)));AddMetrics(presentation.Metrics);
        var actions=new WrapPanel();var actionButtons=new Dictionary<string,Button>();
        foreach(var action in new[]{("Highlight","highlight"),("Center","center"),("Focus","focus"),("Restore","restore")})
        {
            var button=new Button{Content=action.Item1,ToolTip=action.Item2 switch{"highlight"=>"Pulse admitted evidence without changing scope or camera","center"=>"Center visible admitted evidence while preserving context","focus"=>"Isolate the admitted evidence scope",_=>"Restore the previous graph view"},Padding=new Thickness(10,7,10,7),Margin=new Thickness(0,6,6,6)};
            button.Click+=(_,_)=>{if(CurrentOrigin())EvidenceAction?.Invoke(r,action.Item2);};actionButtons[action.Item2]=button;if(action.Item2=="focus")button.SetResourceReference(StyleProperty,"PrimaryButton");actions.Children.Add(button);
        }
        var notice=Text("");var evidenceStatus=new StackPanel();evidenceStatus.Children.Add(notice);evidenceStatus.Children.Add(actions);var evidenceCard=new Border{Child=evidenceStatus,Padding=new Thickness(10),CornerRadius=new CornerRadius(8),Margin=new Thickness(0,8,0,8)};evidenceCard.SetResourceReference(Border.BackgroundProperty,"Panel");output.Children.Add(evidenceCard);evidenceCards.Add((r.Clone(),evidenceCard,notice,actionButtons));RefreshEvidenceVisibility();
        var evidence=new StackPanel();
        foreach(var fact in r.GetProperty("answer").EnumerateArray())
        {
            string id=fact.GetProperty("subjectId").GetString()!;
            var link=new Button{Content=fact.GetProperty("factId").GetString()+" · "+id+" · "+fact.GetProperty("field").GetString(),Margin=new Thickness(0,6,0,2)};
            link.Click+=(_,_)=>{if(CurrentOrigin()){EvidenceAction?.Invoke(r,"highlight");NavigateEntity?.Invoke(id,snapshot);}};evidence.Children.Add(link);
            evidence.Children.Add(Text(fact.GetProperty("value").ToString()));
        }
        var supporting=Theme(new Expander{Header="Supporting evidence ("+r.GetProperty("answer").GetArrayLength()+")",Content=evidence,IsExpanded=false,Margin=new Thickness(0,8,0,4)},Control.ForegroundProperty,"Ink");if(evidence.Children.Count>4)TechnicalDetails.Attach(supporting,evidence);output.Children.Add(supporting);
        Details("Execution details",new {frontendVisualHighlight="WPF highlights the visible admitted intersection. Backend automaticHighlightImplemented describes backend metadata, not this frontend action.",authorizationMode=ProductGovernedReadOnly?"PRODUCT_GOVERNED_READ_ONLY":scoped?"AUTOMATIC_READ_ONLY":"MANUAL",answerRendering="DETERMINISTIC_ENGLISH_FROM_VALIDATED_CLAIMS",result=ProductAnswerRenderer.EnglishDetails(r)});
        EvidenceAction?.Invoke(r,"highlight");ScrollToTurn();
    }
    async Task Execute(bool scoped)
    {
        if (token == "" || IsWorking) return;
        string snapshot = proposal.GetProperty("snapshot").GetProperty("snapshot_sha256").GetString()!;
        if (!scoped && MessageBox.Show("Question:\n" + reviewedQuestion + "\n\n" + ProductAnswerRenderer.Plan(proposal.GetProperty("plan")) + "\n\nScope: one hop, maximum 32 facts; graph consistency reads up to 64 nodes / 64 relationships.\n\nSnapshot SHA-256: " + snapshot + "\n\nAuthorize bounded read-only retrieval and a validated recorded answer? Local claim generation is used only within its budget.", "Agent SMITH · manual authorization", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        string consent = token; token = ""; HideApproval();
        try
        {
            var r = await Call(scoped ? (object)new { operation = "execute_scoped", planId, consentToken = consent, scopeId, scopeToken } : new { operation = "execute", planId, consentToken = consent, approved = true });
            if (r.GetProperty("state").GetString() != "EXPERIMENTAL_SUPPORTED_TYPED") { Failure(r); return; }
            if (r.GetProperty("planId").GetString() != planId || r.GetProperty("snapshot").GetProperty("snapshot_sha256").GetString() != snapshot) throw new IOException("Result binding failed");
            Outcome("Completed");
            output.Children.Clear();output.Children.Add(SmithSpeaker.Create());RenderAnswer(r,snapshot,scoped);

        }
        catch (OperationCanceledException) { Failure(JsonSerializer.SerializeToElement(new{state="CANCELLED",reason=cancellationRequested?"UI_CANCELLATION_REQUESTED":"DEADLINE_OR_CANCELLATION"})); }
        catch (Exception e) when (Handled(e)) { Failure(JsonSerializer.SerializeToElement(new{state="TECHNICAL_FAILURE",reason="LOCAL_RUNTIME_OR_IDENTITY_FAILURE"})); }
    }
}
