using SmartQueue.Api.Enums;

namespace SmartQueue.Api.Entities
{
    public class Customer
    {
        public int Id { get; set; }
        public string Name { get; set; }= string.Empty;
        public DateTime CreatedAt { get; set; }=DateTime.UtcNow;
        public CustomerStatus Status { get; set; }=CustomerStatus.Waiting;
        public DateTime? ServedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
