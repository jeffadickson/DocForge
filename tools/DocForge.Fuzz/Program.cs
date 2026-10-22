using System.Text;
using DocForge;
using SharpFuzz;

// NUL separates arguments so spaces and newlines remain part of individual values.
static void Exercise(Stream input)
{
    using var bytes = new MemoryStream();
    // Bound allocations even for replay or a misconfigured external engine.
    byte[] buffer = new byte[4096];
    while (true)
    {
        int count = input.Read(buffer, 0, (int)Math.Min(buffer.Length, 65537 - bytes.Length));
        if (count == 0) break;
        bytes.Write(buffer, 0, count);
        if (bytes.Length > 65536) return;
    }
    string text;
    try { text = new UTF8Encoding(false, true).GetString(bytes.ToArray()); }
    catch (DecoderFallbackException) { return; }
    string[] arguments = text.Length == 0 ? [] : text.Split('\0');
    try { _ = CommandLine.Parse(arguments); }
    catch (DocForgeException) { } // Documented rejection; every other exception is a crash.
}

if (args.Length >= 2 && args[0] == "--replay")
{
    foreach (string file in args.Skip(1))
    {
        using var input = File.OpenRead(file);
        Exercise(input);
        Console.WriteLine($"Replayed: {file}");
    }
}
else if (args.Length == 0)
    Fuzzer.OutOfProcess.Run((Stream input) => Exercise(input));
else
    throw new ArgumentException("Usage: DocForge.Fuzz [--replay FILE ...]");
