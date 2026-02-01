using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Linq;
using System.Text.RegularExpressions;
using MapiReader.Models;

namespace MapiReader.Services;

public class MsgFileReader
{
    // MAPI Property Tags and their display names
    private static readonly Dictionary<string, string> MAPIPropNames = new(StringComparer.OrdinalIgnoreCase)
    {
        { "0x0037001F", "PR_SUBJECT" },
        { "0x0C1A001F", "PR_SENDER_NAME" },
        { "0x0C1D001F", "PR_SENDER_EMAIL_ADDRESS" },
        { "0x0E04001F", "PR_DISPLAY_TO" },
        { "0x0E03001F", "PR_DISPLAY_CC" },
        { "0x0E02001F", "PR_DISPLAY_BCC" },
        { "0x0039003D", "PR_CLIENT_SUBMIT_TIME" },
        { "0x0E063040", "PR_MESSAGE_DELIVERY_TIME" },
        { "0x1000001F", "PR_BODY" },
        { "0x10091102", "PR_RTF_COMPRESSED" },
        { "0x0E1D001F", "PR_SUBJECT_PREFIX" },
        { "0x00230003", "PR_MESSAGE_SIZE" },
        { "0x0C1E001F", "PR_SENDER_ADDRTYPE" },
        { "0x00360003", "PR_SENSITIVITY" },
        { "0x0023001F", "PR_MESSAGE_SIZE_EXTENDED" },
        { "0x0E060040", "PR_MESSAGE_DELIVERY_TIME" },
        { "0x0039003D", "PR_CLIENT_SUBMIT_TIME" },
        { "0x10040001", "PR_INTERNET_CPID" },
        { "0x001F001F", "PR_MESSAGE_CLASS" },
        { "0x0C1C001F", "PR_SENDER_EMAIL_ADDRESS" },
    };

    public List<MapiProperty> ExtractProperties(string msgFilePath)
    {
        var properties = new List<MapiProperty>();

        try
        {
            var fileInfo = new FileInfo(msgFilePath);
            
            // Add file-level properties
            AddProperty(properties, "FILE_NAME", "File Name", "String", fileInfo.Name);
            AddProperty(properties, "FILE_PATH", "File Path", "String", msgFilePath);
            AddProperty(properties, "FILE_SIZE", "File Size", "String", FormatBytes(fileInfo.Length));
            AddProperty(properties, "FILE_CREATED", "Created Time", "DateTime", fileInfo.CreationTime.ToString("O"));
            AddProperty(properties, "FILE_MODIFIED", "Last Modified Time", "DateTime", fileInfo.LastWriteTime.ToString("O"));

            // Extract MAPI properties from MSG file
            var msgProperties = ExtractMsgProperties(msgFilePath);
            properties.AddRange(msgProperties);
        }
        catch (Exception ex)
        {
            AddProperty(properties, "ERROR", "Error", "String", $"Failed to extract properties: {ex.Message}");
        }

        return properties;
    }

    private List<MapiProperty> ExtractMsgProperties(string msgFilePath)
    {
        var properties = new List<MapiProperty>();

        try
        {
            using (var fileStream = new FileStream(msgFilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                // Check for OLE header
                byte[] header = new byte[8];
                int bytesRead = fileStream.Read(header, 0, 8);
                if (bytesRead < 8)
                    throw new InvalidOperationException("File is too small to be valid MSG");
                
                if (header[0] == 0xD0 && header[1] == 0xCF && header[2] == 0x11 && header[3] == 0xE0)
                {
                    AddProperty(properties, "0x0010", "File Format", "String", "OLE Compound Document (MSG)");
                    AddProperty(properties, "0x0011", "Magic Number", "String", "0xD0CF11E0A1B11AE1");
                    
                    // Read and extract OLE stream information
                    ExtractFromOleStructure(fileStream, properties);
                }
                else
                {
                    AddProperty(properties, "0x0010", "File Format", "String", "Unknown/Binary");
                    AddProperty(properties, "0x0011", "First Bytes", "String", BitConverter.ToString(header));
                }
            }
        }
        catch (Exception ex)
        {
            AddProperty(properties, "0x0020", "MSG Parse Error", "String", ex.Message);
        }

        return properties;
    }

    private void ExtractFromOleStructure(FileStream fileStream, List<MapiProperty> properties)
    {
        try
        {
            // Read OLE file header
            fileStream.Seek(24, SeekOrigin.Begin);
            byte[] version = new byte[2];
            if (fileStream.Read(version, 0, 2) == 2)
            {
                AddProperty(properties, "0x0012", "Minor Version", "Int16", version[0].ToString());
                AddProperty(properties, "0x0013", "Major Version", "Int16", version[1].ToString());
            }
            
            // Read sector size
            fileStream.Seek(30, SeekOrigin.Begin);
            byte[] sectorSize = new byte[2];
            if (fileStream.Read(sectorSize, 0, 2) == 2)
            {
                int sectorSizeValue = BitConverter.ToInt16(sectorSize, 0);
                AddProperty(properties, "0x0014", "Sector Size", "Int32", sectorSizeValue.ToString());
            }
            
            // Read mini sector size
            fileStream.Seek(32, SeekOrigin.Begin);
            byte[] miniSectorSize = new byte[2];
            if (fileStream.Read(miniSectorSize, 0, 2) == 2)
            {
                int miniSectorSizeValue = BitConverter.ToInt16(miniSectorSize, 0);
                AddProperty(properties, "0x0015", "Mini Sector Size", "Int32", miniSectorSizeValue.ToString());
            }
            
            // Read total sectors
            fileStream.Seek(48, SeekOrigin.Begin);
            byte[] totalSectors = new byte[4];
            if (fileStream.Read(totalSectors, 0, 4) == 4)
            {
                uint totalSectorsValue = BitConverter.ToUInt32(totalSectors, 0);
                AddProperty(properties, "0x0016", "Total Sectors", "UInt32", totalSectorsValue.ToString());
            }
            
            // Try to extract properties from the file content
            ExtractPropertiesFromContent(fileStream, properties);
        }
        catch { }
    }

    private void ExtractPropertiesFromContent(FileStream fileStream, List<MapiProperty> properties)
    {
        try
        {
            fileStream.Seek(0, SeekOrigin.Begin);
            byte[] buffer = new byte[Math.Min(fileStream.Length, 5242880)]; // Read up to 5MB
            int bytesRead = fileStream.Read(buffer, 0, buffer.Length);
            
            // Extract all printable strings that might be MAPI properties
            ExtractStringsAsProperties(buffer, bytesRead, properties);
            
            // Look for common patterns
            ExtractCommonPatterns(buffer, bytesRead, properties);
        }
        catch { }
    }

    private void ExtractStringsAsProperties(byte[] buffer, int length, List<MapiProperty> properties)
    {
        try
        {
            var extractedStrings = new HashSet<string>();
            var sb = new StringBuilder();
            int stringCount = 0;
            
            for (int i = 0; i < length && stringCount < 100; i++)
            {
                byte b = buffer[i];
                
                if (b >= 32 && b < 127) // Printable ASCII
                {
                    sb.Append((char)b);
                }
                else if (b == 0 && sb.Length > 4) // Null terminator
                {
                    string str = sb.ToString();
                    if (str.Length > 4 && str.Length < 500 && !extractedStrings.Contains(str))
                    {
                        // Check if it looks like a MAPI property or email-related data
                        if (IsLikelyProperty(str))
                        {
                            extractedStrings.Add(str);
                            AddProperty(properties, $"STRING_{stringCount:D3}", $"Extracted String {stringCount}", "String", str);
                            stringCount++;
                        }
                    }
                    sb.Clear();
                }
                else if (sb.Length > 0 && (b < 32 || b >= 127))
                {
                    sb.Clear();
                }
            }
        }
        catch { }
    }

    private void ExtractCommonPatterns(byte[] buffer, int length, List<MapiProperty> properties)
    {
        try
        {
            string content = Encoding.UTF8.GetString(buffer, 0, length);
            
            // Email patterns
            var emailPattern = @"[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}";
            var emailMatches = Regex.Matches(content, emailPattern);
            int emailCount = 0;
            foreach (Match match in emailMatches)
            {
                if (emailCount < 20)
                {
                    AddProperty(properties, $"EMAIL_{emailCount:D2}", $"Email Address {emailCount}", "String", match.Value);
                    emailCount++;
                }
            }
            
            // Date patterns
            var datePattern = @"\d{4}-\d{2}-\d{2}[T\s]\d{2}:\d{2}:\d{2}";
            var dateMatches = Regex.Matches(content, datePattern);
            int dateCount = 0;
            foreach (Match match in dateMatches)
            {
                if (dateCount < 10)
                {
                    AddProperty(properties, $"DATE_{dateCount:D2}", $"DateTime {dateCount}", "String", match.Value);
                    dateCount++;
                }
            }
            
            // Common email headers
            var headers = new[] { "Subject:", "From:", "To:", "Cc:", "Bcc:", "Date:", "Message-ID:" };
            int headerCount = 0;
            foreach (var header in headers)
            {
                int index = content.IndexOf(header, StringComparison.OrdinalIgnoreCase);
                if (index >= 0)
                {
                    int endIndex = content.IndexOf('\n', index);
                    if (endIndex < 0) endIndex = Math.Min(index + 200, content.Length);
                    
                    string value = content.Substring(index, endIndex - index).TrimEnd('\r', '\n').Trim();
                    if (value.Length > header.Length)
                    {
                        AddProperty(properties, $"HDR_{headerCount:D2}", header.TrimEnd(':'), "String", value.Substring(header.Length).Trim());
                        headerCount++;
                    }
                }
            }
        }
        catch { }
    }

    private bool IsLikelyProperty(string str)
    {
        // Check if the string looks like it could be a MAPI property value
        if (string.IsNullOrWhiteSpace(str))
            return false;
        
        // Common property-like strings
        if (str.Contains("@") || // Email-like
            str.Contains(".") || // Domain or file extension
            Regex.IsMatch(str, @"\d{1,2}[:/-]\d{1,2}[:/-]\d{2,4}") || // Date
            Regex.IsMatch(str, @"[A-Z][a-z]+\s[A-Z][a-z]+") || // Names
            str.Length > 5 && char.IsUpper(str[0])) // Capitalized words
        {
            return true;
        }
        
        return false;
    }

    public void ExportPropertiesToFile(List<MapiProperty> properties, string outputPath)
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("MAPI Properties Report");
            sb.AppendLine("======================");
            sb.AppendLine($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            foreach (var prop in properties)
            {
                sb.AppendLine($"Property Tag: {prop.Tag}");
                sb.AppendLine($"Property Name: {prop.Name}");
                sb.AppendLine($"Data Type: {prop.DataType}");
                sb.AppendLine($"Value: {prop.Value}");
                sb.AppendLine(new string('-', 80));
                sb.AppendLine();
            }

            File.WriteAllText(outputPath, sb.ToString(), Encoding.UTF8);
        }
        catch (Exception ex)
        {
            throw new IOException($"Failed to export properties to {outputPath}: {ex.Message}", ex);
        }
    }

    private static void AddProperty(List<MapiProperty> properties, string tag, string name, string dataType, string value)
    {
        properties.Add(new MapiProperty
        {
            Tag = tag,
            Name = name,
            DataType = dataType,
            Value = value ?? string.Empty
        });
    }

    private static string FormatBytes(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len = len / 1024;
        }
        return $"{len:0.##} {sizes[order]} ({bytes:N0} bytes)";
    }
}
