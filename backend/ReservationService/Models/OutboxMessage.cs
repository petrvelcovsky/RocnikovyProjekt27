using System.ComponentModel.DataAnnotations;

namespace ReservationService.Models;

// Událost čekající na odeslání do RabbitMQ (Outbox pattern)
public class OutboxMessage
{
    public int ID { get; set; }

    [MaxLength(100)]
    public string EventType { get; set; } = "";

    public string Payload { get; set; } = "";   // JSON
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }  // null = ještě neodesláno
}