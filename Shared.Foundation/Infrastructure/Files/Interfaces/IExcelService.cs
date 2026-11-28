namespace Shared.Foundation.Infrastructure.Files.Interfaces;

/// <summary>
/// Interface for Excel file operations using Aspose.Cells.
/// </summary>
public interface IExcelService
{
    /// <summary>
    /// Reads an Excel file from a stream and returns data as a list of dictionaries.
    /// </summary>
    /// <param name="stream">The Excel file stream.</param>
    /// <param name="worksheetIndex">The worksheet index to read (default: 0).</param>
    /// <param name="hasHeader">Whether the first row contains headers (default: true).</param>
    /// <returns>List of row data as dictionaries.</returns>
    Task<List<Dictionary<string, object>>> ReadExcelAsync(Stream stream, int worksheetIndex = 0, bool hasHeader = true);

    /// <summary>
    /// Writes data to an Excel file stream.
    /// </summary>
    /// <param name="data">The data to write (list of dictionaries).</param>
    /// <param name="worksheetName">The worksheet name (default: "Sheet1").</param>
    /// <returns>The Excel file as a memory stream.</returns>
    Task<MemoryStream> WriteExcelAsync(List<Dictionary<string, object>> data, string worksheetName = "Sheet1");

    /// <summary>
    /// Writes data to an Excel file stream with custom headers.
    /// </summary>
    /// <param name="data">The data to write (list of dictionaries).</param>
    /// <param name="headers">Custom headers for the columns.</param>
    /// <param name="worksheetName">The worksheet name (default: "Sheet1").</param>
    /// <returns>The Excel file as a memory stream.</returns>
    Task<MemoryStream> WriteExcelAsync(List<Dictionary<string, object>> data, List<string> headers, string worksheetName = "Sheet1");

    /// <summary>
    /// Converts a DataTable to an Excel file stream.
    /// </summary>
    /// <param name="dataTable">The DataTable to convert.</param>
    /// <param name="worksheetName">The worksheet name (default: "Sheet1").</param>
    /// <returns>The Excel file as a memory stream.</returns>
    Task<MemoryStream> ConvertDataTableToExcelAsync(System.Data.DataTable dataTable, string worksheetName = "Sheet1");
}
