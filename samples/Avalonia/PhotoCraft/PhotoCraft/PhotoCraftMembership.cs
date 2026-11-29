using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace MvvmDialogs.Samples.PhotoCraft;

// Resolves canvas identities using one snapshot of the open tabs.
internal class PhotoCraftMembership(PhotoCraftSession session, JsonElement documents)
{
    private readonly int[] _indices = documents.ValueKind == JsonValueKind.Array
        ? documents.EnumerateArray().Select(document => document.GetProperty("index").GetInt32()).ToArray()
        : [];
    private readonly Dictionary<int, JsonElement> _inspected = [];

    // Gets the number of open tabs reported by the editor.
    internal int Count => _indices.Length;

    // Finds the canvas carrying the launcher's session marker.
    // The matching tab index and its inspected state.
    internal async Task<(int Index, JsonElement State)?> FindAsync(string marker, int preferredIndex)
    {
        if (_indices.Contains(preferredIndex))
        {
            var preferred = await InspectAsync(preferredIndex);
            if (HasMarker(preferred, marker))
            {
                return (preferredIndex, preferred);
            }
        }
        foreach (var index in _indices)
        {
            if (index != preferredIndex)
            {
                var state = await InspectAsync(index);
                if (HasMarker(state, marker))
                {
                    return (index, state);
                }
            }
        }
        return null;
    }

    // Checks for the private snapshot created with the canvas.
    internal static bool HasMarker(JsonElement state, string marker) =>
        state.TryGetProperty("snapshots", out var snapshots) && snapshots.ValueKind == JsonValueKind.Array &&
        snapshots.EnumerateArray().Any(snapshot =>
            snapshot.GetProperty("id").TryGetUInt64(out var id) && id != 0 &&
            snapshot.GetProperty("name").GetString() == marker);

    // Each index is inspected at most once for this membership snapshot.
    private async Task<JsonElement> InspectAsync(int index)
    {
        if (!_inspected.TryGetValue(index, out var state))
        {
            state = await session.ExecuteAsync(
                "document.inspect",
                new
                {
                    document = index
                });
            _inspected.Add(index, state);
        }
        return state;
    }
}
