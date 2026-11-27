namespace ProjectK.Common.Dtos.DuesModule;

public sealed record GroupDuesRateDto
{
    public required QuarterDto FromQuarter { get; init; }
    public required decimal GroupShare { get; init; }
}

public sealed record KurinDuesRateDto
{
    public required QuarterDto FromQuarter { get; init; }

    /// <summary>The tag the rate is for, in a kurin without гуртки; null for everyone else.</summary>
    public required Guid? TagKey { get; init; }

    /// <summary>The kurin's статті, in the order it set them. The amounts below are their totals.</summary>
    public required IReadOnlyList<DuesArticleDto> Articles { get; init; }

    public required decimal StanytsiaFull { get; init; }
    public required decimal StanytsiaReduced { get; init; }
    public required decimal KurinShare { get; init; }
    public required decimal KurinReduced { get; init; }
    public required decimal KraiFull { get; init; }
    public required decimal KraiReduced { get; init; }
}

/// <summary>The гурток's part of the вкладка, from a quarter on.</summary>
public sealed class SetGroupDuesRateRequest
{
    public QuarterRequest FromQuarter { get; set; } = new();
    public decimal GroupShare { get; set; }
}

/// <summary>
/// The kurin's статті of the вкладка, from a quarter on, for the whole kurin.
/// <para>
/// A client that does not know статті yet leaves <see cref="Articles"/> out and sends the three
/// amounts instead; they become a «Станиця» and a «Курінь» стаття.
/// </para>
/// </summary>
public sealed class SetKurinDuesRateRequest
{
    public QuarterRequest FromQuarter { get; set; } = new();
    /// <summary>The tag the rate is for, in a kurin without гуртки; null for everyone else.</summary>
    public Guid? TagKey { get; set; }
    public List<DuesArticleRequest>? Articles { get; set; }
    public decimal StanytsiaFull { get; set; }
    public decimal StanytsiaReduced { get; set; }
    public decimal KurinShare { get; set; }
}
