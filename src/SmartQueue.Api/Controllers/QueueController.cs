using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SmartQueue.Api.DTOs;
using SmartQueue.Api.Services;

namespace SmartQueue.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class QueueController : ControllerBase
    {
        private readonly IQueueService _queueService;

        public QueueController(IQueueService queueService)
        {
            _queueService = queueService;
        }

        [HttpPost]
        public async Task<IActionResult> AddCustomer([FromBody] CreateCustomerRequest request)
        {
            var customer = await _queueService.AddAsync(request);
            return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
        }

        [HttpGet]
        public async Task<IActionResult> GetWaitingCustomers()
        {
            var customers = await _queueService.GetWaitingAsync();
            return Ok(customers);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var customer = await _queueService.GetByIdAsync(id);
            return Ok(customer);
        }

        [HttpPost("next")]
        public async Task<IActionResult> CallNext()
        {
            var customer = await _queueService.CallNextAsync();
            if(customer == null)
            {
                return NotFound(new ProblemDetails { Status = StatusCodes.Status404NotFound, Title = "Not Found", Detail = "No customers waiting in the queue." });
            }
            return Ok(customer);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _queueService.RemoveAsync(id);
           
            return NoContent();
        }
    }
}
