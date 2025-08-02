string?  filePath = null;

for (int i = 0; i < args.Length; i++)
{
    var current = args[i];
    var next    = i + 1 < args.Length ? args[i + 1] : null;

    switch (current, next)
    {
        case ("-f" or "--file", not null):
            // Validate that the path exists
            if (!File.Exists(next))
            {
                Console.Error.WriteLine($"Error: File not found: {next}");
            }
            // Validate that it's an MP4
            // TODO: validate properly next not just by extension
            else if (!string.Equals(Path.GetExtension(next), ".mp4", StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine($"Error: File is not an MP4: {next}");
            }
            else
            {
                filePath = next;
                i++; // consume the filename token
            }
            break;
        
        default:
            Console.Error.WriteLine($"Warning: Unknown argument '{current}'");
            break;
    }
}

if (filePath is not null)
{
    Console.WriteLine($"Processing MP4 file: {filePath}");
    // TODO: break it down into frames
}
else
{
    Console.Error.WriteLine("No valid MP4 file specified.");
}



