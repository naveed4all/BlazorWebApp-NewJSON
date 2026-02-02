namespace BlazorAuthJsonApp.Helpers
{
    public class FormStateManager
    {
        private Dictionary<string, object> _formState = new();

        public void SaveState(string key, object value)
        {
            _formState[key] = value;
        }

        public object GetState(string key)
        {
            return _formState.ContainsKey(key) ? _formState[key] : null;
        }

        public void ClearState()
        {
            _formState.Clear();
        }
    }
}
