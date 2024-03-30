using System.ComponentModel.DataAnnotations.Schema;

namespace Kotonoha.Data;

public class Entry
{
    public int EntryId { get; set; }

    [InverseProperty(nameof(EntryForm.Entry))]
    public required List<EntryForm> Forms { get; set; }

    [InverseProperty(nameof(EntryReading.Entry))]
    public required List<EntryReading> Readings { get; set; }

    [InverseProperty(nameof(Subentry.Entry))]
    public required List<Subentry> Subentries { get; set; }
}