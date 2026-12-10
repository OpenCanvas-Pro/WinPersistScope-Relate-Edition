using System.Windows.Input;
namespace RelatePreview;

public sealed record ControlDescription(string Id,string Name,string Description,string Category,string Icon,string Interaction,string Keyboard,string Mouse,string Context,string Availability,string Handler,string Control="");

// Display metadata only. No executable delegates, remapping or persisted capabilities.
public static class ControlCatalog
{
    public static readonly IReadOnlyList<ControlDescription> Entries=Build().AsReadOnly();
    static List<ControlDescription> Build()
    {
        var list=new List<ControlDescription>();
        void Add(string id,string name,string description,string category,string handler,string control="",string key="",string mouse="",string context="Investigation Workspace",string availability="",string interaction="Action",string icon="◇")
            =>list.Add(new(id,name,description,category,icon,interaction,key,mouse,context,availability,handler,control));
        Add("smith.question","Ask SMITH question","Up to 1000 UTF-16 code units in the input, including line breaks. This is an input limit, not the Planner output-token budget.","SMITH Conversation","NaturalLanguagePanel",key:"Enter: send; Shift+Enter: newline",mouse:"Paste within the input limit",availability:"Admitted graph and existing runtime guards",interaction:"Text input");
        Add("app.sidebar","Toggle navigation","Expand or collapse the application sidebar.","Application Navigation","ToggleSidebar","NavToggle",context:"Application",icon:"☰");
        var pages=new[]{"Overview","Datasets","Investigation Workspace","Evidence Explorer","Settings","About"};
        for(int i=0;i<pages.Length;i++)Add("app.page."+i,pages[i],"Open the "+pages[i]+" page.","Application Navigation","Tabs.SelectedIndex",key:"Ctrl+"+(i+1),context:"Main window",interaction:"Navigation");
        Add("graph.zoom-in","Zoom in","Increase magnification around the viewport center.","Graph Navigation","ZoomIn","ToolbarZoomIn","+ / = / Num +",icon:"⊕");
        Add("graph.zoom-out","Zoom out","Decrease magnification around the viewport center.","Graph Navigation","ZoomOut","ToolbarZoomOut","− / Num −",icon:"⊖");
        Add("graph.fit","Fit to view","Fit the currently visible graph scope inside the canvas.","Graph Navigation","ResetGraph","ToolbarFit","F",icon:"⛶");
        Add("graph.reset","Reset layout","Recalculate positions and clear node selection in the current scope.","Graph Navigation","ResetLayout","ToolbarResetLayout","R",icon:"↻");
        Add("graph.expand","Expand / restore workspace","Expand the graph workspace or restore its normal arrangement. This does not restore evidence scope.","Graph Navigation","SetGraphExpanded","ToolbarExpand","F11",context:"Investigation Workspace outside text entry",icon:"⛶");
        Add("graph.restore","Restore graph view","Restore the saved view, or return to the full graph when no saved view exists. In expanded workspace, Esc restores workspace size first.","Graph Navigation","RestoreProductViewClick","ProductRestoreView","Esc",availability:"Scoped graph view; keyboard focus in graph; no active popup or investigation",icon:"↶");
        Add("graph.wheel","Zoom at pointer","Use the mouse wheel to change graph magnification at the pointer.","Graph Navigation","GraphWheel",mouse:"Mouse wheel",interaction:"Mouse gesture");
        Add("graph.pan","Pan graph","Move the canvas without changing evidence or topology.","Graph Navigation","GraphDown / GraphMove / GraphUp",mouse:"Drag empty canvas",interaction:"Mouse gesture");
        Add("graph.select","Select node","Select a visible node and inspect its recorded properties. Selection itself is not evidence.","Graph Exploration","SelectNode",mouse:"Click node",interaction:"Mouse gesture");
        Add("graph.drag","Move node","Drag a node to adjust its visual position, without modifying records.","Graph Exploration","GraphPointerDown / MoveDraggedNode",mouse:"Drag node",interaction:"Mouse gesture");
        Add("graph.node-menu","Node actions","Open the contextual node menu; each action retains its existing availability guards.","Graph Exploration","TryOpenNodeMenuKey",mouse:"Right-click node",key:"Shift+F10 / Menu",context:"Focused graph node",interaction:"Context menu");
        Add("graph.relationship","Inspect relationship","Inspect an exact recorded relationship and its properties.","Graph Exploration","DrawGraph.Inspect",mouse:"Click relationship",interaction:"Mouse gesture");
        Add("explore.progressive","Progressive exploration","Reveal eligible structural neighbors manually. Visual exploration is not an investigation.","Graph Exploration","ProgressiveChanged","ProgressiveToggle",interaction:"Toggle");
        foreach(var row in new[]{("start","Explore 1 hop","Choose an eligible root and reveal one hop.","ExploreStartClick"),("neighbors","Expand neighbors","Reveal eligible neighbors of the chosen node.","ExploreNeighborsClick"),("next","Next depth","Expand the next frontier of the current exploration.","ExploreNextClick"),("collapse","Collapse branch","Collapse the selected exploration branch.","ExploreCollapseClick"),("reset","Reset exploration","Return exploration to its root.","ExploreResetClick"),("full","Show full eligible graph","Turn off progressive exploration; existing scope and category filters still apply.","ExploreFullClick")})
            Add("explore."+row.Item1,row.Item2,row.Item3,"Graph Exploration",row.Item4,"Explore"+(row.Item1=="neighbors"?"Neighbors":char.ToUpperInvariant(row.Item1[0])+row.Item1[1..])+"Button",availability:"Explore panel; eligible root/frontier required as indicated by its controls");
        Add("layout.choice","Graph layout","Choose Organic, Radial or Hierarchical presentation; stored relationships are unchanged.","Graph Layout","LayoutChanged","GraphLayout",interaction:"Selector");
        Add("layout.center","Radial center","Choose a real visible center node for radial presentation.","Graph Layout","LayoutChanged","RadialCenter",interaction:"Selector");
        Add("layout.focus","Focus selected radially","Use the selected eligible node as radial center.","Graph Layout","FocusSelectedRadially","RadialFocusButton",availability:"Selected eligible node");
        Add("filter.groups","Structural groups","Choose Off, Structural Groups or Collection Sources. Collection Sources requires admitted context.","Structural Groups and Filters","GroupModeChanged","ClusterMode",interaction:"Selector");
        Add("filter.category","Category filter","Filter visible nodes by recorded category without changing evidence.","Structural Groups and Filters","FilterChanged","CategoryFilter",interaction:"Selector");
        Add("filter.scope","Graph scope","Choose Full Graph or Investigation Focus using current admitted evidence.","Structural Groups and Filters","FilterChanged","GraphMode",interaction:"Selector");
        Add("graph.background","Graph background","Choose a canvas background color. This changes presentation only.","Graph Layout","ToggleGraphBackground","BackgroundCurrent",interaction:"Selector");
        Add("priority.previous","Previous priority","Select the previous visible review priority or conflicting observation; no threat classification.","Evidence Investigation","PreviousPriorityClick","PriorityPrevious");
        Add("priority.next","Next priority","Select the next visible review priority or conflicting observation; no threat classification.","Evidence Investigation","NextPriorityClick","PriorityNext");
        Add("priority.focus","Focus selected priority","Center the selected visible priority without executing an investigation.","Evidence Investigation","FocusPriorityClick","PriorityFocus");
        Add("evidence.inspect","Inspect supporting evidence","Navigate to a linked recorded entity in the current admitted snapshot.","Evidence Investigation","NavigateEntity / SupportingLinks",availability:"Admitted evidence reference");
        Add("app.panel","Toggle investigation panel","Show or hide the inspector beside the canvas.","Application Navigation","TogglePanel");
        Add("smith.guided","Guided mode","Choose a canonical deterministic investigation; Ollama is not required.","Agent SMITH","SmithModeChanged",interaction:"Mode selector");
        Add("smith.ask","Ask SMITH mode","Ask a supported English question using the pinned local AI pipeline.","Agent SMITH","SmithModeChanged",interaction:"Mode selector");
        Add("smith.guided.run","Run guided investigation","Run the selected canonical question through the existing read-only pipeline.","Agent SMITH","InvestigateClick","InvestigateButton",availability:"Admitted graph and enabled Run control; explicit click required");
        Add("smith.submit","Submit question","Submit the composer question using the existing planning and governed read-only execution guards.","Agent SMITH","NaturalLanguagePanel.Plan",key:"Enter / Ctrl+Enter",context:"Ask SMITH composer",availability:"Nonempty question; no active request",icon:"➤");
        Add("smith.newline","Insert new line","Insert a line break without submitting the question.","Agent SMITH","TextBox.AcceptsReturn",key:"Shift+Enter",context:"Ask SMITH composer",interaction:"Text input",icon:"↵");
        Add("smith.cancel","Cancel investigation","Request cancellation explicitly. Lifecycle evidence must confirm worker termination.","Agent SMITH","RequestCancel / CancelClick",availability:"Active request; explicit Cancel button");
        foreach(var action in new[]{("highlight","Highlight evidence","Pulse only admitted evidence without changing scope or camera."),("center","Center evidence","Center admitted evidence while preserving contextual nodes."),("focus","Focus evidence","Isolate the admitted evidence scope; no fabricated relationships."),("restore","Restore previous view","Restore the prior graph view while preserving Ask SMITH and conversation.")})
            Add("smith."+action.Item1,action.Item2,action.Item3,"Agent SMITH","ApplyProductEvidence:"+action.Item1,availability:"Validated active answer and matching snapshot");
        Add("smith.support","Supporting evidence","Expand validated fact references attached to this answer.","Agent SMITH","Expander.IsExpanded",interaction:"Expander",availability:"Answer evidence available");
        Add("smith.details","Execution details","Expand the English display of execution diagnostics; original receipts remain unchanged.","Agent SMITH","Expander.IsExpanded",interaction:"Expander");
        Add("access.motion","Reduce motion","Pause Organic node physics and use a static evidence pulse. Existing priority halos follow the Windows animation preference.","Accessibility","MotionPreferenceChanged","ReduceMotion",interaction:"Toggle");
        Add("access.focus","Move keyboard focus","Move through enabled controls; Enter/Space activate focused native controls where applicable.","Accessibility","WPF keyboard navigation",key:"Tab / Shift+Tab",context:"Native controls",interaction:"Focus navigation");
        Add("engines.check","Check local environment","Explicitly inspect local engine versions and readiness. Does not generate a model answer.","Local Engines","CheckClick","SettingsCheckButton",context:"Local Engines settings",availability:"Enabled Check control; explicit click required");
        Add("details.collapse","Collapse details","Collapse the associated technical section and return keyboard focus to its header.","Accessibility","TechnicalDetails.Collapse",context:"Expanded technical section",interaction:"Action");
        return list;
    }
    public static IEnumerable<ControlDescription> Filter(string search,string category)=>Entries.Where(e=>(category=="All categories"||e.Category==category)&&string.Join(" ",e.Id,e.Name,e.Description,e.Category,e.Keyboard,e.Mouse,e.Context).Contains(search.Trim(),StringComparison.OrdinalIgnoreCase));
    internal static string? GraphKey(Key key,ModifierKeys modifiers)
    {
        if(modifiers==ModifierKeys.Shift&&key==Key.OemPlus)return "graph.zoom-in";
        if(modifiers!=ModifierKeys.None)return null;
        return key switch{Key.Add or Key.OemPlus=>"graph.zoom-in",Key.Subtract or Key.OemMinus=>"graph.zoom-out",Key.F=>"graph.fit",Key.R=>"graph.reset",Key.F11=>"graph.expand",Key.Escape=>"graph.restore",_=>null};
    }
}
