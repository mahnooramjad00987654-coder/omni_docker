using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OmniPOS.Api.Data;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
using OmniPOS.Api.Hubs;

namespace OmniPOS.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OfflineSyncController : ControllerBase
{
    private readonly OmniDbContext _dbContext;
    private readonly IHubContext<NotificationHub> _hubContext;

    public OfflineSyncController(OmniDbContext dbContext, IHubContext<NotificationHub> hubContext)
    {
        _dbContext = dbContext;
        _hubContext = hubContext;
    }

    [HttpPost("sync-orders")]
    public async Task<IActionResult> SyncOrders([FromBody] List<OrderSyncDto> localOrders)
    {
        var syncResults = new List<SyncResultDto>();
        foreach (var localOrder in localOrders)
        {
            var existingOrder = await _dbContext.Orders
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.OrderId == localOrder.OrderId);

            if (existingOrder == null)
            {
                var newOrder = new Order
                {
                    OrderId = localOrder.OrderId,
                    StaffId = localOrder.StaffId,
                    CustomerName = localOrder.CustomerName,
                    TableId = localOrder.TableId,
                    TotalAmount = localOrder.TotalAmount,
                    Status = localOrder.Status,
                    WorkflowStatus = localOrder.Status,
                    MetadataJson = localOrder.MetadataJson,
                    PendingAmendmentsJson = localOrder.PendingAmendmentsJson,
                    Notes = localOrder.Notes,
                    GuestCount = localOrder.GuestCount,
                    PaymentMethod = localOrder.PaymentMethod,
                    VectorClock = localOrder.VectorClock,
                    CreatedAt = localOrder.CreatedAt,
                    PaidAt = localOrder.PaidAt
                };
                _dbContext.Orders.Add(newOrder);
                syncResults.Add(new SyncResultDto { OrderId = localOrder.OrderId, Status = "Synchronized" });
            }
            else 
            {
                 syncResults.Add(new SyncResultDto { OrderId = localOrder.OrderId, Status = "AlreadyExists" });
            }
        }

        await _dbContext.SaveChangesAsync();
        return Ok(syncResults);
    }
}

public class OrderSyncDto
{
    [JsonPropertyName("orderId")]
    public Guid OrderId { get; set; }
    [JsonPropertyName("totalAmount")]
    public decimal TotalAmount { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
    [JsonPropertyName("metadataJson")]
    public string MetadataJson { get; set; } = "[]";
    [JsonPropertyName("pendingAmendmentsJson")]
    public string PendingAmendmentsJson { get; set; } = "[]";
    [JsonPropertyName("notes")]
    public string Notes { get; set; } = string.Empty;
    [JsonPropertyName("guestCount")]
    public int GuestCount { get; set; } = 1;
    [JsonPropertyName("paymentMethod")]
    public string PaymentMethod { get; set; } = string.Empty;
    [JsonPropertyName("vectorClock")]
    public string VectorClock { get; set; } = "{}";
    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }
    [JsonPropertyName("paidAt")]
    public DateTime? PaidAt { get; set; }
    [JsonPropertyName("customerName")]
    public string CustomerName { get; set; } = string.Empty;
    [JsonPropertyName("tableId")]
    public string TableId { get; set; } = string.Empty;
    [JsonPropertyName("staffId")]
    public Guid? StaffId { get; set; }
}

public class SyncResultDto
{
    [JsonPropertyName("orderId")]
    public Guid OrderId { get; set; }
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}
