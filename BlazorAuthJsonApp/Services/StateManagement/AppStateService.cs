using BlazorAuthJsonApp.Models.BlazorJsonSchemaAuth.Models;
using System.Collections.Concurrent;

namespace BlazorAuthJsonApp.Services.StateManagement
{
    public class AppStateService : IAppStateService
    {
        private User _currentUser;
        private bool _isAuthenticated;
        private readonly ConcurrentDictionary<string, object> _state = new();
        private readonly ConcurrentDictionary<string, List<Action<object>>> _listeners = new();

        private readonly ConcurrentDictionary<string, object> _dataStore = new();

        public User CurrentUser => _currentUser;
        public bool IsAuthenticated => _isAuthenticated;

        public event Action OnStateChanged;

        public void SetUser(User user)
        {
            _currentUser = user;
            NotifyStateChanged();
        }

        public void ClearUser()
        {
            _currentUser = null;
            NotifyStateChanged();
        }

        public void SetAuthenticationState(bool isAuthenticated)
        {
            _isAuthenticated = isAuthenticated;
            NotifyStateChanged();
        }

        public void ClearAuthenticationState()
        {
            _isAuthenticated = false;
            NotifyStateChanged();
        }

        public T GetData<T>(string key)
        {
            return _dataStore.TryGetValue(key, out var value) ? (T)value : default;
        }

        public void SetData<T>(string key, T value)
        {
            _dataStore[key] = value;
            NotifyStateChanged();
        }

        private void NotifyStateChanged()
        {
            OnStateChanged?.Invoke();
        }




        public void SetState<T>(string key, T value)
        {
            _state[key] = value;
            NotifyListeners(key, value);
            OnStateChanged?.Invoke();
        }

        public T GetState<T>(string key, T defaultValue = default)
        {
            return _state.TryGetValue(key, out var value) ? (T)value : defaultValue;
        }

        public void Subscribe(string key, Action<object> callback)
        {
            _listeners.AddOrUpdate(key,
                new List<Action<object>> { callback },
                (k, list) => { list.Add(callback); return list; });
        }

        private void NotifyListeners(string key, object value)
        {
            if (_listeners.TryGetValue(key, out var listeners))
            {
                foreach (var listener in listeners)
                {
                    listener.Invoke(value);
                }
            }
        }
    }
}
