using Microsoft.EntityFrameworkCore;

namespace Kotonoha.Data;

[Owned]
[Index(nameof(EntryId))]
public class EntryForm
{
    public int EntryFormId { get; set; }
    public required string Form { get; set; }
    public int EntryId { get; set; }
    public Entry Entry { get; set; } = default!;
}