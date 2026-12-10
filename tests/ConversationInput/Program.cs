using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using RelatePreview;
class Program {
 [STAThread] static int Main(){
  var application=new Application();var panel=new NaturalLanguagePanel();
  const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
  var conversation=(StackPanel)typeof(NaturalLanguagePanel).GetField("conversation",flags)!.GetValue(panel)!;
  var following=typeof(NaturalLanguagePanel).GetField("followLatest",flags)!;
  var window=new Window{Content=panel,Width=640,Height=480,Left=-10000,Top=-10000,ShowInTaskbar=false,ShowActivated=false};
  window.Show();
  int observed=0;object? original=null;conversation.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent,new MouseButtonEventHandler((_,e)=>{observed++;original=e.OriginalSource;}),true);
  void Click(ContentElement source){window.UpdateLayout();int before=observed;conversation.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=UIElement.PreviewMouseLeftButtonDownEvent,Source=source});if(observed!=before+1||original!=source)throw new Exception("Handler did not receive the intended Run OriginalSource");}
  var run=new Run("Recorded response");conversation.Children.Add(new TextBlock(new Span(run)));
  bool oldFailure=false;try{System.Windows.Media.VisualTreeHelper.GetParent(run);}catch(InvalidOperationException){oldFailure=true;}
  if(!oldFailure)throw new Exception("Fixture must reproduce original failure");
  Click(run);if(!(bool)following.GetValue(panel)!)throw new Exception("Plain response changed follow mode");
  var richRun=new Run("Selectable response");conversation.Children.Add(new RichTextBox(new FlowDocument(new Paragraph(richRun))));
  Click(richRun);if((bool)following.GetValue(panel)!)throw new Exception("Text selection must disable follow mode");
  following.SetValue(panel,true);var buttonRun=new Run("Action");conversation.Children.Add(new Button{Content=new TextBlock(buttonRun)});
  Click(buttonRun);if(!(bool)following.GetValue(panel)!)throw new Exception("Button changed follow mode");
  window.Close();System.IO.File.WriteAllText(System.IO.Path.Combine(AppContext.BaseDirectory,"WPF-RESULT.json"),System.Text.Json.JsonSerializer.Serialize(new{status="PASS",user=Environment.UserName,runtime=Environment.Version.ToString(),originalFailureReproduced=oldFailure,actualHandlerEvents=observed,plainRunSpan=true,selectableText=true,buttonText=true,noInference=true}));Console.WriteLine("PASS: original failure reproduced; actual handler accepts Run/Span, RichTextBox and button content.");return 0;
 }
}
