using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
namespace RelatePreview;
public partial class MainWindow
{
    sealed record NodeMenuContext(string Id,string Snapshot,string RawGraph,string Scope);
    NodeMenuContext? nodeMenuContext;
    bool showingNodeConnections;
    readonly Canvas nodeMenuRoot=new(){Width=240,Height=268,Visibility=Visibility.Collapsed};
    readonly Line nodeMenuLeader=new(){Stroke=Brushes.Turquoise,StrokeThickness=1.5,IsHitTestVisible=false,Visibility=Visibility.Collapsed};
    readonly Dictionary<string,Button> nodeMenuButtons=new(StringComparer.Ordinal);
    readonly TextBlock nodeMenuId=new(){FontSize=11,TextTrimming=TextTrimming.CharacterEllipsis,TextAlignment=TextAlignment.Center,MaxWidth=204,IsHitTestVisible=false};
    string NodeMenuScope()=>JsonSerializer.Serialize(new{layout=GraphLayout.SelectedIndex,mode=GraphMode.SelectedIndex,category=CategoryFilter.SelectedItem,enabled=exploration.Enabled,root=exploration.Root,expanded=exploration.Expanded.OrderBy(x=>x,StringComparer.Ordinal),visible=nodeButtons.Keys.OrderBy(x=>x,StringComparer.Ordinal)});
    bool NodeMenuValid(NodeMenuContext context)=>!graphClosed&&graph.ValueKind==JsonValueKind.Object&&context.Snapshot==graph.GetProperty("snapshotSha256").GetString()&&context.RawGraph==graph.GetRawText()&&context.Scope==NodeMenuScope()&&nodeButtons.ContainsKey(context.Id)&&graph.GetProperty("nodes").EnumerateArray().Any(n=>n.GetProperty("id").GetString()==context.Id);
    Button? RealNodeAncestor(DependencyObject? source)
    {
        while(source is not null&&source!=GraphCanvas)
        {
            if(source is Button button&&button.Tag is string id&&nodeButtons.TryGetValue(id,out var original)&&ReferenceEquals(original,button))return button;
            source=InputParent(source) ?? LogicalTreeHelper.GetParent(source);
        }
        return null;
    }
    Geometry NodeMenuSector(double start)
    {
        Point At(double radius,double angle)=>new(120+radius*Math.Cos(angle*Math.PI/180),120+radius*Math.Sin(angle*Math.PI/180));
        var figure=new PathFigure{StartPoint=At(116,start),IsClosed=true};
        figure.Segments.Add(new ArcSegment(At(116,start+72),new Size(116,116),0,false,SweepDirection.Clockwise,true));
        figure.Segments.Add(new LineSegment(At(60,start+72),true));
        figure.Segments.Add(new ArcSegment(At(60,start),new Size(60,60),0,false,SweepDirection.Counterclockwise,true));
        return new PathGeometry(new[]{figure});
    }
    void InitializeNodeRadialMenu()
    {
        NodeMenuLayer.Children.Add(nodeMenuLeader);NodeMenuLayer.Children.Add(nodeMenuRoot);KeyboardNavigation.SetTabNavigation(nodeMenuRoot,KeyboardNavigationMode.Cycle);
        foreach(var item in new[]{(key:"focus",angle:162d,icon:"◎",label:"Focus"),(key:"connections",angle:234d,icon:"i",label:"Connections"),(key:"expand",angle:306d,icon:"+",label:"Start here"),(key:"full",angle:18d,icon:"↶",label:"Full Graph"),(key:"collapse",angle:90d,icon:"−",label:"Collapse")})
        {
            var content=new StackPanel{Width=68};content.Children.Add(new TextBlock{Text=item.icon,FontSize=27,HorizontalAlignment=HorizontalAlignment.Center});content.Children.Add(new TextBlock{Text=item.label,FontSize=10,TextAlignment=TextAlignment.Center});
            var button=new Button{Width=240,Height=240,Tag=NodeMenuSector(item.angle),Content=content,Padding=new Thickness(120+88*Math.Cos((item.angle+36)*Math.PI/180)-34,120+88*Math.Sin((item.angle+36)*Math.PI/180)-(item.key is "collapse" or "full"?34:24),0,0),Style=(Style)FindResource("NodeMenuQuadrant")};string action=item.key;
            ToolTipService.SetShowOnDisabled(button,true);button.Click+=(_,_)=>ExecuteNodeMenuAction(action);nodeMenuButtons[action]=button;nodeMenuRoot.Children.Add(button);
        }
        var caption=new Border{Width=204,Padding=new Thickness(5,3,5,3),Background=(Brush)FindResource("Sidebar"),CornerRadius=new CornerRadius(5),Child=nodeMenuId,IsHitTestVisible=false};nodeMenuId.Foreground=(Brush)FindResource("Ink");Canvas.SetLeft(caption,18);Canvas.SetTop(caption,242);nodeMenuRoot.Children.Add(caption);
        GraphCanvas.AddHandler(Mouse.PreviewMouseDownEvent,new MouseButtonEventHandler((_,e)=>{
            if(e.ChangedButton!=MouseButton.Right)return;
            var target=RealNodeAncestor(e.OriginalSource as DependencyObject);
            if(target?.Tag is string id)OpenNodeMenu(id,false);else CloseNodeMenu();e.Handled=true;
        }),true);
        GraphCanvas.AddHandler(Keyboard.PreviewKeyDownEvent,new KeyEventHandler((_,e)=>{if(!e.Handled&&RouteNodeMenuKey(e.OriginalSource as DependencyObject,e.Key,e.SystemKey,Keyboard.Modifiers))e.Handled=true;}),true);
        PreviewMouseDown+=(_,e)=>{if(nodeMenuContext is not null&&e.OriginalSource is DependencyObject source&&source!=nodeMenuRoot&&!nodeMenuRoot.IsAncestorOf(source))CloseNodeMenu();};
        PreviewKeyDown+=(_,e)=>{
            if(nodeMenuContext is null&&Tabs.SelectedIndex==2&&e.OriginalSource is DependencyObject source&&RouteNodeMenuKey(source,e.Key,e.SystemKey,Keyboard.Modifiers)){e.Handled=true;return;}
            if(nodeMenuContext is null)return;
            if(e.Key==Key.Escape){CloseNodeMenu(true);e.Handled=true;}
            else if(nodeMenuRoot.IsKeyboardFocusWithin&&e.Key is Key.Left or Key.Right or Key.Up or Key.Down)
            {
                var buttons=nodeMenuButtons.Values.Where(b=>b.IsEnabled).ToArray();int index=Array.IndexOf(buttons,Keyboard.FocusedElement);int delta=e.Key is Key.Left or Key.Up?-1:1;buttons[(index+delta+buttons.Length)%buttons.Length].Focus();e.Handled=true;
            }
        };
        Deactivated+=(_,_)=>CloseNodeMenu();Closed+=(_,_)=>CloseNodeMenu();StateChanged+=(_,_)=>{if(WindowState==WindowState.Minimized)CloseNodeMenu();};
    }
    bool RouteNodeMenuKey(DependencyObject? source,Key key,Key systemKey,ModifierKeys modifiers)=>TryOpenNodeMenuKey(source,key==Key.System?systemKey:key,modifiers);
    bool TryOpenNodeMenuKey(DependencyObject? source,Key key,ModifierKeys modifiers)
    {
        if(key!=Key.Apps&&!(key==Key.F10&&modifiers.HasFlag(ModifierKeys.Shift)))return false;
        for(var cursor=source;cursor is not null;cursor=InputParent(cursor))if(cursor is System.Windows.Controls.Primitives.TextBoxBase or PasswordBox or ComboBox)return false;
        string? id=RealNodeAncestor(source)?.Tag as string??(GraphViewport.IsKeyboardFocusWithin||source==GraphViewport||source==GraphCanvas?selectedNode:null);
        return id is not null&&OpenNodeMenu(id,true);
    }
    bool OpenNodeMenu(string id,bool keyboard)
    {
        if(graphClosed||graph.ValueKind!=JsonValueKind.Object||!nodeButtons.ContainsKey(id)||dragNode is not null||GraphCanvas.IsMouseCaptured)return false;
        nodeMenuContext=new(id,graph.GetProperty("snapshotSha256").GetString()!,graph.GetRawText(),NodeMenuScope());nodeMenuId.Text=id;
        foreach(var item in nodeMenuButtons)
        {
            bool enabled=item.Key is "focus" or "connections"||item.Key=="expand"&&(!exploration.Enabled||exploration.HiddenNeighbors(id,exploration.Visible())>0&&!exploration.Expanded.Contains(id))||item.Key=="full"&&exploration.Enabled||item.Key=="collapse"&&exploration.Enabled&&exploration.Expanded.Contains(id);
            item.Value.IsEnabled=enabled;string description=item.Key switch{"focus"=>"Focus node without changing selection, layout or scope","connections"=>"Explore currently visible connections","expand"=>exploration.Enabled?"Expand eligible hidden neighbors of this visible node":"Start exploration here at 0 hops","collapse"=>"Collapse this node's existing expansion","full"=>"Show full eligible graph: turn off Progressive Exploration and preserve current filters",_=>""};
            item.Value.ToolTip=description+(enabled?"":" — unavailable for this node in the current exploration state.");AutomationProperties.SetName(item.Value,description+": "+id);AutomationProperties.SetHelpText(item.Value,"UI action only. Selection is not evidence admission. "+item.Value.ToolTip);
            if(item.Key=="expand")((TextBlock)((StackPanel)item.Value.Content).Children[1]).Text=exploration.Enabled?"Expand":"Start here";
        }
        nodeMenuRoot.Visibility=Visibility.Visible;UpdateNodeMenuPosition();QueueLabels();if(keyboard)nodeMenuButtons["focus"].Focus();return true;
    }
    void CloseNodeMenu(bool restoreFocus=false)
    {
        string? id=nodeMenuContext?.Id;nodeMenuContext=null;nodeMenuRoot.Visibility=Visibility.Collapsed;nodeMenuLeader.Visibility=Visibility.Collapsed;
        if(restoreFocus&&id is not null&&nodeButtons.TryGetValue(id,out var button))button.Focus();if(GraphLabelsLayer is not null)QueueLabels();
    }
    Rect NodeMenuExclusion()
    {
        if(nodeMenuContext is null||nodeMenuRoot.Visibility!=Visibility.Visible)return Rect.Empty;
        return nodeMenuRoot.TransformToAncestor((Visual)GraphCanvas.Parent).TransformBounds(new Rect(nodeMenuRoot.RenderSize));
    }
    void UpdateNodeMenuPosition()
    {
        if(nodeMenuContext is null)return;if(!NodeMenuValid(nodeMenuContext)){CloseNodeMenu();return;}
        double width=GraphViewport.ActualWidth,height=GraphViewport.ActualHeight;if(width<40||height<40){CloseNodeMenu();return;}
        // Scale with the graph: the annulus keeps the same proportion to its real target.
        // Only viewport clipping may move it away; zoom alone never introduces an offset.
        double clearance=guidanceVisible.Contains(nodeMenuContext.Id)?16:6;
        double desired=(nodeButtons[nodeMenuContext.Id].Width/2+clearance)/60*GraphScale.ScaleX;
        double scale=Math.Min(desired,Math.Min((width-16)/240,(height-16)/268));
        nodeMenuRoot.RenderTransform=new ScaleTransform(scale,scale);
        var point=graphPoints[nodeMenuContext.Id];var anchor=new Point(point.X*GraphScale.ScaleX+GraphTranslate.X,point.Y*GraphScale.ScaleY+GraphTranslate.Y);
        double left=Math.Clamp(anchor.X-120*scale,8,Math.Max(8,width-240*scale-8));
        double top=Math.Clamp(anchor.Y-120*scale,8,Math.Max(8,height-268*scale-8));
        Canvas.SetLeft(nodeMenuRoot,left);Canvas.SetTop(nodeMenuRoot,top);
        nodeMenuLeader.X1=anchor.X;nodeMenuLeader.Y1=anchor.Y;nodeMenuLeader.X2=left+120*scale;nodeMenuLeader.Y2=top+120*scale;nodeMenuLeader.Visibility=(anchor-new Point(nodeMenuLeader.X2,nodeMenuLeader.Y2)).Length>4?Visibility.Visible:Visibility.Collapsed;
    }
    bool ExecuteNodeMenuAction(string action)
    {
        var context=nodeMenuContext;if(context is null||!NodeMenuValid(context)){CloseNodeMenu();return false;}
        if(!nodeMenuButtons.TryGetValue(action,out var button)||!button.IsEnabled)return false;
        string id=context.Id;CloseNodeMenu();
        switch(action)
        {
            case "focus":FocusVisibleGraphNode(id);break;
            case "connections":ShowNodeConnections(id);break;
            case "expand":if(!exploration.Enabled){SelectNode(id);ProgressiveToggle.IsChecked=true;}else{ExploreNodeChoice.SelectedItem=id;ExploreNeighborsClick(this,new RoutedEventArgs());}break;
            case "full":ExploreFullClick(this,new RoutedEventArgs());break;
            case "collapse":ExploreNodeChoice.SelectedItem=id;ExploreCollapseClick(this,new RoutedEventArgs());break;
        }
        return true;
    }
    void InvalidateNodeConnections()
    {
        if(!showingNodeConnections)return;showingNodeConnections=false;
        Properties.Text="Visible connection view invalidated by graph/scope rebuild. Reopen Connections on a visible node. Selection is not evidence admission.";
        PropertyFields.Children.Clear();PropertyFields.Children.Add(FieldCard("VISIBLE CONNECTIONS",Properties.Text));
    }
    void ShowNodeConnections(string id)
    {
        SelectNode(id);
        ExploreNodeChoice.SelectedItem = exploration.Eligible.Contains(id) ? id : null;
        UpdateExplorationControls();
        showingNodeConnections=true;var edges=relationshipVisuals.Where(v=>v.Record.GetProperty("source").GetString()==id||v.Record.GetProperty("target").GetString()==id).ToArray();
        int incoming=edges.Count(v=>v.Record.GetProperty("target").GetString()==id),outgoing=edges.Count(v=>v.Record.GetProperty("source").GetString()==id);
        string summary=$"Node {id}\nVisible incoming: {incoming} · Visible outgoing: {outgoing}\nCurrently visible scope only; hidden connections are not shown. Selection is not evidence admission.";
        if(exploration.Enabled||GraphMode.SelectedIndex==1||CategoryFilter.SelectedIndex>0)summary+="\nPartial scope: current exploration/filter/Focus. Counts are not total known relationships.";
        if(edges.Length==0)summary+="\nNo relationships are visible in the current scope. This does not imply no relationships exist in the source graph.";
        Properties.Text=summary+"\n"+Properties.Text;PropertyFields.Children.Clear();PropertyFields.Children.Add(FieldCard("VISIBLE CONNECTIONS",summary));
        var snapshot=graph.GetRawText();string scope=NodeMenuScope();
        foreach(var edge in edges)
        {
            string key=edge.Key;string text=edge.Record.GetProperty("type").GetString()+"\n"+edge.Record.GetProperty("source").GetString()+" → "+edge.Record.GetProperty("target").GetString();
            var button=new Button{Content=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,FontSize=11},ToolTip=text,Padding=new Thickness(9,7,9,7),Margin=new Thickness(0,3,0,3),HorizontalContentAlignment=HorizontalAlignment.Left};AutomationProperties.SetName(button,"Inspect visible relationship "+text);
            button.Click+=(_,_)=>{if(graph.ValueKind!=JsonValueKind.Object||graph.GetRawText()!=snapshot||NodeMenuScope()!=scope)return;var current=relationshipVisuals.FirstOrDefault(v=>v.Key==key);showingNodeConnections=false;pendingConnectionAnchor=current is null?null:id;current?.Shape.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left){RoutedEvent=MouseLeftButtonDownEvent});};PropertyFields.Children.Add(button);
        }
    }
}
