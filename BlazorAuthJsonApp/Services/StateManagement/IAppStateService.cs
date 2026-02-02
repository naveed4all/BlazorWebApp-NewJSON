using BlazorAuthJsonApp.Models.BlazorJsonSchemaAuth.Models;

namespace BlazorAuthJsonApp.Services.StateManagement
{
    public interface IAppStateService
    {
        User CurrentUser { get; }
        bool IsAuthenticated { get; }
        event Action OnStateChanged;

        void SetUser(User user);
        void ClearUser();
        void SetAuthenticationState(bool isAuthenticated);
        void ClearAuthenticationState();
        T GetData<T>(string key);
        void SetData<T>(string key, T value);
    }
}
