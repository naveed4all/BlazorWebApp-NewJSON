using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace BlazorAuthJsonApp.Models
{
    public class LoginRequest
    {
        [JsonPropertyName("messageHeader")]
        public MessageHeader MessageHeader { get; set; } = new();

        [JsonPropertyName("userCredentials")]
        public UserCredentials UserCredentials { get; set; } = new();
    }

    public class MessageHeader
    {
        [JsonPropertyName("messageId")]
        public string MessageId { get; set; } = Guid.NewGuid().ToString();

        [JsonPropertyName("messageTimeStamp")]
        public DateTime MessageTimeStamp { get; set; } = DateTime.UtcNow;

        [JsonPropertyName("source")]
        public string Source { get; set; } = "blazor-client";
        [JsonPropertyName("totalrecords")]
        public int? TotalRecords { get; set; }


        [JsonPropertyName("correlationId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? CorrelationId { get; set; }

        [JsonPropertyName("priority")]
        public MessagePriority? Priority { get; set; }

        [JsonPropertyName("sorting")]
        public SortingInfo? Sorting { get; set; }

        [JsonPropertyName("metadata")]
        public string? Metadata { get; set; }
    }

    public sealed class MessagePriority
    {
        [JsonPropertyName("messagePriorityId")]
        public int MessagePriorityId { get; set; }
        [JsonPropertyName("code")]
        public string? Code { get; set; }
        [JsonPropertyName("description")]
        public string? Description { get; set; }
        [JsonPropertyName("isActive")]
        public bool IsActive { get; set; }
    }

    public sealed class SortingInfo
    {
        [JsonPropertyName("field")]
        public string? Field { get; set; }
        [JsonPropertyName("order")]
        public SortOrder? Order { get; set; }
        [JsonPropertyName("nulls")]
        public int? Nulls { get; set; }
    }

    public sealed class SortOrder
    {
        [JsonPropertyName("code")]
        public string? Code { get; set; }
        [JsonPropertyName("description")]
        public string? Description { get; set; }
    }

    public class UserCredentials
    {
        [JsonPropertyName("username")]
        [Required(ErrorMessage = "User name is required")]
        [StringLength(100, ErrorMessage = "User name cannot exceed 100 characters")]
        public string UserName { get; set; } = string.Empty;

        [JsonPropertyName("password")]
        [Required(ErrorMessage = "Password is required")]
        [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
        public string Password { get; set; } = string.Empty;

        [JsonPropertyName("terminalId")]
        [Required(ErrorMessage = "Terminal ID is required")]
        [StringLength(50, ErrorMessage = "Terminal ID cannot exceed 50 characters")]
        public string TerminalId { get; set; } = string.Empty;
    }
}

