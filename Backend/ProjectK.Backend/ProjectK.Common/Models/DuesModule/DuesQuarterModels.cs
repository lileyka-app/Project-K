namespace ProjectK.Common.Models.DuesModule;

/// <summary>A quarter's вкладка, split by where the money goes. The край part is last so a kurin without one reads as before.</summary>
public sealed record DuesAmountModel(decimal Stanytsia, decimal Kurin, decimal Group, decimal Krai = 0)
{
    public static DuesAmountModel Zero { get; } = new(0, 0, 0);

    public decimal Total => Stanytsia + Krai + Kurin + Group;

    /// <summary>What the гурток hands up to the kurin: everything but its own part.</summary>
    public decimal Up => Stanytsia + Krai + Kurin;
}

/// <summary>
/// A calendar quarter — the unit dues are charged in. Stored as one number, <see cref="Index"/>, so a
/// range of quarters is a range of integers and needs no date arithmetic in SQL.
/// </summary>
public readonly record struct DuesQuarterModel : IComparable<DuesQuarterModel>
{
    public DuesQuarterModel(int year, int number)
    {
        if (number is < 1 or > 4)
        {
            throw new ArgumentOutOfRangeException(nameof(number), number, "A quarter is numbered 1 to 4.");
        }

        Year = year;
        Number = number;
    }

    public int Year { get; }

    /// <summary>1 for January–March … 4 for October–December.</summary>
    public int Number { get; }

    /// <summary>What the database keeps: <c>Year * 4 + Number - 1</c>.</summary>
    public int Index => (Year * 4) + Number - 1;

    public static DuesQuarterModel FromIndex(int index) => new(index / 4, (index % 4) + 1);

    public static DuesQuarterModel Of(DateOnly date) => new(date.Year, ((date.Month - 1) / 3) + 1);

    public static DuesQuarterModel Of(DateTime date) => Of(DateOnly.FromDateTime(date));

    public DuesQuarterModel Next() => FromIndex(Index + 1);

    public DateOnly FirstDay => new(Year, ((Number - 1) * 3) + 1, 1);

    public int CompareTo(DuesQuarterModel other) => Index.CompareTo(other.Index);

    public static bool operator <(DuesQuarterModel left, DuesQuarterModel right) => left.Index < right.Index;
    public static bool operator >(DuesQuarterModel left, DuesQuarterModel right) => left.Index > right.Index;
    public static bool operator <=(DuesQuarterModel left, DuesQuarterModel right) => left.Index <= right.Index;
    public static bool operator >=(DuesQuarterModel left, DuesQuarterModel right) => left.Index >= right.Index;

    public override string ToString() => $"{Year}-Q{Number}";
}
