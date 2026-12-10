using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
namespace RelatePreview;
internal static class TooltipLifecycle
{
    static readonly ConditionalWeakTable<Window,Session> sessions=new();static bool registered;
    internal static FrameworkElement? HeaderTarget(TabItem item)
    {
        item.ApplyTemplate();return item.Header as FrameworkElement??item.Template?.FindName("InspectorHeaderTarget",item) as FrameworkElement??item.Template?.FindName("ModeHeaderTarget",item) as FrameworkElement;
    }
    internal static void Install(Window window)
    {
        // ToolTipOpening uses Direct routing. A window-level routed handler cannot observe child owners.
        if(!registered){registered=true;EventManager.RegisterClassHandler(typeof(FrameworkElement),ToolTipService.ToolTipOpeningEvent,new ToolTipEventHandler((sender,e)=>{if(sender is FrameworkElement owner&&Window.GetWindow(owner) is Window w&&sessions.TryGetValue(w,out var session))session.Open(owner,e);}),true);}
        sessions.GetValue(window,w=>new Session(w));
    }
    sealed class Session
    {
        ToolTip? current;Action? cleanup;
        internal Session(Window window)
        {
            window.AddHandler(Selector.SelectionChangedEvent,new SelectionChangedEventHandler((_,_)=>Close()));
            window.AddHandler(ButtonBase.ClickEvent,new RoutedEventHandler((_,_)=>Close()));
            window.SizeChanged+=(_,_)=>Close();window.Deactivated+=(_,_)=>Close();window.Closed+=(_,_)=>Close();
        }
        void Close(){var tip=current;current=null;if(tip is not null)tip.IsOpen=false;cleanup?.Invoke();cleanup=null;}
        internal void Open(FrameworkElement owner,ToolTipEventArgs e)
        {
            var target=owner is TabItem tab?HeaderTarget(tab):owner;if(target is null)return;
            if(owner is TabItem item&&!target.IsMouseOver&&!new Rect(target.RenderSize).Contains(Mouse.GetPosition(target))&&!(item.IsKeyboardFocused&&InputManager.Current.MostRecentInputDevice is null or KeyboardDevice)){e.Handled=true;return;}
            Close();var tip=owner.ToolTip as ToolTip??new ToolTip{Content=owner.ToolTip};
            if(owner.ToolTip is not ToolTip)owner.SetCurrentValue(FrameworkElement.ToolTipProperty,tip);
            tip.SetResourceReference(FrameworkElement.StyleProperty,typeof(ToolTip));
            tip.PlacementTarget=target;tip.Placement=PlacementMode.Bottom;tip.HorizontalOffset=0;tip.VerticalOffset=4;
            // Preserve ToolTipService control of capture and dismissal; no independent popup capture.
            tip.StaysOpen=true;ToolTipService.SetPlacementTarget(owner,target);ToolTipService.SetPlacement(owner,PlacementMode.Bottom);current=tip;
            MouseEventHandler leave=(_,_)=>tip.IsOpen=false;RoutedEventHandler unload=(_,_)=>tip.IsOpen=false;target.MouseLeave+=leave;owner.Unloaded+=unload;
            RoutedEventHandler? closed=null;closed=(_,_)=>{target.MouseLeave-=leave;owner.Unloaded-=unload;tip.Closed-=closed;if(ReferenceEquals(current,tip)){current=null;cleanup=null;}};
            cleanup=()=>{target.MouseLeave-=leave;owner.Unloaded-=unload;tip.Closed-=closed;};tip.Closed+=closed;
        }
    }
}
