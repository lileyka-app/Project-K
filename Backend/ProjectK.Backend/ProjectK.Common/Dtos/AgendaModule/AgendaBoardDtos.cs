using System.Text.Json.Serialization;
using ProjectK.Common.Enums.AgendaModule;

namespace ProjectK.Common.Dtos.AgendaModule;

/// <summary>A page of the archive, newest first, and how long the kurin keeps it.</summary>
public sealed record AgendaArchivePageDto
{
    public required int Total { get; set; }
    public required List<AgendaItemDto> Items { get; set; }
    public required AgendaArchivePolicyDto Policy { get; set; }
}

/// <summary>A kurin's archive rules; an empty period switches that step off.</summary>
public sealed record AgendaArchivePolicyDto
{
    public required int? AutoArchiveAfterDays { get; set; }
    public required int? PurgeAfterDays { get; set; }
}

public sealed record AgendaBoardColumnDto
{
    public required AgendaItemStatus Status { get; set; }

    /// <summary>How many tasks the column holds under the filter — the «Завантажити ще» counts against it.</summary>
    public required int Total { get; set; }

    public required List<AgendaItemDto> Items { get; set; }
}

/// <summary>The board, one page per column, and the targets its filter can offer.</summary>
public sealed record AgendaBoardDto
{
    public required List<AgendaBoardColumnDto> Columns { get; set; }
    public required List<AgendaBoardTargetDto> Targets { get; set; }
}

public sealed record AgendaBoardTargetDto
{
    public required AgendaTargetType TargetType { get; set; }
    public required Guid TargetKey { get; set; }
    public required string Label { get; set; }
}

/// <summary>Body for archiving a task (true) or taking it back (false).</summary>
public sealed record SetAgendaArchivedRequest([property: JsonRequired] bool Archived);
