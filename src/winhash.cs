namespace CustomTools.Tools.Hash
{
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Collections.Generic;

public class Program
{
    public static void Main(string[] args)
    {
        try { Console.OutputEncoding = System.Text.Encoding.UTF8; } catch { }

        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("Advanced File Hash Calculator & Verifier");
            return;
        }

        string filePath = null;
        string dirPath = null;
        string targetHash = null;
        string selectAlgo = "ALL"; // Default: ALL

        // Parse Arguments
        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i];
            if (arg == "-f" && i + 1 < args.Length)
            {
                filePath = args[++i];
            }
            else if (arg == "-d" && i + 1 < args.Length)
            {
                dirPath = args[++i];
            }
            else if (arg == "-c" && i + 1 < args.Length)
            {
                targetHash = args[++i].Trim();
            }
            else if (arg == "-a" && i + 1 < args.Length)
            {
                selectAlgo = args[++i].ToUpper();
            }
        }

        // Display Banner
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("┌──────────────────────────────────────────────────────────────────────────────┐");
        Console.WriteLine("│                 Advanced File Hash & Verifier                  │");
        Console.WriteLine("│                 Created by mr.nath1nn (v" + AboutInfo.CurrentVersion + ")                 │");
        Console.WriteLine("└──────────────────────────────────────────────────────────────────────────────┘");
        Console.ResetColor();

        if (filePath == null && dirPath == null)
        {
            PrintHelp();
            return;
        }

        // Directory Mode
        if (dirPath != null)
        {
            if (!Directory.Exists(dirPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Error: Directory not found - " + dirPath);
                Console.ResetColor();
                return;
            }
            HashDirectory(dirPath, selectAlgo);
            return;
        }

        // File Mode
        if (filePath != null)
        {
            if (!File.Exists(filePath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Error: File not found - " + filePath);
                Console.ResetColor();
                return;
            }
            HashFile(filePath, selectAlgo, targetHash);
        }
    }

    static void HashFile(string path, string selectAlgo, string compareHash)
    {
        FileInfo fi = new FileInfo(path);
        Console.WriteLine(string.Format("File Target : {0}", fi.FullName));
        Console.WriteLine(string.Format("File Size   : {0:F2} MB ({1} bytes)", fi.Length / (1024.0 * 1024.0), fi.Length));
        Console.WriteLine();

        var hashes = new Dictionary<string, string>();
        
        // Initialize algorithms
        MD5 md5 = null;
        SHA1 sha1 = null;
        SHA256 sha256 = null;
        SHA512 sha512 = null;

        if (selectAlgo == "MD5" || selectAlgo == "ALL") md5 = MD5.Create();
        if (selectAlgo == "SHA1" || selectAlgo == "ALL") sha1 = SHA1.Create();
        if (selectAlgo == "SHA256" || selectAlgo == "ALL") sha256 = SHA256.Create();
        if (selectAlgo == "SHA512" || selectAlgo == "ALL") sha512 = SHA512.Create();

        try
        {
            // Stream-read file once to calculate all selected hashes simultaneously
            using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 65536))
            {
                byte[] buffer = new byte[65536];
                int read;
                while ((read = fs.Read(buffer, 0, buffer.Length)) > 0)
                {
                    if (md5 != null) md5.TransformBlock(buffer, 0, read, buffer, 0);
                    if (sha1 != null) sha1.TransformBlock(buffer, 0, read, buffer, 0);
                    if (sha256 != null) sha256.TransformBlock(buffer, 0, read, buffer, 0);
                    if (sha512 != null) sha512.TransformBlock(buffer, 0, read, buffer, 0);
                }
                
                // Finalize hashes
                if (md5 != null) { md5.TransformFinalBlock(buffer, 0, 0); hashes["MD5"] = HashToString(md5.Hash); }
                if (sha1 != null) { sha1.TransformFinalBlock(buffer, 0, 0); hashes["SHA-1"] = HashToString(sha1.Hash); }
                if (sha256 != null) { sha256.TransformFinalBlock(buffer, 0, 0); hashes["SHA-256"] = HashToString(sha256.Hash); }
                if (sha512 != null) { sha512.TransformFinalBlock(buffer, 0, 0); hashes["SHA-512"] = HashToString(sha512.Hash); }
            }

            // Print Table UI
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("Ã¢â€Å’Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€Â¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€Â");
            Console.WriteLine("Ã¢â€â€š Algorithm  Ã¢â€â€š Hash Checksum (Hexadecimal)                                      Ã¢â€â€š");
            Console.WriteLine("Ã¢â€Å“Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€Â¼Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€Â¤");
            Console.ResetColor();

            foreach (var kvp in hashes)
            {
                string displayHash = kvp.Value;
                // Wrap SHA-512 into multiple lines or show substring if too long for clean table formatting
                if (displayHash.Length > 64)
                {
                    Console.WriteLine(string.Format("Ã¢â€â€š {0,-10} Ã¢â€â€š {1,-64} Ã¢â€â€š", kvp.Key, displayHash.Substring(0, 64)));
                    Console.WriteLine(string.Format("Ã¢â€â€š            Ã¢â€â€š {0,-64} Ã¢â€â€š", displayHash.Substring(64)));
                }
                else
                {
                    Console.WriteLine(string.Format("Ã¢â€â€š {0,-10} Ã¢â€â€š {1,-64} Ã¢â€â€š", kvp.Key, displayHash));
                }
            }

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("Ã¢â€â€Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€Â´Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€Ëœ");
            Console.ResetColor();
            Console.WriteLine();

            // Compare Hash Verification UI
            if (compareHash != null)
            {
                bool matched = false;
                string matchedAlgo = "";
                foreach (var kvp in hashes)
                {
                    if (kvp.Value.Equals(compareHash, StringComparison.OrdinalIgnoreCase))
                    {
                        matched = true;
                        matchedAlgo = kvp.Key;
                        break;
                    }
                }

                if (matched)
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("Ã¢â€Å’Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€Â");
                    Console.WriteLine("Ã¢â€â€š [Ã¢Å“â€œ] STATUS: VERIFICATION MATCH                                 Ã¢â€â€š");
                    Console.WriteLine(string.Format("Ã¢â€â€š Target hash matches the calculated {0,-27} Ã¢â€â€š", matchedAlgo));
                    Console.WriteLine("Ã¢â€â€Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€Ëœ");
                }
                else
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Ã¢â€Å’Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€Â");
                    Console.WriteLine("Ã¢â€â€š [Ã¢Å“â€”] STATUS: VERIFICATION MISMATCH                              Ã¢â€â€š");
                    Console.WriteLine("Ã¢â€â€š None of the calculated hashes match the target input.          Ã¢â€â€š");
                    Console.WriteLine("Ã¢â€â€Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€â‚¬Ã¢â€Ëœ");
                }
                Console.ResetColor();
                Console.WriteLine();
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error calculating hashes: " + ex.Message);
            Console.ResetColor();
        }
        finally
        {
            if (md5 != null) md5.Dispose();
            if (sha1 != null) sha1.Dispose();
            if (sha256 != null) sha256.Dispose();
            if (sha512 != null) sha512.Dispose();
        }
    }

    static void HashDirectory(string path, string selectAlgo)
    {
        string[] files = Directory.GetFiles(path);
        Console.WriteLine(string.Format("Scanning directory: {0} ({1} files)\n", Path.GetFullPath(path), files.Length));

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(string.Format("Ã¢â€â€š {0,-20} Ã¢â€â€š {1,-10} Ã¢â€â€š {2}", "File Name", "Algorithm", "Hash Value"));
        Console.WriteLine(new string('-', 80));
        Console.ResetColor();

        foreach (string file in files)
        {
            try
            {
                string hash = "";
                string displayAlgo = selectAlgo == "ALL" ? "SHA-256" : selectAlgo;
                
                using (FileStream fs = File.OpenRead(file))
                {
                    if (displayAlgo == "MD5") hash = HashToString(MD5.Create().ComputeHash(fs));
                    else if (displayAlgo == "SHA1") hash = HashToString(SHA1.Create().ComputeHash(fs));
                    else if (displayAlgo == "SHA512") hash = HashToString(SHA512.Create().ComputeHash(fs));
                    else
                    {
                        displayAlgo = "SHA-256";
                        hash = HashToString(SHA256.Create().ComputeHash(fs));
                    }
                }

                string name = Path.GetFileName(file);
                if (name.Length > 20) name = name.Substring(0, 17) + "...";
                Console.WriteLine(string.Format("Ã¢â€â€š {0,-20} Ã¢â€â€š {1,-10} Ã¢â€â€š {2}", name, displayAlgo, hash.Substring(0, Math.Min(hash.Length, 42)) + "..."));
            }
            catch
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(string.Format("Ã¢â€â€š {0,-20} Ã¢â€â€š FAILED     Ã¢â€â€š Error reading file.", Path.GetFileName(file)));
                Console.ResetColor();
            }
        }
    }

    static string HashToString(byte[] bytes)
    {
        StringBuilder sb = new StringBuilder();
        foreach (byte b in bytes)
        {
            sb.Append(b.ToString("x2"));
        }
        return sb.ToString();
    }

    static void PrintHelp()
    {
        Console.WriteLine("Usage: winhash -f <file_path> [-a <algorithm>] [-c <target_hash>]");
        Console.WriteLine("       hash -d <directory_path> [-a <algorithm>]");
        Console.WriteLine("\nOptions:");
        Console.WriteLine("  -f <file>     Calculate hash for a specific file");
        Console.WriteLine("  -d <dir>      Calculate hash for all files in a directory");
        Console.WriteLine("  -a <algo>     Specify algorithm: MD5, SHA1, SHA256, SHA512 (default is ALL)");
        Console.WriteLine("  -c <hash>     Compare calculated hash against this target string");
        Console.WriteLine("  --info, -v    Show version and author details");
    }
}

}
