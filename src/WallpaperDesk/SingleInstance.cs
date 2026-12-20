using System.Security.Principal;

namespace WallpaperDesk;

internal sealed class SingleInstance : IDisposable
{
    private readonly Mutex mutex;
    private readonly EventWaitHandle activation;
    private readonly RegisteredWaitHandle listener;

    private SingleInstance(Mutex mutex, EventWaitHandle activation, Action activate)
    {
        this.mutex = mutex;
        this.activation = activation;
        listener = ThreadPool.RegisterWaitForSingleObject(activation, (_, _) => activate(), null, Timeout.Infinite, false);
    }

    internal static string CurrentUserScope
    {
        get
        {
            using var identity = WindowsIdentity.GetCurrent();
            return @"Local\WallpaperDesk." + identity.User?.Value;
        }
    }

    internal static SingleInstance? Acquire(string scope, bool activateExisting, Action activate)
    {
        // Make activation available before any caller can observe an owned mutex.
        var activation = new EventWaitHandle(false, EventResetMode.AutoReset, scope + ".activate");
        Mutex? mutex = null;
        bool ownsMutex = false;
        bool handedOff = false;
        try
        {
            mutex = new Mutex(false, scope + ".instance");
            try { ownsMutex = mutex.WaitOne(0); }
            catch (AbandonedMutexException) { ownsMutex = true; }
            if (ownsMutex)
            {
                var instance = new SingleInstance(mutex, activation, activate);
                handedOff = true;
                return instance;
            }
            if (activateExisting)
                activation.Set();
            return null;
        }
        finally
        {
            if (!handedOff)
            {
                if (ownsMutex)
                    mutex?.ReleaseMutex();
                mutex?.Dispose();
                activation.Dispose();
            }
        }
    }

    public void Dispose()
    {
        listener.Unregister(null);
        activation.Dispose();
        mutex.ReleaseMutex();
        mutex.Dispose();
    }
}
