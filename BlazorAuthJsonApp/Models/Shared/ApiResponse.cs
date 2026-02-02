namespace BlazorAuthJsonApp.Models.Shared
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public T? Data { get; set; }
        public string? ErrorMessage { get; set; }
        public int StatusCode { get; set; }
        public Dictionary<string, List<string>>? ValidationErrors { get; set; }
        public string? RawResponse { get; set; }
        public string? TraceId { get; set; }
    }
}
