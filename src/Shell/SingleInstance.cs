using System.IO.Pipes;

namespace FileRing.Shell;

/// <summary>
/// Keeps the app to a single instance. Explorer launches a copy per selected file: the extra ones
/// hand their file to the first and close at once.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private const int ConnectTimeout = 3000;

    /// <summary>Windows code for "any program", so the first copy's ID isn't needed.</summary>
    private const int AnyProcess = -1;

    private static readonly string Name = $"FileRing-{Environment.UserName}";

    /// <summary>How long to wait for the first copy to stop compressing and close.</summary>
    private static readonly TimeSpan ClosingTime = TimeSpan.FromSeconds(10);

    private readonly Mutex _mutex = new(false, $@"Local\{Name}");

    public SingleInstance() => IsFirst = BecomeFirst(TimeSpan.Zero);

    public bool IsFirst { get; private set; }

    /// <summary>Asks the running copy to close and waits: the installer replaces its files.</summary>
    public void CloseFirst()
    {
        if (IsFirst)
            return;

        SendToFirst([Registration.RemoveArgument]);
        IsFirst = BecomeFirst(ClosingTime);
    }

    /// <summary>
    /// ⚠️ Windows lets only the program the user launched come to the front, which is this copy.
    /// Without its permission, the first copy's window stayed behind the others.
    /// </summary>
    public static void SendToFirst(string[] arguments)
    {
        NativeMethods.AllowSetForegroundWindow(AnyProcess);

        using var pipe = new NamedPipeClientStream(".", Name, PipeDirection.Out);
        pipe.Connect(ConnectTimeout);

        using var writer = new StreamWriter(pipe);
        foreach (var argument in arguments)
            writer.WriteLine(argument);
    }

    /// <summary>
    /// Listens to other copies for as long as the app runs. <paramref name="onReceived"/> is called on
    /// the thread that started listening.
    /// </summary>
    public static async Task Listen(Action<string[]> onReceived)
    {
        while (true)
        {
            using var pipe = new NamedPipeServerStream(
                Name,
                PipeDirection.In,
                maxNumberOfServerInstances: 1,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly
            );
            await pipe.WaitForConnectionAsync();

            using var reader = new StreamReader(pipe);
            var message = await reader.ReadToEndAsync();
            onReceived(message.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        }
    }

    public void Dispose()
    {
        if (IsFirst)
            _mutex.ReleaseMutex();

        _mutex.Dispose();
    }

    private bool BecomeFirst(TimeSpan patience)
    {
        try
        {
            return _mutex.WaitOne(patience);
        }
        catch (AbandonedMutexException)
        {
            // The previous copy crashed without releasing the name: now we are first.
            return true;
        }
    }
}
