namespace HashProcessor.Data.Contracts;

public class HashMessage
{
    public Guid MessageId { get; set; }
    public required string Sha1 { get; set; }
    public DateOnly Date { get; set; }
}
