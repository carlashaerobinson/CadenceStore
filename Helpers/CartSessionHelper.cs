using System.Text.Json;

namespace CadenceStore.Helpers;

public record CartEntry(int ProductId, int Quantity);

public static class CartSessionHelper
{
    private const string SessionKey = "CadenceCart";

    public static List<CartEntry> GetEntries(ISession session)
    {
        var json = session.GetString(SessionKey);
        if (string.IsNullOrWhiteSpace(json)) return new();

        try
        {
            return JsonSerializer.Deserialize<List<CartEntry>>(json) ?? new();
        }
        catch (JsonException)
        {
            return new();
        }
    }

    public static void SaveEntries(ISession session, List<CartEntry> entries)
    {
        if (entries.Count == 0)
        {
            session.Remove(SessionKey);
            return;
        }

        session.SetString(SessionKey, JsonSerializer.Serialize(entries));
    }

    public static int GetTotalCount(ISession session) =>
        GetEntries(session).Sum(e => e.Quantity);

    public static void AddItem(List<CartEntry> entries, int productId, int maxStock)
    {
        if (maxStock <= 0) return;

        var idx = entries.FindIndex(e => e.ProductId == productId);
        if (idx >= 0)
        {
            var nextQty = Math.Min(entries[idx].Quantity + 1, maxStock);
            entries[idx] = entries[idx] with { Quantity = nextQty };
        }
        else
        {
            entries.Add(new CartEntry(productId, 1));
        }
    }
}
