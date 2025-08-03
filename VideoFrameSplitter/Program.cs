
using VideoFrameSplitter.Services;

var videoExts = new[] { ".mp4" };
var imgExts   = new[] { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff" };

//
// var diff = ImageDiff.CreateDiffImage(
//     """C:\Users\MAXIMDESK\Videos\Captures\test\test_00001.jpg""",
//     """C:\Users\MAXIMDESK\Videos\Captures\test\test_00207.jpg"""
// );
// Console.WriteLine($"Diff saved at: {diff}");
// Environment.Exit(1);

// Show help if no args or help flag provided
if (args.Length == 0 || args.Contains("-h") || args.Contains("--help"))
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  VideoFrameSplitter -f <video.mp4> [-d <diffImage>]");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  -f, --file    Path to the MP4 file (required)");
    Console.WriteLine("  -d, --diff    Path to an image to diff against (optional)");
    return;
}

string? filePath      = null;
string? diffImagePath = null;

// Parse arguments
for (int i = 0; i < args.Length; i++)
{
    var current = args[i];
    var next    = i + 1 < args.Length ? args[i + 1]?.Trim('"') : null;

    switch ((current, next))
    {
        case ("-f" or "--file", not null):
            if (!File.Exists(next))
            {
                Console.Error.WriteLine($"Error: Video not found: {next}");
                Environment.Exit(1);
            }
            if (!videoExts.Contains(Path.GetExtension(next), StringComparer.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine($"Error: Must be an MP4: {next}");
                Environment.Exit(1);
            }
            filePath = next;
            i++;
            break;

        case ("-d" or "--diff", not null):
            if (!File.Exists(next))
            {
                Console.Error.WriteLine($"Error: Diff image not found: {next}");
                Environment.Exit(1);
            }
            if (!imgExts.Contains(Path.GetExtension(next), StringComparer.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine($"Error: Unsupported image format: {next}");
                Environment.Exit(1);
            }
            diffImagePath = next;
            i++;
            break;

        default:
            Console.Error.WriteLine($"Warning: Unknown or incomplete argument '{current}'");
            break;
    }
}

// Ensure required file path is set
if (filePath is null)
{
    Console.Error.WriteLine("Error: You must specify an MP4 file with -f or --file.");
    Environment.Exit(1);
}

// Execute splitting
try
{
    Console.WriteLine($"Processing file: {filePath}");
    var splitter = await VideoSplitter.CreateAsync(filePath).ConfigureAwait(false);

    if (diffImagePath is not null)
    {
        Console.WriteLine($"Generating frame diffs against: {diffImagePath}");
        await splitter.SplitInFramesDiffFromImageAsync(diffImagePath).ConfigureAwait(false);
        Console.WriteLine("Diff frames complete.");
    }
    else
    {
        Console.WriteLine("Extracting raw frames...");
        await splitter.SplitInFramesAsync().ConfigureAwait(false);
        Console.WriteLine("Frame extraction complete.");
    }

    Console.WriteLine($"Output folder: {splitter.FileRootFolderPath}");
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Fatal error: {ex.Message}");
    Environment.Exit(1);
}


