namespace HashProcessor.Data.Entities;

public class HashEntry
{
    public long Id { get; set; }
    public DateOnly Date { get; set; }
    public required string Sha1 { get; set; }
    public Guid MessageId { get; set; }
}
