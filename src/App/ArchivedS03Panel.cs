using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
namespace RelatePreview;

public sealed class ArchivedS03Panel : UserControl
{
    readonly TextBox run = new() { Text = "s03-live-001", MaxLength = 80, MinWidth = 130, Margin = new Thickness(0, 8, 0, 8) };
    readonly TextBlock state = new() { Text = "Nenhuma execução qualificada carregada", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 12) };
    readonly StackPanel findings = new();
    ArchivedS03Evidence? archive;
    public ArchivedS03Panel()
    {
        var content = new StackPanel { Margin = new Thickness(6, 12, 6, 12) };
        content.Children.Add(Text("Agent SMITH — Verified S03 Evidence", true));
        content.Children.Add(Text("Archived qualified execution — no new query or inference"));
        content.Children.Add(Text("RunId · local R3-B1-S03 archive"));
        run.SetValue(AutomationProperties.NameProperty, "Archived S03 RunId"); content.Children.Add(run);
        var load = new Button { Content = "Load archived execution", HorizontalAlignment = HorizontalAlignment.Left };
        load.Click += async (_, _) =>
        {
            findings.Children.Clear(); state.Text = "Checking archived evidence…"; load.IsEnabled = false; run.IsEnabled = false;
            try
            {
                string id = run.Text; var reader = archive ?? throw new InvalidDataException("ARCHIVE_NOT_CONFIGURED");
                var view = await Task.Run(() => reader.Load(id)); Show(view);
            }
            catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or KeyNotFoundException or FormatException or ArgumentException)
            { state.Text = "INCOMPLETO/BLOQUEADO — evidence missing, inconsistent, or not approved. No verified result displayed."; }
            finally { load.IsEnabled = true; run.IsEnabled = true; }
        };
        content.Children.Add(load); content.Children.Add(state); content.Children.Add(findings);
        content.Children.Add(Text("Local byte/hash consistency only; hashes are not independent proof of host authenticity. Synthetic G02 only; no malware verdict or production qualification. Recorded locator does not establish independent documentary truth."));
        Content = new ScrollViewer { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
    }
    public void Initialize(string repositoryRoot) => archive = new(repositoryRoot);
    static TextBlock Text(string value, bool title = false) => new() { Text = value, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 5, 0, 5), FontWeight = title ? FontWeights.SemiBold : FontWeights.Normal };
    void Show(ArchivedS03View view)
    {
        state.Text = "PASS · archived evidence consistency checked\nLIMITED_ANSWER · SUFFICIENT";
        foreach (var value in new[] { "Run: " + view.RunId + "\nRequest: " + view.RequestId + "\nContext: " + view.ContextId,
            "SUPPORTED · Recorded rationale\n" + view.Reason, "SUPPORTED · Recorded origin\n" + view.Origin,
            "4/4 obligations satisfied\nRationale present · Origin present · Same-row link · Recorded trace locator",
            "Recorded provenance\nwps-report " + view.Pointer + "\nLocator recorded; no new document resolution.",
            "SYNTHETIC_ONLY · ROW_LIMIT_8 · NOT_MALWARE_VERDICT", "Snapshot SHA-256\n" + view.Snapshot + "\nPublication SHA-256\n" + view.Publication }) findings.Children.Add(Text(value));
    }
}
