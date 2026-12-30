using System.IO.Pipes;

using FileRing.Core;

namespace FileRing.Shell;

/// <summary>Tells the library in Explorer what to put in the right-click menu.</summary>
public static class MenuServer
{
    /// <summary>Listens for as long as the app runs.</summary>
    public static async Task Listen()
    {
        while (true)
        {
            var pipe = new NamedPipeServerStream(
                MenuProtocol.PipeName,
                PipeDirection.InOut,
                NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly
            );
            await pipe.WaitForConnectionAsync();

            // No await: while a big file is read, the user may have clicked another one.
            _ = Answer(pipe);
        }
    }

    private static async Task Answer(NamedPipeServerStream pipe)
    {
        try
        {
            using (pipe)
            {
                using var reader = new StreamReader(pipe, leaveOpen: true);
                var paths = new List<string>();
                while (await reader.ReadLineAsync() is { Length: > 0 } path)
                    paths.Add(path);

                var lines = await MenuText.ForPaths(paths);

                using var writer = new StreamWriter(pipe, leaveOpen: true);
                foreach (var line in lines)
                    await writer.WriteLineAsync(line);
            }
        }
        catch (IOException error)
        {
            // Explorer gave up and closed the menu: nobody needs the reply now.
            Log.Write($"right-click menu: {error.Message}");
        }
    }
}
