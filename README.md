# SnapFix - JFIF File Extension Fixer

A lightweight command-line tool that automatically detects and renames JFIF image files that are missing their `.jfif` file extension.

## Features

- Scans directories for files without extensions
- Detects JFIF files by reading their magic bytes signature
- Automatically renames detected JFIF files with `.jfif` extension
- Handles naming conflicts with numeric suffixes (file.jfif, file_1.jfif, etc.)
- Skips hidden and system files
- Self-contained executable - no dependencies required (except .NET runtime or self-contained)

## Usage

### Basic Usage

Run in the current directory:

```powershell
.\SnapFix.exe
```

### Specify a Directory

Process files in a specific directory:

```powershell
.\SnapFix.exe "C:\Path\To\Your\Files"
```

### Examples

```powershell
# Process current directory
.\SnapFix.exe

# Process a specific folder
.\SnapFix.exe "C:\Downloads\Images"

# Process a network path
.\SnapFix.exe "\\server\share\photos"
```

## Output

The program will display:

- Each file it processes
- Whether files are JFIF or not
- Successful renames with new filenames
- Any errors encountered

Example output:

```
Processing directory: C:\Users\YourName\Pictures
Found 5 files without extensions

Checking: IMG_1234
  ✓ JFIF detected - Renamed to: IMG_1234.jfif

Checking: document
  ✗ Not a JFIF file - Skipped

Checking: photo
  ✓ JFIF detected - Renamed to: photo.jfif

Summary:
  Total files checked: 5
  JFIF files renamed: 2
  Non-JFIF files skipped: 3
```

## Building from Source

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) or later

### Build Commands

**Using PowerShell Script (Recommended):**

```powershell
.\build.ps1
```

**Manual Build:**

```powershell
dotnet publish .\SnapFix -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=true
```

The executable will be created at:

```
SnapFix\bin\Release\net10.0\win-x64\publish\SnapFix.exe
```

### Development

**Run in development mode:**

```powershell
cd SnapFix
dotnet run
```

**Run with arguments:**

```powershell
dotnet run -- "C:\Some\Directory"
```

**Clean build artifacts:**

```powershell
.\build.ps1 -Clean
```

## Technical Details

### JFIF Detection

The program identifies JFIF files by reading the first 12 bytes and checking for:

- **Bytes 0-1:** `FF D8` (JPEG Start of Image marker)
- **Bytes 2-3:** `FF E0` (APP0 marker for JFIF)
- **Bytes 6-10:** `4A 46 49 46 00` (ASCII "JFIF" + null terminator)

This ensures accurate detection of JFIF-formatted JPEG files.

### File Filtering

- Only processes files without file extensions
- Skips hidden files (Hidden attribute)
- Skips system files (System attribute)
- Non-recursive (only scans the specified directory, not subdirectories)

## Requirements

**Executable:**

- Windows x64
- No additional dependencies (self-contained build includes .NET runtime)

**Source Code:**

- .NET 10 SDK or later
- Windows, Linux, or macOS

## License

This project is provided as-is for personal and commercial use.

## Troubleshooting

**"Access to the path is denied"**

- Check file permissions
- Ensure files aren't locked by another program
- Run with appropriate permissions for the target directory

**"Directory not found"**

- Verify the path exists
- Use quotes around paths with spaces
- Check for typos in the directory path

**No files processed**

- Verify files actually lack extensions
- Check that files aren't hidden or system files
- Ensure you have read access to the directory
