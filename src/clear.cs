namespace CustomTools.Tools.Clear
{
    using System;

    public class Program
    {
        public static void Main(string[] args)
        {
            if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
            {
                AboutInfo.Print("Clear Screen Utility");
                return;
            }

            try
            {
                Console.Clear();
            }
            catch { }
        }
    }
}
