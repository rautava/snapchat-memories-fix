# SnapFix - AI Coding Agent Instructions

## Project Overview

SnapFix is a single-file CLI utility that scans directories for extensionless files and renames JFIF images by detecting their magic bytes signature. The entire application logic is in [SnapFix/Program.cs](../SnapFix/Program.cs) (~150 lines).

**Key Design Philosophy**: Minimal dependencies, self-contained executable, straightforward file processing.

## Architecture

### Single-Responsibility Components

- `Main()`: CLI entry point, directory scanning, orchestration, summary reporting
- `IsJfifFile()`: Binary signature detection (reads first 11 bytes for JPEG SOI + APP0 + "JFIF\0")
- `GetUniqueFilePath()`: Collision handling with numeric suffixes (file.jfif → file_1.jfif)

**Data Flow**: Directory enumeration → Filter extensionless → Detect JFIF signature → Rename with deduplication

## Development Workflows

### Building

**Standard build**: Use [build.ps1](../build.ps1) - creates self-contained single-file exe

```powershell
.\build.ps1              # Release build (default)
.\build.ps1 -Clean       # Clean + rebuild
```

**Manual build** (if you need different configurations):

```powershell
dotnet publish .\SnapFix -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:PublishTrimmed=true
```

Output: `SnapFix\bin\Release\net10.0\win-x64\publish\SnapFix.exe`

### Testing

No formal test framework - verify manually:

```powershell
# Create test scenario
mkdir test-dir; cd test-dir
# Add extensionless JFIF files, then run:
..\SnapFix\bin\Release\net10.0\win-x64\publish\SnapFix.exe .
```

## Code Conventions

### File I/O Patterns

- **Non-recursive scanning**: `Directory.GetFiles()` without `SearchOption.AllDirectories`
- **Attribute filtering**: Skip Hidden and System files explicitly
- **Safe file operations**: Always wrap File.Move in try-catch at call site
- **Stream handling**: Use `using` statements; check Length before reading

### Error Handling Strategy

- Continue processing on per-file failures (don't crash entire scan)
- Print user-friendly messages with checkmarks (✓/✗)
- Return early on fatal errors (missing directory)

### Magic Bytes Detection

JFIF signature structure (11+ bytes required):

```
[0-1]: FF D8           (JPEG SOI marker)
[2-3]: FF E0           (APP0 marker)
[6-10]: 4A 46 49 46 00 (ASCII "JFIF\0")
```

When modifying `IsJfifFile()`, maintain byte-level precision and the 11-byte minimum check.

## Technology Stack

- **.NET 10**: Target framework (net10.0) with nullable reference types enabled
- **Deployment**: Windows x64, self-contained, AOT-friendly (PublishTrimmed)
- **No external dependencies**: Standard library only (System.IO, System.Linq)

## Common Tasks

### Adding Support for Other Image Formats

1. Create new detection method (e.g., `IsPngFile()`) in [Program.cs](../SnapFix/Program.cs)
2. Add signature check in `Main()` loop after extensionless filter
3. Use appropriate extension in rename operation

### Changing File Collision Strategy

Modify `GetUniqueFilePath()` - current pattern is `{name}_{counter}{ext}`. Alternative patterns:

- Timestamp: `{name}_{timestamp}{ext}`
- GUID: `{name}_{guid}{ext}`

### Performance Optimization

Current bottleneck is file enumeration. For large directories:

- Consider parallel processing with `Parallel.ForEach`
- Add recursive scanning option with `-Recurse` flag
- Buffer multiple renames before I/O operations

## Project-Specific Gotchas

- **Extension detection**: Uses `Path.GetExtension()` - files like "readme.txt." (trailing dot) have empty extension
- **Path handling**: Supports network paths (\\\\server\\share) - test network scenarios
- **Counter overflow**: `GetUniqueFilePath()` has no upper bound - could infinite loop if file creation fails
- **.NET version**: net10.0 is forward-looking (as of Dec 2025) - verify SDK availability in build environments
