namespace TradingDesk.Core;

/// <summary>Tracks signed positions and their average cost.</summary>
public sealed class PositionBook
{
    private readonly Dictionary<string, Position> _positions = new(StringComparer.OrdinalIgnoreCase);

    public PositionBook(IEnumerable<Position>? initial = null)
    {
        foreach (var position in initial ?? [])
        {
            _positions[position.Symbol] = position;
        }
    }

    /// <summary>Positions with a non-zero quantity, ordered by symbol.</summary>
    public IReadOnlyList<Position> Open =>
        _positions.Values.Where(p => p.Quantity != 0).OrderBy(p => p.Symbol, StringComparer.Ordinal).ToList();

    public int QuantityOf(string symbol) => _positions.TryGetValue(symbol, out var p) ? p.Quantity : 0;

    /// <summary>Applies a fill. Side is +1 for buy and -1 for sell.</summary>
    public void Apply(string symbol, int side, int quantity, decimal price)
    {
        if (side is not (1 or -1)) throw new ArgumentOutOfRangeException(nameof(side), "Side must be 1 (buy) or -1 (sell).");
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        if (price <= 0m) throw new ArgumentOutOfRangeException(nameof(price), "Price must be positive.");

        var current = _positions.TryGetValue(symbol, out var existing) ? existing : new Position(symbol, 0, price);
        var newQuantity = current.Quantity + side * quantity;

        decimal cost;
        if (current.Quantity == 0 || Math.Sign(current.Quantity) == side)
        {
            // Opening or adding to a position: weighted average cost.
            var held = Math.Abs(current.Quantity);
            cost = (held * current.AverageCost + quantity * price) / (held + quantity);
        }
        else if (newQuantity != 0 && Math.Sign(newQuantity) != Math.Sign(current.Quantity))
        {
            // Flipped from long to short or the reverse: the remainder was opened at this price.
            cost = price;
        }
        else
        {
            // Reduced or closed: average cost of what remains is unchanged.
            cost = current.AverageCost;
        }

        _positions[symbol] = new Position(symbol, newQuantity, cost);
    }

    public decimal GrossExposure(IReadOnlyDictionary<string, decimal> prices) =>
        _positions.Values.Sum(p => Math.Abs(p.Quantity) * PriceOf(prices, p));

    public decimal UnrealizedPnl(IReadOnlyDictionary<string, decimal> prices) =>
        _positions.Values.Sum(p => (PriceOf(prices, p) - p.AverageCost) * p.Quantity);

    private static decimal PriceOf(IReadOnlyDictionary<string, decimal> prices, Position p) =>
        prices.TryGetValue(p.Symbol, out var price) ? price : p.AverageCost;
}
