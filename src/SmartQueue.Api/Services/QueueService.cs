using Microsoft.EntityFrameworkCore;
using SmartQueue.Api.Data;
using SmartQueue.Api.DTOs;
using SmartQueue.Api.Entities;
using SmartQueue.Api.Enums;
using SmartQueue.Api.Exceptions;

namespace SmartQueue.Api.Services
{
    public class QueueService : IQueueService
    {
        private readonly AppDbContext _context;

        public QueueService(AppDbContext context)
        {
            _context = context;
        }
        public async Task<CustomerResponse> AddAsync(CreateCustomerRequest request)
        {
            var customer = new Customer
            {
                Name = request.Name.Trim(),
                Status = Enums.CustomerStatus.Waiting,
                CreatedAt = DateTime.UtcNow
            };
            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();
            return new CustomerResponse
            {
                Id = customer.Id,
                Name = customer.Name,
                Status = customer.Status.ToString(),
                CreatedAt = customer.CreatedAt
            };
        }

        public async Task<CustomerResponse?> CallNextAsync()
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            await _context.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(1001);");
            var customer=await _context.Customers
                .Where(c => c.Status == CustomerStatus.Serving)
                .FirstOrDefaultAsync();
            if(customer!=null)
            {
                customer.Status = CustomerStatus.Completed;
                customer.CompletedAt = DateTime.UtcNow;
            }
            var nextCustomer=await _context.Customers
                .Where(c=>c.Status == CustomerStatus.Waiting)
                .OrderBy(c => c.CreatedAt)
                .ThenBy(c => c.Id)
                .FirstOrDefaultAsync();
            if(nextCustomer==null)
            {
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                return null;
            }
            nextCustomer.Status = CustomerStatus.Serving;
            nextCustomer.ServedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return new CustomerResponse
            {
                Id = nextCustomer.Id,
                Name = nextCustomer.Name,
                Status = nextCustomer.Status.ToString(),
                CreatedAt = nextCustomer.CreatedAt
            };


        }

        public async Task<QueuePositionResponse> GetByIdAsync(int id)
        {
            var customer = await _context.Customers.FindAsync(id);
            if(customer==null)
                throw new NotFoundException($"Customer with id {id} was not found.");
            int? position = null;
            if(customer.Status==CustomerStatus.Waiting)
            {
               var customerNum=await _context.Customers
                    .Where(c => c.Status == CustomerStatus.Waiting &&
                (c.CreatedAt < customer.CreatedAt || (c.CreatedAt == customer.CreatedAt && c.Id < customer.Id)))
                    .CountAsync();
                position = customerNum + 1;
            }
            return new QueuePositionResponse
            {
                Id = customer.Id,
                Name = customer.Name,
                Status = customer.Status.ToString(),
                Position = position
            };
        }

        public async Task<List<CustomerResponse>> GetWaitingAsync()
        {
            var customers = await _context.Customers
                .Where(c => c.Status == Enums.CustomerStatus.Waiting)
                .OrderBy(c => c.CreatedAt)
                .ThenBy(c => c.Id)
                .Select(c => new CustomerResponse
                {
                    Id = c.Id,
                    Name = c.Name,
                    Status = c.Status.ToString(),
                    CreatedAt = c.CreatedAt
                })
                .ToListAsync();
            return customers;
        }

        public async Task RemoveAsync(int id)
        {
            var customer=await _context.Customers.FindAsync(id);
            if(customer==null)
                throw new NotFoundException($"Customer with id {id} was not found.");
            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();

        }
    }
}
