using System.Windows;
namespace RelatePreview;

public partial class App : Application
{
    internal static ApplicationPaths? IntegrationPaths {get;private set;}
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        string? Arg(string name) { var index = Array.IndexOf(e.Args, name); return index >= 0 && index + 1 < e.Args.Length ? e.Args[index + 1] : null; }
        if(e.Args.Contains("--integrated-candidate"))
        {
            try
            {
                IntegrationPaths=new ApplicationPaths(AppContext.BaseDirectory,Arg("--state") ?? (e.Args.Contains("--checkpoint-d")?System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WinPersistScope","RelateEdition","checkpoint-d"):null),Arg("--smith-python"),Arg("--workspace-python"),Arg("--relate"),e.Args.Contains("--checkpoint-c")||e.Args.Contains("--checkpoint-d"));
                var integrated=new MainWindow(IntegrationPaths.Resources,System.IO.Path.Combine(IntegrationPaths.State,"unselected-profile.json"),IntegrationPaths.SmithPython);
                MainWindow=integrated;
                integrated.NaturalLanguage.CompositionalLanguageCandidate=true;
                integrated.NaturalLanguage.LanguageUsabilityCandidate=true;
                integrated.NaturalLanguage.SchemaAwarenessCandidate=true;
                integrated.InitializeIntegratedCandidate(IntegrationPaths);
                if(e.Args.Contains("--checkpoint-d"))integrated.Title="WinPersistScope — Relate Edition · Checkpoint D Research Preview";
                integrated.Show();return;
            }
            catch(Exception error) when(error is System.IO.IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidOperationException)
            {MessageBox.Show("Integrated candidate could not open safely: "+error.Message,"WinPersistScope — Checkpoint B");Shutdown();return;}
        }
        string FindRoot() { for (var d = new System.IO.DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent) { if (System.IO.File.Exists(System.IO.Path.Combine(d.FullName, "relate-preview", "bridge", "windows_host.py"))) return d.FullName; } return AppContext.BaseDirectory; }
        var root = Arg("--repo") ?? Environment.GetEnvironmentVariable("WPS_RELATE_ROOT") ?? FindRoot();
        var profile = Arg("--profile") ?? System.IO.Path.Combine(root, ".local", "windows-preview-profile.json");
        var w = new MainWindow(root, profile, Arg("--python") ?? "py.exe"); MainWindow = w;
        w.NaturalLanguage.InvocationDiagnosticDirectory=Arg("--llm-invocation-diagnostic");
        w.NaturalLanguage.CompositionalLanguageCandidate=e.Args.Contains("--compositional-language-candidate");
        w.NaturalLanguage.LanguageUsabilityCandidate=e.Args.Contains("--language-usability-candidate")||w.NaturalLanguage.CompositionalLanguageCandidate;
        w.NaturalLanguage.SchemaAwarenessCandidate=e.Args.Contains("--schema-awareness-candidate")||w.NaturalLanguage.LanguageUsabilityCandidate;
        if (Arg("--qualify") is string output) w.Loaded += async (_, _) => { await w.Qualify(output); Shutdown(); };
        if (Arg("--qualify-navigation") is string navOutput) w.Loaded += async (_, _) => { await w.QualifyNavigation(navOutput); Shutdown(); };
        if (Arg("--qualify-chrome") is string chromeOutput) w.Loaded += async (_, _) => { await w.QualifyChrome(chromeOutput); Shutdown(); };
        if (Arg("--qualify-dynamic") is string dynamicOutput) w.Loaded += async (_, _) => { await w.QualifyDynamic(dynamicOutput, Arg("--graph-fixture")!, Arg("--receipt-fixture")); Shutdown(); };
        if (Arg("--preview-dynamic") is string previewGraph) w.Loaded += (_, _) => w.LoadDynamicPreview(previewGraph);
        if (Arg("--qualify-toolbar") is string toolbarOutput) w.Loaded += async (_, _) => { await w.QualifyToolbar(toolbarOutput, Arg("--graph-fixture")!, Arg("--receipt-fixture")); Shutdown(); };
        if (Arg("--qualify-labels") is string labelsOutput) w.Loaded += async (_, _) => { await w.QualifyLabels(labelsOutput, Arg("--graph-fixture")!, Arg("--receipt-fixture"), Arg("--labels-before-state")); Shutdown(); };
        if (Arg("--qualify-radial") is string radialOutput) w.Loaded += async (_, _) => { await w.QualifyRadial(radialOutput, Arg("--graph-fixture")!, Arg("--radial-baseline")); Shutdown(); };
        if (Arg("--qualify-progressive") is string progressiveOutput) w.Loaded += async (_, _) => { await w.QualifyProgressive(progressiveOutput, Arg("--graph-fixture")!, Arg("--receipt-fixture")); Shutdown(); };
        if (Arg("--qualify-exploration-status") is string statusOutput) w.Loaded += async (_, _) => { await w.QualifyExplorationStatus(statusOutput, Arg("--graph-fixture")!); Shutdown(); };
        if (Arg("--qualify-ghost-frontier") is string ghostOutput) w.Loaded += async (_, _) => { await w.QualifyGhostFrontier(ghostOutput, Arg("--graph-fixture")!); Shutdown(); };
        if (Arg("--qualify-guidance") is string guidanceOutput) w.Loaded += async (_, _) => { await w.QualifyGuidance(guidanceOutput, Arg("--graph-fixture")!); Shutdown(); };
        if (Arg("--qualify-workspace-resize") is string resizeOutput) w.Loaded += async (_, _) => { await w.QualifyWorkspaceResize(resizeOutput, Arg("--graph-fixture")!); Shutdown(); };
        if (Arg("--preview-guidance-vector") is string vectorInput) w.Loaded += (_, _) => w.LoadGuidanceVectorPreview(vectorInput);
        if (Arg("--qualify-clusters") is string clusterOutput) w.Loaded += async (_, _) => { await w.QualifyClusters(clusterOutput, Arg("--graph-fixture")!); Shutdown(); };
        if (Arg("--qualify-progressive-fit") is string progressiveFitOutput) w.Loaded += async (_, _) => { await w.QualifyProgressiveFit(progressiveFitOutput, Arg("--graph-fixture")!); Shutdown(); };
        if (Arg("--qualify-graph-background") is string backgroundOutput) w.Loaded += async (_, _) => { await w.QualifyGraphBackground(backgroundOutput, Arg("--graph-fixture")!); Shutdown(); };
        if (Arg("--qualify-priority-navigator") is string priorityOutput) w.Loaded += async (_, _) => { await w.QualifyPriorityNavigator(priorityOutput, Arg("--graph-fixture")!); Shutdown(); };
        if (Arg("--qualify-relationship-context") is string edgeOutput) w.Loaded += async (_, _) => { await w.QualifyRelationshipContext(edgeOutput, Arg("--graph-fixture")!); Shutdown(); };
        if (Arg("--qualify-radial-curves") is string curvesOutput) w.Loaded += async (_, _) => { await w.QualifyRadialCurves(curvesOutput, Arg("--graph-fixture")!, Arg("--radial-before")); Shutdown(); };
        if (Arg("--qualify-node-menu") is string menuOutput) w.Loaded += async (_, _) => { await w.QualifyNodeMenu(menuOutput, Arg("--graph-fixture")!); Shutdown(); };
        if (e.Args.Contains("--nl-workspace"))
        {
            if (e.Args.Any(arg => arg.StartsWith("--preview-", StringComparison.Ordinal)))
            { MessageBox.Show("Use --nl-workspace without preview flags. Offline vectors cannot authorize live operations."); Shutdown(); return; }
            w.Loaded += (_, _) => w.LoadActiveNlWorkspace();
        }
        w.Show();
    }
}
