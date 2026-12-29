using System;
namespace ECricket {
    /// Lightweight static event hub decoupling simulation, presentation and UI.
    public static class EventBus {
        public static event Action<string, string> Toast;           // (title, body)
        public static event Action OnSaveCompleted;
        public static event Action OnDatabaseReady;
        public static event Action OnSettingsChanged;

        public static void RaiseToast(string title, string body) { Toast?.Invoke(title, body); }
        public static void RaiseSaveCompleted() { OnSaveCompleted?.Invoke(); }
        public static void RaiseDatabaseReady() { OnDatabaseReady?.Invoke(); }
        public static void RaiseSettingsChanged() { OnSettingsChanged?.Invoke(); }
    }
}
