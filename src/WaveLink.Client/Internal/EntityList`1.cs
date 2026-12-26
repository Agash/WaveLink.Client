using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace WaveLink.Client.Internal;

/// <summary>
/// The things of one kind, kept as Wave Link sent them. A change names only what is new, so it is laid over what is
/// known and the whole is read again.
/// </summary>
/// <typeparam name="T">The type of the things.</typeparam>
/// <param name="type">How to read one.</param>
/// <param name="parts">The property whose entries change one by one, if there is one.</param>
/// <param name="kept">The property that lists leave out and that stays as it was, if there is one.</param>
internal sealed class EntityList<T>(JsonTypeInfo<T> type, string? parts = null, string? kept = null)
    where T : class
{
    private List<JsonObject> _entities = [];

    /// <summary>Takes a whole list.</summary>
    public IReadOnlyList<T> Replace(JsonNode? list)
    {
        List<JsonObject> entities = [.. Objects(list)];
        foreach (JsonObject entity in entities)
        {
            if (
                kept is not null
                && !entity.ContainsKey(kept)
                && Find(_entities, entity)?[kept] is { } value
            )
            {
                entity[kept] = value.DeepClone();
            }
        }

        IReadOnlyList<T> all = [.. entities.Select(Read)];
        _entities = entities;
        return all;
    }

    /// <summary>Takes a change of one thing.</summary>
    /// <returns>The whole thing and the whole list, or null when it is not in the list.</returns>
    public (T Changed, IReadOnlyList<T> All)? Change(JsonObject change)
    {
        if (Find(_entities, change) is not { } known)
        {
            return null;
        }

        Overlay(known, change);
        return (Read(known), [.. _entities.Select(Read)]);
    }

    private static IEnumerable<JsonObject> Objects(JsonNode? list) =>
        list is JsonArray array
            ? array.Select(entry =>
                entry?.DeepClone() as JsonObject
                ?? throw new JsonException("An entry is no object.")
            )
            : throw new JsonException("The list is missing.");

    private static JsonObject? Find(IEnumerable<JsonObject> entities, JsonObject sought) =>
        entities.FirstOrDefault(entity => JsonNode.DeepEquals(entity["id"], sought["id"]));

    private T Read(JsonObject entity) =>
        entity.Deserialize(type) ?? throw new JsonException("An entry is null.");

    private void Overlay(JsonObject known, JsonObject change)
    {
        foreach ((string name, JsonNode? value) in change)
        {
            if (value is JsonObject changedObject && known[name] is JsonObject knownObject)
            {
                Overlay(knownObject, changedObject);
            }
            else if (name.Equals(parts, StringComparison.Ordinal) && known[name] is JsonArray all)
            {
                OverlayParts(all, value);
            }
            else
            {
                known[name] = value?.DeepClone();
            }
        }
    }

    private void OverlayParts(JsonArray known, JsonNode? changes)
    {
        foreach (JsonObject change in Objects(changes))
        {
            if (Find(known.OfType<JsonObject>(), change) is { } part)
            {
                Overlay(part, change);
            }
            else
            {
                known.Add((JsonNode)change);
            }
        }
    }
}
