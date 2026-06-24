namespace CustomTools.Tools.Crypt
{
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

public class Program
{
    public static void Main(string[] args)
    {
        if (args.Length > 0 && (args[0] == "--info" || args[0] == "-v" || args[0] == "-i"))
        {
            AboutInfo.Print("Military-Grade File Locker & Shredder");
            return;
        }

        if (args.Length < 3 || (args[0] != "-e" && args[0] != "-d" && args[0] != "-ec" && args[0] != "-dc"))
        {
            PrintHelp();
            return;
        }

        string mode = args[0];
        string filePath = args[1];
        string password = args[2];

        try
        {
            if (mode == "-e")
            {
                EncryptFile(filePath, password);
            }
            else if (mode == "-d")
            {
                DecryptFile(filePath, password);
            }
            else if (mode == "-ec")
            {
                EncryptFileCustom(filePath, password);
            }
            else if (mode == "-dc")
            {
                DecryptFileCustom(filePath, password);
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Error: " + ex.Message);
            Console.ResetColor();
        }
    }

    static void EncryptFile(string filePath, string password)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Target file not found: " + filePath);
        }

        string outPath = filePath + ".locked";
        byte[] salt = GenerateRandomBytes(16);
        
        using (var deriveBytes = new Rfc2898DeriveBytes(password, salt, 100000))
        {
            byte[] key = deriveBytes.GetBytes(32);
            byte[] iv = deriveBytes.GetBytes(16);
            byte[] hmacKey = deriveBytes.GetBytes(32);

            using (var aes = Aes.Create())
            {
                aes.Key = key;
                aes.IV = iv;

                using (var fsOut = new FileStream(outPath, FileMode.Create, FileAccess.Write))
                {
                    fsOut.Write(salt, 0, salt.Length);

                    using (var cryptoStream = new CryptoStream(fsOut, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    {
                        using (var fsIn = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                        {
                            byte[] buffer = new byte[4096];
                            int read;
                            while ((read = fsIn.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                cryptoStream.Write(buffer, 0, read);
                            }
                        }
                    }
                }
            }

            // Calculate and append HMAC-SHA256
            using (var hmac = new HMACSHA256(hmacKey))
            {
                byte[] hmacVal;
                using (var fsOutRead = new FileStream(outPath, FileMode.Open, FileAccess.Read))
                {
                    hmacVal = hmac.ComputeHash(fsOutRead);
                }
                using (var fsAppend = new FileStream(outPath, FileMode.Append, FileAccess.Write))
                {
                    fsAppend.Write(hmacVal, 0, hmacVal.Length);
                }
            }
        }

        ShredFile(filePath);
        File.Delete(filePath);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("SUCCESS: File encrypted and original shredded successfully.");
        Console.WriteLine("Output: " + outPath);
        Console.ResetColor();
    }

    static void DecryptFile(string filePath, string password)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Target file not found: " + filePath);
        }

        if (!filePath.EndsWith(".locked"))
        {
            throw new ArgumentException("File is not a .locked file.");
        }

        string outPath = filePath.Substring(0, filePath.Length - ".locked".Length);
        byte[] salt = new byte[16];

        FileInfo fi = new FileInfo(filePath);
        if (fi.Length < 16 + 32)
        {
            throw new InvalidDataException("Encrypted file is too short.");
        }

        using (var fsIn = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        {
            int saltRead = fsIn.Read(salt, 0, salt.Length);
            if (saltRead != salt.Length)
            {
                throw new InvalidDataException("Invalid encrypted file format.");
            }
        }

        using (var deriveBytes = new Rfc2898DeriveBytes(password, salt, 100000))
        {
            byte[] key = deriveBytes.GetBytes(32);
            byte[] iv = deriveBytes.GetBytes(16);
            byte[] hmacKey = deriveBytes.GetBytes(32);

            // Verify HMAC-SHA256 first
            using (var hmac = new HMACSHA256(hmacKey))
            {
                byte[] calculatedHmac;
                byte[] expectedHmac = new byte[32];

                using (var fsIn = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    fsIn.Seek(-32, SeekOrigin.End);
                    fsIn.Read(expectedHmac, 0, 32);

                    fsIn.Seek(0, SeekOrigin.Begin);
                    long bytesToRead = fi.Length - 32;
                    byte[] buffer = new byte[4096];
                    long totalRead = 0;
                    while (totalRead < bytesToRead)
                    {
                        int toRead = (int)Math.Min(buffer.Length, bytesToRead - totalRead);
                        int read = fsIn.Read(buffer, 0, toRead);
                        if (read <= 0) break;
                        
                        hmac.TransformBlock(buffer, 0, read, buffer, 0);
                        totalRead += read;
                    }
                    hmac.TransformFinalBlock(buffer, 0, 0);
                    calculatedHmac = hmac.Hash;
                }

                if (!CryptographicEquals(expectedHmac, calculatedHmac))
                {
                    throw new CryptographicException("Integrity check failed: The file has been modified or incorrect password.");
                }
            }

            // Perform decryption using LimitedStream to avoid reading trailing HMAC
            using (var fsIn = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                fsIn.Seek(16, SeekOrigin.Begin); // Skip salt
                long ciphertextLength = fi.Length - 16 - 32;

                using (var limitedStream = new LimitedStream(fsIn, ciphertextLength))
                {
                    using (var aes = Aes.Create())
                    {
                        aes.Key = key;
                        aes.IV = iv;

                        using (var cryptoStream = new CryptoStream(limitedStream, aes.CreateDecryptor(), CryptoStreamMode.Read))
                        {
                            using (var fsOut = new FileStream(outPath, FileMode.Create, FileAccess.Write))
                            {
                                byte[] buffer = new byte[4096];
                                int read;
                                while ((read = cryptoStream.Read(buffer, 0, buffer.Length)) > 0)
                                {
                                    fsOut.Write(buffer, 0, read);
                                }
                            }
                        }
                    }
                }
            }
        }

        File.Delete(filePath);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("SUCCESS: File decrypted successfully.");
        Console.WriteLine("Output: " + outPath);
        Console.ResetColor();
    }

    static void EncryptFileCustom(string filePath, string password)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Target file not found: " + filePath);
        }

        string outPath = filePath + ".custom";
        byte[] salt = GenerateRandomBytes(16);

        // Derive key and hmacKey
        byte[] key;
        byte[] hmacKey;
        using (var sha256 = SHA256.Create())
        {
            byte[] pwdBytes = Encoding.UTF8.GetBytes(password);
            byte[] pwdSalt = new byte[pwdBytes.Length + salt.Length];
            Buffer.BlockCopy(pwdBytes, 0, pwdSalt, 0, pwdBytes.Length);
            Buffer.BlockCopy(salt, 0, pwdSalt, pwdBytes.Length, salt.Length);
            key = sha256.ComputeHash(pwdSalt);

            byte[] hmacSalt = Encoding.UTF8.GetBytes("hmac");
            byte[] keyHmac = new byte[key.Length + hmacSalt.Length];
            Buffer.BlockCopy(key, 0, keyHmac, 0, key.Length);
            Buffer.BlockCopy(hmacSalt, 0, keyHmac, key.Length, hmacSalt.Length);
            hmacKey = sha256.ComputeHash(keyHmac);
        }

        using (var fsOut = new FileStream(outPath, FileMode.Create, FileAccess.Write))
        {
            fsOut.Write(salt, 0, salt.Length);

            using (var fsIn = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                byte[] buffer = new byte[4096];
                int read;
                ulong blockIndex = 0;

                using (var sha256 = SHA256.Create())
                {
                    while ((read = fsIn.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        XorStream(buffer, read, key, blockIndex, sha256);
                        fsOut.Write(buffer, 0, read);
                        blockIndex += (ulong)read;
                    }
                }
            }
        }

        // Calculate and append HMAC-SHA256 of the ciphertext (including salt)
        using (var hmac = new HMACSHA256(hmacKey))
        {
            byte[] hmacVal;
            using (var fsOutRead = new FileStream(outPath, FileMode.Open, FileAccess.Read))
            {
                hmacVal = hmac.ComputeHash(fsOutRead);
            }
            using (var fsAppend = new FileStream(outPath, FileMode.Append, FileAccess.Write))
            {
                fsAppend.Write(hmacVal, 0, hmacVal.Length);
            }
        }

        ShredFile(filePath);
        File.Delete(filePath);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("SUCCESS: File encrypted with Custom XOR stream cipher and original shredded successfully.");
        Console.WriteLine("Output: " + outPath);
        Console.ResetColor();
    }

    static void DecryptFileCustom(string filePath, string password)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("Target file not found: " + filePath);
        }

        if (!filePath.EndsWith(".custom"))
        {
            throw new ArgumentException("File is not a .custom file.");
        }

        string outPath = filePath.Substring(0, filePath.Length - ".custom".Length);
        byte[] salt = new byte[16];

        FileInfo fi = new FileInfo(filePath);
        if (fi.Length < 16 + 32)
        {
            throw new InvalidDataException("Encrypted file is too short.");
        }

        using (var fsIn = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        {
            int saltRead = fsIn.Read(salt, 0, salt.Length);
            if (saltRead != salt.Length)
            {
                throw new InvalidDataException("Invalid encrypted file format.");
            }
        }

        // Derive key and hmacKey
        byte[] key;
        byte[] hmacKey;
        using (var sha256 = SHA256.Create())
        {
            byte[] pwdBytes = Encoding.UTF8.GetBytes(password);
            byte[] pwdSalt = new byte[pwdBytes.Length + salt.Length];
            Buffer.BlockCopy(pwdBytes, 0, pwdSalt, 0, pwdBytes.Length);
            Buffer.BlockCopy(salt, 0, pwdSalt, pwdBytes.Length, salt.Length);
            key = sha256.ComputeHash(pwdSalt);

            byte[] hmacSalt = Encoding.UTF8.GetBytes("hmac");
            byte[] keyHmac = new byte[key.Length + hmacSalt.Length];
            Buffer.BlockCopy(key, 0, keyHmac, 0, key.Length);
            Buffer.BlockCopy(hmacSalt, 0, keyHmac, key.Length, hmacSalt.Length);
            hmacKey = sha256.ComputeHash(keyHmac);
        }

        // Verify HMAC-SHA256 first
        using (var hmac = new HMACSHA256(hmacKey))
        {
            byte[] calculatedHmac;
            byte[] expectedHmac = new byte[32];

            using (var fsIn = new FileStream(filePath, FileMode.Open, FileAccess.Read))
            {
                fsIn.Seek(-32, SeekOrigin.End);
                fsIn.Read(expectedHmac, 0, 32);

                fsIn.Seek(0, SeekOrigin.Begin);
                long bytesToRead = fi.Length - 32;
                byte[] buffer = new byte[4096];
                long totalRead = 0;
                while (totalRead < bytesToRead)
                {
                    int toRead = (int)Math.Min(buffer.Length, bytesToRead - totalRead);
                    int read = fsIn.Read(buffer, 0, toRead);
                    if (read <= 0) break;
                    
                    hmac.TransformBlock(buffer, 0, read, buffer, 0);
                    totalRead += read;
                }
                hmac.TransformFinalBlock(buffer, 0, 0);
                calculatedHmac = hmac.Hash;
            }

            if (!CryptographicEquals(expectedHmac, calculatedHmac))
            {
                throw new CryptographicException("Integrity check failed: The file has been modified or incorrect password.");
            }
        }

        // Decrypt using stream XOR
        using (var fsIn = new FileStream(filePath, FileMode.Open, FileAccess.Read))
        {
            fsIn.Seek(16, SeekOrigin.Begin); // Skip salt
            long ciphertextLength = fi.Length - 16 - 32;

            using (var fsOut = new FileStream(outPath, FileMode.Create, FileAccess.Write))
            {
                byte[] buffer = new byte[4096];
                long totalRead = 0;
                ulong blockIndex = 0;

                using (var sha256 = SHA256.Create())
                {
                    while (totalRead < ciphertextLength)
                    {
                        int toRead = (int)Math.Min(buffer.Length, ciphertextLength - totalRead);
                        int read = fsIn.Read(buffer, 0, toRead);
                        if (read <= 0) break;

                        XorStream(buffer, read, key, blockIndex, sha256);
                        fsOut.Write(buffer, 0, read);

                        blockIndex += (ulong)read;
                        totalRead += read;
                    }
                }
            }
        }

        File.Delete(filePath);

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("SUCCESS: File decrypted successfully using Custom XOR stream cipher.");
        Console.WriteLine("Output: " + outPath);
        Console.ResetColor();
    }

    static void XorStream(byte[] buffer, int length, byte[] key, ulong startOffset, SHA256 sha256)
    {
        byte[] blockKeyInput = new byte[key.Length + 8];
        Buffer.BlockCopy(key, 0, blockKeyInput, 0, key.Length);

        int processed = 0;
        while (processed < length)
        {
            ulong currentBlock = (startOffset + (ulong)processed) / 32;
            byte[] counterBytes = BitConverter.GetBytes(currentBlock);
            Buffer.BlockCopy(counterBytes, 0, blockKeyInput, key.Length, 8);

            byte[] keystream = sha256.ComputeHash(blockKeyInput);
            
            int offsetInBlock = (int)((startOffset + (ulong)processed) % 32);
            int available = 32 - offsetInBlock;
            int chunk = Math.Min(available, length - processed);

            for (int i = 0; i < chunk; i++)
            {
                buffer[processed + i] ^= keystream[offsetInBlock + i];
            }
            processed += chunk;
        }
    }

    static void ShredFile(string filePath)
    {
        using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Write))
        {
            long length = fs.Length;
            byte[] randomBytes = new byte[4096];
            using (var rng = RandomNumberGenerator.Create())
            {
                long written = 0;
                while (written < length)
                {
                    rng.GetBytes(randomBytes);
                    int toWrite = (int)Math.Min(randomBytes.Length, length - written);
                    fs.Write(randomBytes, 0, toWrite);
                    written += toWrite;
                }
            }
            fs.Flush();
        }
    }

    static byte[] GenerateRandomBytes(int length)
    {
        byte[] bytes = new byte[length];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(bytes);
        }
        return bytes;
    }

    static bool CryptographicEquals(byte[] a, byte[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        int result = 0;
        for (int i = 0; i < a.Length; i++)
        {
            result |= a[i] ^ b[i];
        }
        return result == 0;
    }

    static void PrintHelp()
    {
        Console.WriteLine("Usage: wincrypt <option> <file> <password>");
        Console.WriteLine("Options:");
        Console.WriteLine("  -e          Encrypt file using AES-256 and shred original");
        Console.WriteLine("  -d          Decrypt .locked file using AES-256");
        Console.WriteLine("  -ec         Encrypt file using Custom XOR cipher and shred original");
        Console.WriteLine("  -dc         Decrypt .custom file using Custom XOR cipher");
        Console.WriteLine("  --info, -v  Show author information");
    }
}

class LimitedStream : Stream
{
    private readonly Stream _baseStream;
    private readonly long _limit;
    private long _position;

    public LimitedStream(Stream baseStream, long limit)
    {
        _baseStream = baseStream;
        _limit = limit;
        _position = 0;
    }

    public override bool CanRead { get { return _baseStream.CanRead; } }
    public override bool CanSeek { get { return false; } }
    public override bool CanWrite { get { return false; } }
    public override long Length { get { return _limit; } }
    public override long Position { get { return _position; } set { throw new NotSupportedException(); } }

    public override void Flush() { _baseStream.Flush(); }

    public override int Read(byte[] buffer, int offset, int count)
    {
        if (_position >= _limit) return 0;
        int toRead = (int)Math.Min(count, _limit - _position);
        int read = _baseStream.Read(buffer, offset, toRead);
        _position += read;
        return read;
    }

    public override long Seek(long offset, SeekOrigin origin) { throw new NotSupportedException(); }
    public override void SetLength(long value) { throw new NotSupportedException(); }
    public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
}

}
