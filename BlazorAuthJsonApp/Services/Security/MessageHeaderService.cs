using BlazorAuthJsonApp.Models;
using System.Text.Json;

namespace BlazorAuthJsonApp.Services.Security
{
    public class MessageHeaderService : IMessageHeaderService
    {
        private readonly IConfiguration _config;
        private readonly string _defaultSource;

        public MessageHeaderService(IConfiguration config)
        {
            _config = config;
            _defaultSource = _config["MessageHeader:Source"] ?? "string";
        }

        public MessageHeader CreateRequestHeader(string source, string? correlationId = null)
        {
            return new MessageHeader
            {
                MessageId = "3fa85f64-5717-4562-b3fc-2c963f66afa6",
                MessageTimeStamp = DateTime.UtcNow,
                TotalRecords = 1,
                Source = source
            };
        }

        public MessageHeader CreateLoginHeader()
        {
            return new MessageHeader
            {
                MessageId = "3fa85f64-5717-4562-b3fc-2c963f66afa6" ?? Guid.NewGuid().ToString(),
                CorrelationId = "3fa85f64-5717-4562-b3fc-2c963f66afa6" ?? Guid.NewGuid().ToString(),
                MessageTimeStamp = DateTime.UtcNow,
                Source = "string",
                TotalRecords = 0,
                Priority = new MessagePriority
                {
                    MessagePriorityId = 0,
                    Code = "string",
                    Description = "string",
                    IsActive = true
                },
                Sorting = new SortingInfo
                {
                    Field = "string",
                    Order = new SortOrder
                    {
                        Code = "string",
                        Description = "string"
                    },
                    Nulls = 0
                },
                Metadata = "string"
            };
        }


        public MessageHeader CreateUserCreationHeader()
        {
            return new MessageHeader
            {
                MessageId = "3fa85f64-5717-4562-b3fc-2c963f66afa6",
                MessageTimeStamp = DateTime.UtcNow,
                Source = _defaultSource,
                TotalRecords = 1               
            };
        }
        public string SerializeHeader(MessageHeader header)
        {
            return JsonSerializer.Serialize(header, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            });
        }
    }
}
