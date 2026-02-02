using System.Text.Json.Serialization;

namespace BlazorWebApp.Helpers
{    
    public class SuccessResponse
    {
      //  [JsonPropertyName("user")]
       // public UserObject User { get; set; }
    }

    // ErrorResponse.cs
    public class ErrorResponse
    {
      //  [JsonPropertyName("apiErrors")]
      //  public List<ApiError> ApiErrors { get; set; }

      //  [JsonPropertyName("validationErrors")]
      //  public List<ValidationError> ValidationErrors { get; set; }
    }

    // MessageHeader.cs (for HTTP headers)
    public class MessageHeader
    {
        [JsonPropertyName("messageId")]
        public string MessageId { get; set; }

        [JsonPropertyName("messageTimeStamp")]
        public DateTime MessageTimeStamp { get; set; }

        [JsonPropertyName("correlationId")]
        public string CorrelationId { get; set; }

        [JsonPropertyName("totalRecords")]
        public int TotalRecords { get; set; }

        [JsonPropertyName("source")]
        public string Source { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; }
    }
}
