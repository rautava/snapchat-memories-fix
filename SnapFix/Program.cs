// SnapFix - JFIF File Extension Fixer
// Detects and renames extensionless JFIF image files

using System;
using System.IO;

namespace SnapFix;

class Program
{
    // JFIF magic bytes signature constants
    private const int JFIF_SIGNATURE_MIN_LENGTH = 11;
    private const int SIGNATURE_BUFFER_SIZE = 12;

    // JFIF signature patterns
    private static ReadOnlySpan<byte> JpegSoiMarker => new byte[] { 0xFF, 0xD8 };
    private static ReadOnlySpan<byte> App0Marker => new byte[] { 0xFF, 0xE0 };
    private static ReadOnlySpan<byte> JfifIdentifier => new byte[] { 0x4A, 0x46, 0x49, 0x46, 0x00 }; // "JFIF\0"

    /// <summary>
    /// Result of a JFIF file check operation.
    /// </summary>
    private enum FileCheckResult
    {
        IsJfif,
        NotJfif,
        AccessDenied,
        IoError,
        UnexpectedError
    }

    static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Fatal error: {ex.Message}");
            return 1;
        }
    }

    static int Run(string[] args)
    {
        // Set console encoding to UTF-8 for special characters (✓, ✗)
        try
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
        }
        catch
        {
            // Ignore encoding errors - will use default encoding
        }

        // Get target directory from command line or use current directory
        string targetDirectory = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();

        // Validate directory path
        if (string.IsNullOrWhiteSpace(targetDirectory))
        {
            Console.Error.WriteLine("Error: Directory path cannot be empty.");
            return 1;
        }

        if (!Directory.Exists(targetDirectory))
        {
            Console.Error.WriteLine($"Error: Directory '{targetDirectory}' does not exist.");
            return 1;
        }

        Console.WriteLine($"Scanning directory: {targetDirectory}");
        Console.WriteLine();

        int processedCount = 0;
        int renamedCount = 0;

        try
        {
            // Get all files in the directory (non-recursive)
            var files = Directory.GetFiles(targetDirectory);

            foreach (var filePath in files)
            {
                try
                {
                    var fileInfo = new FileInfo(filePath);

                    // Skip hidden and system files
                    if (fileInfo.Attributes.HasFlag(FileAttributes.Hidden) ||
                        fileInfo.Attributes.HasFlag(FileAttributes.System))
                    {
                        continue;
                    }
                }
                catch (Exception ex) when (ex is FileNotFoundException or UnauthorizedAccessException)
                {
                    // File was deleted or became inaccessible since enumeration
                    continue;
                }

                // Check if file has no extension
                if (string.IsNullOrEmpty(Path.GetExtension(filePath)))
                {
                    processedCount++;
                    Console.Write($"Checking: {Path.GetFileName(filePath)}...");

                    // Check if it's a JFIF file
                    var (result, errorMessage) = CheckIfJfifFile(filePath);

                    switch (result)
                    {
                        case FileCheckResult.IsJfif:
                            string newPath = GetUniqueFilePath(filePath + ".jfif");
                            try
                            {
                                File.Move(filePath, newPath);
                                Console.WriteLine($" ✓ Renamed to: {Path.GetFileName(newPath)}");
                                renamedCount++;
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($" ✗ Failed: {ex.Message}");
                            }
                            break;

                        case FileCheckResult.NotJfif:
                            Console.WriteLine(" (not a JFIF file)");
                            break;

                        case FileCheckResult.AccessDenied:
                            Console.WriteLine($" ✗ Access denied");
                            break;

                        case FileCheckResult.IoError:
                        case FileCheckResult.UnexpectedError:
                            Console.WriteLine($" ✗ {errorMessage}");
                            break;
                    }
                }
            }

            Console.WriteLine();
            Console.WriteLine($"Scan complete. Processed {processedCount} files without extensions.");
            Console.WriteLine($"Renamed {renamedCount} JFIF files.");
            return 0;
        }
        catch (UnauthorizedAccessException ex)
        {
            Console.Error.WriteLine($"Error: Access denied to directory '{targetDirectory}': {ex.Message}");
            return 1;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Error scanning directory: {ex.Message}");
            return 1;
        }
    }

    /// <summary>
    /// Checks if a file is a JFIF image by validating its magic bytes signature.
    /// </summary>
    /// <param name="filePath">The full path to the file to check.</param>
    /// <returns>
    /// A tuple containing the check result and an optional error message.
    /// </returns>
    /// <remarks>
    /// JFIF files must have the following byte sequence:
    /// - Bytes 0-1: JPEG SOI marker (0xFF 0xD8)
    /// - Bytes 2-3: APP0 marker (0xFF 0xE0)
    /// - Bytes 6-10: ASCII "JFIF" followed by null terminator (0x4A 0x46 0x49 0x46 0x00)
    /// </remarks>
    static (FileCheckResult result, string? errorMessage) CheckIfJfifFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

        try
        {
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

            if (fs.Length < JFIF_SIGNATURE_MIN_LENGTH)
                return (FileCheckResult.NotJfif, null);

            Span<byte> buffer = stackalloc byte[SIGNATURE_BUFFER_SIZE];
            int bytesRead = fs.Read(buffer);

            if (bytesRead < JFIF_SIGNATURE_MIN_LENGTH)
                return (FileCheckResult.NotJfif, null);

            // Validate JFIF signature
            if (!IsValidJfifSignature(buffer))
                return (FileCheckResult.NotJfif, null);

            return (FileCheckResult.IsJfif, null);
        }
        catch (UnauthorizedAccessException)
        {
            return (FileCheckResult.AccessDenied, null);
        }
        catch (IOException ex)
        {
            return (FileCheckResult.IoError, $"I/O Error: {ex.Message}");
        }
        catch (Exception ex)
        {
            return (FileCheckResult.UnexpectedError, $"Error: {ex.Message}");
        }
    }

    /// <summary>
    /// Validates the JFIF magic bytes signature in the provided buffer.
    /// </summary>
    /// <param name="buffer">Buffer containing at least the first 11 bytes of the file.</param>
    /// <returns>True if the buffer contains a valid JFIF signature; otherwise, false.</returns>
    static bool IsValidJfifSignature(ReadOnlySpan<byte> buffer)
    {
        // Check JPEG SOI marker (bytes 0-1): FF D8
        if (!buffer[..2].SequenceEqual(JpegSoiMarker))
            return false;

        // Check APP0 marker (bytes 2-3): FF E0
        if (!buffer.Slice(2, 2).SequenceEqual(App0Marker))
            return false;

        // Check "JFIF\0" identifier (bytes 6-10)
        return buffer.Slice(6, 5).SequenceEqual(JfifIdentifier);
    }

    /// <summary>
    /// Gets a unique file path by appending numbers if the file already exists.
    /// </summary>
    static string GetUniqueFilePath(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentException("File path cannot be null or empty.", nameof(filePath));

        if (!File.Exists(filePath))
            return filePath;

        string directory = Path.GetDirectoryName(filePath) ?? ".";
        string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(filePath);
        string extension = Path.GetExtension(filePath);
        const int maxAttempts = 1000;

        for (int counter = 1; counter <= maxAttempts; counter++)
        {
            string newFileName = $"{fileNameWithoutExtension}_{counter}{extension}";
            string newPath = Path.Combine(directory, newFileName);

            if (!File.Exists(newPath))
                return newPath;
        }

        throw new IOException($"Cannot create unique file path after {maxAttempts} attempts for: {filePath}");
    }
}
