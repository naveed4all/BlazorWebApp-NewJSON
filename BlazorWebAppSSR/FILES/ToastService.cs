using System;
using System.Collections.Generic;

namespace BlazorWebApp.Services;

public class ToastMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Message { get; set; } = string.Empty;
    public ToastType Type { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public enum ToastType
{
    Success,
    Error,
    Warning,
    Info
}

public class ToastService
{
    private List<ToastMessage> _toasts = new();
    public event Action? OnToastAdded;
    public event Action? OnToastRemoved;

    public IReadOnlyList<ToastMessage> Toasts => _toasts.AsReadOnly();

    public void ShowToast(string message, ToastType type = ToastType.Info)
    {
        var toast = new ToastMessage { Message = message, Type = type };
        _toasts.Add(toast);
        OnToastAdded?.Invoke();

        // Auto-remove after 4 seconds
        _ = Task.Delay(4000).ContinueWith(_ =>
        {
            _toasts.Remove(toast);
            OnToastRemoved?.Invoke();
        });
    }

    public void RemoveToast(string toastId)
    {
        var toast = _toasts.FirstOrDefault(t => t.Id == toastId);
        if (toast != null)
        {
            _toasts.Remove(toast);
            OnToastRemoved?.Invoke();
        }
    }
}