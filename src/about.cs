using System;

namespace CustomTools
{
    public static class AboutInfo
    {
        public const string CurrentVersion = "1.0.0-beta";
        public const string AuthorPseudonym = "mr.nath1nn";
        public const string CopyrightHolder = "mr.nath1nn";

        public static void Print(string toolName)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine(toolName);
            Console.WriteLine("Author    : " + AuthorPseudonym);
            Console.WriteLine("Version   : " + CurrentVersion);
            Console.WriteLine("Copyright : (C) 2026 " + CopyrightHolder + ". All rights reserved.");
            Console.ResetColor();
        }
    }
}
