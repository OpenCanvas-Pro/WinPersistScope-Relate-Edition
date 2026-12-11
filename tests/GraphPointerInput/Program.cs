using System.Reflection;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using RelatePreview;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        var checks = new Dictionary<string, bool>();
        MainWindow? window = null;
        string? failure = null;
        try
        {
            var application = new Application();
            window = new MainWindow(args[0], System.IO.Path.Combine(args[1], "absent-profile.json"), "unused-python.exe")
            { Left = -10000, Top = -10000, ShowInTaskbar = false, ShowActivated = false };
            window.Show();
            ((TabControl)window.FindName("Tabs")).SelectedIndex = 2;
            window.UpdateLayout();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            object? Field(string name) => typeof(MainWindow).GetField(name, flags)!.GetValue(window);
            var canvas = (Canvas)window.FindName("GraphCanvas");
            var layout = (ComboBox)window.FindName("GraphLayout");
            var nodes = (Dictionary<string, Button>)Field("nodeButtons")!;
            var points = (Dictionary<string, Point>)Field("graphPoints")!;
            var end = typeof(MainWindow).GetMethod("EndDraggedNode", flags)!;
            void End() => end.Invoke(window, new object[] { false });
            void Check(string name, bool passed) { checks[name] = passed; if (!passed) throw new Exception(name); }
            void Click(DependencyObject source)
            {
                window.UpdateLayout();
                int before = (int)Field("graphPointerDownCalls")!;
                canvas.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
                { RoutedEvent = Mouse.PreviewMouseDownEvent, Source = source });
                Check("ActualHandlerReceives" + source.GetType().Name, (int)Field("graphPointerDownCalls")! == before + 1
                    && (string?)Field("graphPointerSource") == source.GetType().Name);
            }
            var oldRun = new Run("Original crash fixture");
            bool reproduced = false;
            try { VisualTreeHelper.GetParent(oldRun); } catch (InvalidOperationException) { reproduced = true; }
            Check("OriginalVisualTreeFailureReproduced", reproduced);
            foreach (int mode in new[] { 0, 1, 2 })
            {
                layout.SelectedIndex = mode;
                const string id = "pointer-regression-node";
                var run = new Run("Node caption");
                var button = new Button { Tag = id, Content = new TextBlock(new Span(run)) };
                nodes[id] = button;
                points[id] = new Point(100, 100);
                canvas.Children.Add(button);
                Click(run);
                Check("RunNodeDragMode" + mode, (string?)Field("dragNode") == (mode == 2 ? null : id));
                End();
                var visual = new Border { Width = 16, Height = 16, Background = Brushes.Teal };
                button.Content = visual;
                Click(visual);
                Check("VisualNodeDragMode" + mode, (string?)Field("dragNode") == (mode == 2 ? null : id));
                End();
                var annotationRun = new Run("Non-node annotation");
                var annotation = new TextBlock(new Span(new Span(annotationRun)));
                canvas.Children.Add(annotation);
                Click(annotationRun);
                Check("AnnotationIgnoredMode" + mode, Field("dragNode") is null);
                var richRun = new Run("Selectable non-node content");
                var rich = new RichTextBox(new FlowDocument(new Paragraph(richRun)));
                canvas.Children.Add(rich);
                Click(richRun);
                Check("RichContentIgnoredMode" + mode, Field("dragNode") is null);
                canvas.Children.Remove(rich);
                canvas.Children.Remove(annotation);
                canvas.Children.Remove(button);
                nodes.Remove(id);
                points.Remove(id);
            }
        }
        catch (Exception error) { failure = error.ToString(); }
        finally { window?.Close(); }
        System.IO.Directory.CreateDirectory(args[1]);
        System.IO.File.WriteAllText(System.IO.Path.Combine(args[1], "GRAPH-POINTER-RESULT.json"),
            JsonSerializer.Serialize(new { status = failure is null ? "PASS" : "FAIL", checks, failure,
                scope = "Offline routed WPF mouse events through the real graph handler; no bridge, inference, dataset or OBS operation." },
                new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(failure is null ? "PASS: Run/Span, visual node content, annotations and rich content across three graph layouts." : failure);
        return failure is null ? 0 : 1;
    }
}