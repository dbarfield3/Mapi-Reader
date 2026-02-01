# MAPI Reader - MSG File Property Extractor

A powerful GUI application for reading and extracting MAPI properties from Microsoft Outlook MSG files.

## Features

✅ **File & Folder Selection**
- Select individual `.msg` files
- Select folders and recursively scan for all `.msg` files
- Multi-select support

✅ **MAPI Property Extraction**
- Extract standard MAPI properties from MSG files
- Display properties in a structured, scrollable table
- Properties include:
  - File metadata (name, path, size, creation time)
  - MAPI message properties (subject, sender, recipients, etc.)
  - Attachment information
  - Timestamps and delivery information

✅ **Export Functionality**
- Export all extracted MAPI properties to text files
- Automatically creates `.txt` files matching the original `.msg` filename
- Human-readable format with property tags, names, data types, and values

✅ **User Interface**
- Modern, clean WPF interface
- Responsive GUI with background processing
- Progress bar showing file processing status
- Real-time property display when selecting files
- Cancel button to interrupt processing

## Requirements

- **.NET 10.0 Runtime** or later
- **Windows 10 or later** (WPF application)
- Visual Studio 2022 (for development) or .NET SDK 10.0

## Installation & Setup

### 1. Prerequisites

Install the .NET 10.0 SDK from [https://dotnet.microsoft.com/en-us/download/dotnet](https://dotnet.microsoft.com/en-us/download/dotnet)

### 2. Clone/Download the Project

```bash
cd c:\Users\{YourUsername}\Documents\Code\Mapi Reader
```

### 3. Restore Dependencies

```bash
cd "Mapi Reader"
dotnet restore
```

### 4. Build the Application

```bash
dotnet build
```

### 5. Run the Application

```bash
dotnet run
```

Or run the compiled executable directly:

```bash
.\bin\Debug\net10.0-windows\Mapi Reader.exe
```

## Usage Guide

### Selecting Files

1. Click **"Select Files..."** to choose individual MSG files
2. Or click **"Select Folders..."** to scan entire directories recursively
3. Selected files appear in the left panel

### Viewing Properties

- Click any file in the left panel to view its MAPI properties
- Properties are displayed in the right panel with:
  - **Property Tag**: Hex identifier (e.g., 0x0037)
  - **Property Name**: Human-readable name (e.g., PR_SUBJECT)
  - **Data Type**: Property data type (String, DateTime, Int32, etc.)
  - **Value**: The actual property value

### Processing Files

1. Select MSG files or folders
2. (Optional) Check **"Write MAPI properties to text files"** to export
3. Click **"Start Processing"**
4. Monitor progress with the progress bar
5. Exported files will be saved in the same directory as the original MSG files

### Exporting Properties

When **"Write MAPI properties to text files"** is enabled:
- Each `email.msg` generates a corresponding `email.txt` file
- The text file contains all extracted properties in a readable format
- Files are saved in the same location as the source MSG file

## Supported MAPI Properties

The application reads the following standard MAPI properties:

| Tag | Property Name | Description |
|-----|---------------|-------------|
| 0x0037 | PR_SUBJECT | Message subject line |
| 0x0C1A | PR_SENDER_NAME | Sender's display name |
| 0x0C1D | PR_SENDER_EMAIL_ADDRESS | Sender's email address |
| 0x0E04 | PR_DISPLAY_TO | Recipients (To field count) |
| 0x0E03 | PR_DISPLAY_CC | CC recipients count |
| 0x0E02 | PR_DISPLAY_BCC | BCC recipients count |
| 0x0039 | PR_CLIENT_SUBMIT_TIME | Message creation time |
| 0x0E06 | PR_MESSAGE_DELIVERY_TIME | Message delivery time |
| 0x1000 | PR_BODY | Message body text |
| 0x0E1D | PR_SUBJECT_PREFIX | Subject prefix |
| 0x0023 | PR_MESSAGE_SIZE | Message size |

And many more standard and custom MAPI properties.

## File Structure

```
Mapi Reader/
├── Program.cs                 # Application entry point
├── App.xaml                   # WPF application resources
├── App.xaml.cs               # Application code-behind
├── MainWindow.xaml           # Main UI window
├── MainWindow.xaml.cs        # Window code-behind (event handlers)
├── Models/
│   └── MapiProperty.cs       # MAPI property data model
├── Services/
│   └── MsgFileReader.cs      # MSG file reading service
├── Mapi Reader.csproj        # Project configuration
└── Properties/
    └── launchSettings.json   # Launch configuration
```

## API Classes

### MapiProperty Model
```csharp
public class MapiProperty
{
    public string Tag { get; set; }        // Hex property tag (0x0037)
    public string Name { get; set; }       // Property name (PR_SUBJECT)
    public string DataType { get; set; }   // Data type (String, DateTime, etc.)
    public string Value { get; set; }      // Property value
}
```

### MsgFileReader Service
```csharp
public class MsgFileReader
{
    // Extract MAPI properties from a MSG file
    public List<MapiProperty> ExtractProperties(string msgFilePath)

    // Export properties to a text file
    public void ExportPropertiesToFile(List<MapiProperty> properties, string outputPath)
}
```

## Technical Details

### Architecture

- **Frontend**: Windows Presentation Foundation (WPF) with XAML
- **Backend**: C# .NET 10.0
- **Threading**: Background task processing for responsive UI
- **Data Model**: MVVM-compatible observable collections

### MSG File Format

MSG files are OLE Compound Documents (structured binary files) that contain email messages. The application reads:
- OLE document structure and metadata
- Standard MAPI property streams
- Embedded attachments information
- Recipient data
- Message body and formatting information

### Background Processing

File processing runs on a background thread to keep the UI responsive:
- Cancellation token support for graceful interruption
- Progress tracking and reporting
- Exception handling and error messages

## Troubleshooting

### Application won't start
- Ensure .NET 10.0 Runtime is installed
- Run from command line to see error messages: `dotnet run`

### No properties displayed
- The application may not have sufficient permissions to read the file
- Try running as Administrator
- Check that the file is a valid MSG file

### Export not working
- Ensure the output directory is writable
- Check that you have write permissions to the file location
- Verify there's no existing .txt file with write protection

### Performance issues
- Large MSG files may take time to process
- Cancel and try with fewer files
- Close other applications to free up memory

## Future Enhancements

Potential improvements for future versions:

- [ ] Integration with dedicated MSG/MAPI parsing libraries for deeper property extraction
- [ ] Support for bulk property extraction and comparison
- [ ] Advanced filtering and searching capabilities
- [ ] CSV/Excel export formats
- [ ] Attachment preview and extraction
- [ ] HTML email body rendering
- [ ] Multi-threaded batch processing
- [ ] Dark mode theme
- [ ] Search across all properties
- [ ] Property value formatting and beautification

## Dependencies

The project uses only the standard .NET 10.0 libraries (no external NuGet packages).

## License

This project is provided as-is for educational and professional use.

## Support

For issues, feature requests, or contributions, please refer to your development team's guidelines.

---

**Version**: 1.0.0  
**Last Updated**: January 31, 2026  
**Built with**: .NET 10.0 / WPF / C#
