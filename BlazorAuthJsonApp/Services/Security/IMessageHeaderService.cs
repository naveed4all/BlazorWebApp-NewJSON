using BlazorAuthJsonApp.Models;

namespace BlazorAuthJsonApp.Services.Security
{
    public interface IMessageHeaderService
    {
        MessageHeader CreateRequestHeader(string source, string? correlationId = null);
        MessageHeader CreateLoginHeader();       
        string SerializeHeader(MessageHeader header);

        MessageHeader CreateUserCreationHeader();
       

    }
}
