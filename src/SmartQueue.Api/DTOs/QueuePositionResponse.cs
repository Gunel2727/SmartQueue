namespace SmartQueue.Api.DTOs
{
    public class QueuePositionResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int? Position { get; set; }
    }
}
