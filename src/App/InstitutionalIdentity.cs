using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Xml.Linq;
namespace RelatePreview;

public sealed class InstitutionalText:RichTextBox
{
    // Institutional text accent: opencanvaspro-app/app.py --ocp-orange (#FF6B00).
    public static readonly SolidColorBrush ProOrange=new(Color.FromRgb(0xFF,0x6B,0x00));
    public const string Footer="Open Source Project by OpenCanvas Pro™";
    public string Text=>new TextRange(Document.ContentStart,Document.ContentEnd).Text.TrimEnd('\r','\n');
    public InstitutionalText():this(Footer){}
    public InstitutionalText(string text)
    {
        Style=null;IsReadOnly=true;ContextMenu=ReadOnlyCopyMenu.Create(this);IsDocumentEnabled=true;BorderThickness=new Thickness(0);Padding=new Thickness(0);Background=Brushes.Transparent;FontSize=12;HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;VerticalScrollBarVisibility=ScrollBarVisibility.Disabled;
        Document.Blocks.Clear();Document.PagePadding=new Thickness(0);Document.SetResourceReference(TextElement.ForegroundProperty,"Muted");
        var p=new Paragraph{Margin=new Thickness(0)};int split=text.LastIndexOf("Pro™",StringComparison.Ordinal);
        if(split<0)p.Inlines.Add(new Run(text));else{p.Inlines.Add(new Run(text[..split]));p.Inlines.Add(new Run("Pro™"){Foreground=ProOrange});p.Inlines.Add(new Run(text[(split+4)..]));}Document.Blocks.Add(p);
    }
}

public partial class MainWindow
{
    void InitializeAbout()
    {
        FrameworkElement Text(string value,double size=14,bool strong=false)=>new SelectableText{Text=value,FontSize=size,FontWeight=strong?FontWeights.SemiBold:FontWeights.Normal,Margin=new Thickness(0,4,0,8)};
        Border Card(UIElement child){var b=new Border{Child=child,Padding=new Thickness(20),Margin=new Thickness(0,0,0,14),CornerRadius=new CornerRadius(10)};b.SetResourceReference(Border.BackgroundProperty,"Panel");return b;}
        var page=new StackPanel{Margin=new Thickness(4,10,4,20)};
        var identity=new StackPanel();var title=new DockPanel();var logo=new BrandMark{Width=68,Height=68,Margin=new Thickness(0,0,18,10)};DockPanel.SetDock(logo,Dock.Left);title.Children.Add(logo);var names=new StackPanel();names.Children.Add(Text("WinPersistScope",28,true));names.Children.Add(Text("RELATE EDITION",14,true));title.Children.Add(names);identity.Children.Add(title);
        string version=typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion??typeof(MainWindow).Assembly.GetName().Version?.ToString()??"Not available";
        identity.Children.Add(Text("Research Preview",16,true));identity.Children.Add(new Expander{Header="Build information",Content=Text("Assembly metadata: "+version+"\nResearch-preview build metadata is not release certification.",12),Margin=new Thickness(0,8,0,0)});page.Children.Add(Card(identity));
        var project=new StackPanel();project.Children.Add(Text("About the project",20,true));project.Children.Add(Text("WinPersistScope is an open-source Windows persistence auditing and evidence investigation project by OpenCanvas Pro™. The Relate Edition provides a local, read-only graph investigation workspace for recorded evidence, relationships and transparent, evidence-grounded investigations."));project.Children.Add(new InstitutionalText("Developed by OpenCanvas Pro™"));
        // Reuse only the approved local brand asset; no third-party logo or download.
        var symbol=new Canvas{Width=758.19,Height=323.78};using(var stream=typeof(MainWindow).Assembly.GetManifestResourceStream("OpenCanvasProLogo"))
        {
            if(stream is not null){var svg=XDocument.Load(stream);XNamespace ns="http://www.w3.org/2000/svg";foreach(var path in svg.Descendants(ns+"path")){string? geometry=(string?)path.Attribute("d");if(geometry is null)continue;string? cls=(string?)path.Attribute("class");symbol.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(geometry),Fill=cls=="cls-2"?new SolidColorBrush(Color.FromRgb(0xF4,0x7A,0x23)):cls=="cls-3"?new SolidColorBrush(Color.FromRgb(0xF4,0x80,0x20)):Brushes.White});}project.Children.Add(new Viewbox{Child=symbol,Width=240,Height=103,HorizontalAlignment=HorizontalAlignment.Left,Stretch=Stretch.Uniform});}
        }
        project.Children.Add(Text("MIT licensed. Read the original project license in Licensing, Security & Privacy below. Third-party terms remain separate.",12));page.Children.Add(Card(project));
        var technology=new StackPanel();technology.Children.Add(Text("Technology & acknowledgments",20,true));var technologyGrid=new ResponsiveColumnsPanel{MaximumColumns=2,MinimumColumnWidth=280,Gap=12};technology.Children.Add(technologyGrid);foreach(var row in new[]{("Relate","Local graph database, supervised CLI integration"),("Google Gemma 4","Pinned optional local model for bounded natural-language investigation"),("Ollama","Local model runtime"),("C# / .NET / WPF","Native Windows desktop interface"),("Python","Supervised execution bridge"),("MSAGL","Graph layout, MIT licensed"),("Agent SMITH","Governed natural-language investigation component developed for WinPersistScope")}){var item=new StackPanel();item.Children.Add(Text(row.Item1,15,true));item.Children.Add(Text(row.Item2,13));var tile=Card(item);tile.Margin=new Thickness(0,0,12,12);tile.SetResourceReference(Border.BackgroundProperty,"Sidebar");technologyGrid.Children.Add(tile);}technology.Children.Add(Text("Technology names identify integrations, not sponsorship, endorsement or certification.",12));page.Children.Add(Card(technology));
        var resources=new StackPanel();resources.Children.Add(Text("Project resources",20,true));resources.Children.Add(Text("Documentation, source code, licensing and official project websites.",13));
        void Section(string title,string geometry)
        {
            if(resources.Children.Count>2)resources.Children.Add(new Separator{Margin=new Thickness(0,16,0,14)});
            var heading=new Grid();heading.ColumnDefinitions.Add(new(){Width=GridLength.Auto});heading.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
            var icon=new System.Windows.Shapes.Path{Data=Geometry.Parse(geometry),Width=20,Height=20,Stretch=Stretch.Uniform,StrokeThickness=1.6,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,Margin=new Thickness(0,0,10,0),VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false,Focusable=false};icon.SetResourceReference(Shape.StrokeProperty,"Mint");heading.Children.Add(icon);
            var label=Text(title,17,true);label.SetResourceReference(Control.ForegroundProperty,"Mint");Grid.SetColumn(label,1);heading.Children.Add(label);resources.Children.Add(heading);
        }
        void Link(string label,string description,string url,bool addressLink=false)
        {
            var row=new Grid{Margin=new Thickness(0,4,0,8)};row.ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});row.ColumnDefinitions.Add(new(){Width=GridLength.Auto});
            void OpenExternal(FrameworkElement owner){try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});}catch(System.ComponentModel.Win32Exception){owner.ToolTip="Could not open the default browser. "+url;}}
            var words=new StackPanel();words.Children.Add(Text(label,14,true));
            if(addressLink)
            {
                var address=new TextBlock{FontSize=12,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,10)};
                var hyperlink=new Hyperlink(new Run(description)){NavigateUri=new Uri(url),ToolTip="Open in your default browser: "+url};hyperlink.SetResourceReference(TextElement.ForegroundProperty,"Mint");
                System.Windows.Automation.AutomationProperties.SetName(hyperlink,"Open "+description);
                hyperlink.RequestNavigate+=(_,e)=>{OpenExternal(address);e.Handled=true;};address.Inlines.Add(hyperlink);words.Children.Add(address);
            }
            else words.Children.Add(Text(description,12));
            row.Children.Add(words);
            var externalIcon=new System.Windows.Shapes.Path{Data=Geometry.Parse("M12,2 L20,2 20,10 M20,2 L9,13 M9,4 L3,4 Q2,4 2,5 L2,19 Q2,20 3,20 L17,20 Q18,20 18,19 L18,13"),Width=14,Height=14,Stretch=Stretch.Uniform,StrokeThickness=1.25,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round,IsHitTestVisible=false};externalIcon.SetResourceReference(Shape.StrokeProperty,"Mint");
            var open=new Button{Content=externalIcon,ToolTip="Open in your default browser: "+url,Width=36,Height=34,Padding=new Thickness(7),Margin=new Thickness(12,0,0,0),VerticalAlignment=VerticalAlignment.Center};open.Background=Brushes.Transparent;open.BorderBrush=Brushes.Transparent;System.Windows.Automation.AutomationProperties.SetName(open,"Open "+label);
            open.Click+=(_,_)=>OpenExternal(open);Grid.SetColumn(open,1);row.Children.Add(open);resources.Children.Add(row);
        }
        void Document(string label,string name)
        {
            var reader=new Expander{Header=label,Margin=new Thickness(0,6,0,6)};reader.SetResourceReference(Control.ForegroundProperty,"Ink");
            string? content=null;using(var stream=typeof(MainWindow).Assembly.GetManifestResourceStream("ProjectDocument."+name))if(stream is not null)using(var input=new System.IO.StreamReader(stream))content=input.ReadToEnd();
            if(content is null){resources.Children.Add(Text(label+" — local document unavailable.",12));return;}
            var body=new StackPanel();body.Children.Add(name=="PRIVACY"?PrivacyNoticeView.Create(content):new SelectableText{Text=content,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)});reader.Content=body;if(content.Length>600)TechnicalDetails.Attach(reader,body);resources.Children.Add(reader);
        }
        Section("Project & Documentation","M3,3 L10,3 12,5 19,5 19,19 12,19 10,17 3,17 Z M10,3 L10,17 M6,7 L7,7 M6,10 L7,10 M14,9 L16,9 M14,12 L16,12");
        Link("Official GitHub repository","Relate Edition source code and project development. Repository access may require sign-in.","https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition");
        Link("Project README","Project overview in the official repository.","https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/main/README.md");
        Link("Official Documentation Wiki","User guidance and project documentation.","https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/wiki");
        Document("Research Preview User Guide","UserGuide");
        Section("Licensing, Security & Privacy","M11,2 L19,5 19,11 Q19,17 11,21 Q3,17 3,11 L3,5 Z M7,11 L10,14 15,8");Document("WinPersistScope — MIT License","LICENSE");Link("Security Policy","Private vulnerability disclosure and Research Preview security boundaries.","https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/main/SECURITY.md");Link("Privacy Notice v1.0","Official privacy notice for the Relate Edition Research Preview.","https://github.com/OpenCanvas-Pro/WinPersistScope-Relate-Edition/blob/main/PRIVACY.md");
        Section("Third-party Licenses","M6,2 L15,2 19,6 19,20 Q19,22 17,22 L6,22 Q4,22 4,20 L4,4 Q4,2 6,2 Z M14,2 L14,7 19,7 M8,11 L15,11 M8,15 L15,15");Document("Relate Database Engine v1.2.0 CLI — Apache License 2.0","RelateLicense");Document("MSAGL — MIT License","MSAGL");
        Link("Additional third-party licenses & notices","Relate v1.2.0 release notices; remaining runtime/model redistribution review is pending.","https://github.com/relatedb/relate/releases/tag/v1.2.0");
        resources.Children.Add(Text("Each component retains its own license. The project MIT license does not supersede third-party terms; distribution qualification remains pending.",12));
        Section("Official Websites","M21,11 A10,10 0 1 1 1,11 A10,10 0 1 1 21,11 M1,11 L21,11 M11,1 C4,6 4,16 11,21 C18,16 18,6 11,1 Z");
        Link("WinPersistScope","www.winpersistscope.com","https://www.winpersistscope.com",addressLink:true);
        Link("OpenCanvas Pro™","www.opencanvaspro.com","https://www.opencanvaspro.com",addressLink:true);page.Children.Add(Card(resources));
        var qualification=new StackPanel();qualification.Children.Add(Text("Research Scope & Limitations",20,true));
        qualification.Children.Add(Text("WinPersistScope Relate Edition is a Research Preview designed for governed investigation of supported synthetic datasets.",13));
        qualification.Children.Add(Text("Production use and arbitrary dataset generalization are outside the qualified scope.",13));
        qualification.Children.Add(new Separator{Margin=new Thickness(0,10,0,12)});
        qualification.Children.Add(Text("Intellectual property",16,true));
        qualification.Children.Add(Text("Trademark application pending. Registration has not been granted.",13));
        page.Children.Add(Card(qualification));
        AboutContent.Content=page;
    }
}
