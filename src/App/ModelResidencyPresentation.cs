using System.Text.Json;
namespace RelatePreview;

// Pure presentation: no transport, timestamps, timers, state mutation or admission decisions.
public static class ModelResidencyPresentation
{
    public static (string Title,string Description) Current(string state,string explanation,bool stale,bool uncertain)
    {
        if(stale && state=="Model residency not verified" && !uncertain)
            return ("Model residency — not recently verified","The last residency observation is no longer current. This does not establish that the model has been unloaded.");
        return ("Current model residency · "+state,explanation+(uncertain?" External completion remains uncertain; model-assisted requests are blocked for this session.":""));
    }
    public static string LastPreparation(JsonElement diagnostic)
    {
        if(diagnostic.TryGetProperty("status",out var status)&&status.ValueKind==JsonValueKind.String&&status.GetString()=="NO_PRELOAD_COMPATIBLE")
            return "Compatible resident model detected. No additional preload was required. This describes the previous preparation operation.";
        return "Historical preparation diagnostic available below. It does not establish current model residency.";
    }
}
