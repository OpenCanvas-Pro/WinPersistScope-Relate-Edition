using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
namespace RelatePreview;

// Render the local privacy notice only; original license documents remain verbatim.
internal static class PrivacyNoticeView
{
    internal static FrameworkElement Create(string markdown)
    {
        var view=new RichTextBox{Style=null,IsReadOnly=true,IsReadOnlyCaretVisible=true,IsDocumentEnabled=true,BorderThickness=new Thickness(0),Padding=new Thickness(0),Background=Brushes.Transparent,Margin=new Thickness(0,8,0,8),VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        view.ContextMenu=ReadOnlyCopyMenu.Create(view);
        var document=new FlowDocument{PagePadding=new Thickness(0),FontFamily=new FontFamily("Segoe UI"),FontSize=13};document.SetResourceReference(TextElement.ForegroundProperty,"Ink");
        foreach(string block in Regex.Split(markdown.Trim(),@"\r?\n\s*\r?\n"))
        {
            bool heading=block.StartsWith("# ")||block.StartsWith("## ");
            string text=heading?block.TrimStart('#',' '):block;
            var paragraph=new Paragraph{Margin=new Thickness(0,heading?12:0,0,10)};
            if(heading){paragraph.FontSize=block.StartsWith("# ")?20:16;paragraph.FontWeight=FontWeights.SemiBold;paragraph.SetResourceReference(TextElement.ForegroundProperty,"Mint");}
            int offset=0;
            foreach(Match match in Regex.Matches(text,@"\[([^\]]+)\]\((https://[^\s)]+)\)"))
            {
                paragraph.Inlines.Add(new Run(text[offset..match.Index]));
                var link=new Hyperlink(new Run(match.Groups[1].Value)){NavigateUri=new Uri(match.Groups[2].Value),ToolTip="Open in your default browser: "+match.Groups[2].Value};link.SetResourceReference(TextElement.ForegroundProperty,"Mint");
                link.RequestNavigate+=(_,e)=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri){UseShellExecute=true});}catch(System.ComponentModel.Win32Exception){link.ToolTip="Could not open the default browser. "+e.Uri.AbsoluteUri;}e.Handled=true;};
                paragraph.Inlines.Add(link);offset=match.Index+match.Length;
            }
            paragraph.Inlines.Add(new Run(text[offset..]));document.Blocks.Add(paragraph);
        }
        view.Document=document;return view;
    }
}
