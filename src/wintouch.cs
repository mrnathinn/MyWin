using System;
using System.IO;
using System.Globalization;
using System.Collections.Generic;

namespace CustomTools.Tools.Touch
{
    public class Program
    {
        public static void Main(string[] args)
        {
            if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
            {
                AboutInfo.Print("Touch - File Timestamp Utility");
                return;
            }

            bool noCreate = false;
            bool accessOnly = false;
            bool modifyOnly = false;
            DateTime targetTime = DateTime.Now;
            string referenceFile = null;
            bool showHelp = false;

            List<string> filePaths = new List<string>();

            // Parse Arguments
            for (int i = 0; i < args.Length; i++)
            {
                string arg = args[i];

                if (arg == "-h" || arg == "--help")
                {
                    showHelp = true;
                }
                else if (arg == "-c" || arg == "--no-create")
                {
                    noCreate = true;
                }
                else if (arg == "-a" || arg == "--access")
                {
                    accessOnly = true;
                }
                else if (arg == "-m" || arg == "--modify")
                {
                    modifyOnly = true;
                }
                else if (arg == "-d" || arg == "--date")
                {
                    if (i + 1 < args.Length)
                    {
                        string dateStr = args[++i];
                        if (!DateTime.TryParse(dateStr, CultureInfo.InvariantCulture, DateTimeStyles.None, out targetTime))
                        {
                            if (!DateTime.TryParse(dateStr, out targetTime))
                            {
                                PrintError(string.Format("Invalid date format: '{0}'. Use 'YYYY-MM-DD HH:MM:SS'.", dateStr));
                                return;
                            }
                        }
                    }
                    else
                    {
                        PrintError("Option -d/--date requires a date value.");
                        return;
                    }
                }
                else if (arg == "-r" || arg == "--reference")
                {
                    if (i + 1 < args.Length)
                    {
                        referenceFile = args[++i];
                    }
                    else
                    {
                        PrintError("Option -r/--reference requires a reference file path.");
                        return;
                    }
                }
                else
                {
                    filePaths.Add(arg);
                }
            }

            if (showHelp || (filePaths.Count == 0 && args.Length == 0))
            {
                PrintHelp();
                return;
            }

            if (filePaths.Count == 0)
            {
                PrintError("No file path specified.");
                return;
            }

            // Reference file logic
            if (referenceFile != null)
            {
                try
                {
                    FileInfo refInfo = new FileInfo(referenceFile);
                    if (!refInfo.Exists)
                    {
                        PrintError(string.Format("Reference file not found: '{0}'", referenceFile));
                        return;
                    }
                    targetTime = refInfo.LastWriteTime;
                }
                catch (Exception ex)
                {
                    PrintError("Failed to read reference file: " + ex.Message);
                    return;
                }
            }

            // Process Files
            foreach (string path in filePaths)
            {
                try
                {
                    FileInfo fileInfo = new FileInfo(path);

                    if (!fileInfo.Exists)
                    {
                        if (noCreate) continue;

                        // Auto-create directory
                        if (fileInfo.Directory != null && !fileInfo.Directory.Exists)
                        {
                            fileInfo.Directory.Create();
                        }

                        using (fileInfo.Create()) { }
                        
                        fileInfo.LastWriteTime = targetTime;
                        fileInfo.LastAccessTime = targetTime;

                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write("CREATED  ");
                        Console.ResetColor();
                        Console.WriteLine(fileInfo.FullName);
                    }
                    else
                    {
                        if (!accessOnly) fileInfo.LastWriteTime = targetTime;
                        if (!modifyOnly) fileInfo.LastAccessTime = targetTime;

                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.Write("UPDATED  ");
                        Console.ResetColor();
                        Console.WriteLine(fileInfo.FullName);
                    }
                }
                catch (Exception ex)
                {
                    PrintError(string.Format("Failed to process '{0}': {1}", path, ex.Message));
                }
            }
        }

        static void PrintError(string message)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine("Error: " + message);
            Console.ResetColor();
        }

        static void PrintHelp()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("C# Touch Utility v1.1 (Advanced)");
            Console.WriteLine("================================");
            Console.ResetColor();
            Console.WriteLine("Usage: wintouch [OPTIONS] <file1> <file2> ...");
            Console.WriteLine("\nOptions:");
            Console.WriteLine("  -h, --help            Show this help screen");
            Console.WriteLine("  -c, --no-create       Do not create any files");
            Console.WriteLine("  -a, --access          Change access time only");
            Console.WriteLine("  -m, --modify          Change modification time only");
            Console.WriteLine("  -d, --date <string>   Use specified date/time instead of current time");
            Console.WriteLine("                        (e.g., \"2026-06-04 12:00:00\")");
            Console.WriteLine("  -r, --reference <ref> Use times of the reference file");
            Console.WriteLine();
        }
    }
}
