using SmartQueue.Api.DTOs;

namespace SmartQueue.Api.Services
{
    public interface IQueueService
    {
        Task<CustomerResponse> AddAsync(CreateCustomerRequest request);
        Task<List<CustomerResponse>> GetWaitingAsync();
        Task<QueuePositionResponse> GetByIdAsync(int id);
        Task<CustomerResponse?> CallNextAsync();
        Task RemoveAsync(int id);
    }
}
