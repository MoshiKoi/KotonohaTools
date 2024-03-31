using Microsoft.EntityFrameworkCore;

namespace Kotonoha.Data;

[Owned]
[Index(nameof(EntryId))]
public class EntryReading
{
    public int EntryReadingId { get; set; }
    public required string Reading { get; set; }
    public int? Pitch { get; set; }
    public int EntryId { get; set; }
    public Entry Entry { get; set; } = default!;
    public string? Restrict { get; set; }
}