namespace CustomTools.Tools.ClipFind
{
using System;
using System.Text.RegularExpressions;
using System.Windows.Forms;

public class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v"))
        {
            AboutInfo.Print("ClipFind - Clipboard Text Finder Tool");
            return;
        }

        if (args.Length == 0)
        {
            Console.WriteLine("Usage: winclipfind [options] <pattern>");
            Console.WriteLine("Options:");
            Console.WriteLine("  -i    Ignore case");
            Console.WriteLine("  -v    Show version and author details");
            return;
        }

        string pattern = args[args.Length - 1];
        bool ignoreCase = false;

        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-i") ignoreCase = true;
        }

        try
        {
            if (!Clipboard.ContainsText())
            {
                Console.WriteLine("No text found in clipboard.");
                return;
            }

            string clipText = Clipboard.GetText();
            string[] lines = clipText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);

            RegexOptions options = ignoreCase ? RegexOptions.IgnoreCase : RegexOptions.None;
            int matchCount = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (Regex.IsMatch(line, pattern, options, TimeSpan.FromSeconds(2)))
                {
                    matchCount++;
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    Console.Write(string.Format("[Line {0}]: ", i + 1));
                    Console.ResetColor();

                    MatchCollection matches = Regex.Matches(line, pattern, options, TimeSpan.FromSeconds(2));
                    int lastIdx = 0;
                    foreach (Match m in matches)
                    {
                        Console.Write(line.Substring(lastIdx, m.Index - lastIdx));
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.Write(m.Value);
                        Console.ResetColor();
                        lastIdx = m.Index + m.Length;
                    }
                    Console.WriteLine(line.Substring(lastIdx));
                }
            }

            if (matchCount == 0)
            {
                Console.WriteLine("No matches found.");
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine("Error: " + ex.Message);
            Console.ResetColor();
        }
    }
}

}
