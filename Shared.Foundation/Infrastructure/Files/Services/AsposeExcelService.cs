namespace Shared.Foundation.Infrastructure.Files.Services;

/// <summary>
/// Excel service implementation using Aspose.Cells.
/// Supports reading and writing Excel streams without file system coupling.
/// </summary>
public class AsposeExcelService : IExcelService
{
    public async Task<List<Dictionary<string, object>>> ReadExcelAsync(Stream stream, int worksheetIndex = 0, bool hasHeader = true)
    {
        return await Task.Run(() =>
        {
            var workbook = new Workbook(stream);
            var worksheet = workbook.Worksheets[worksheetIndex];
            var cells = worksheet.Cells;

            var result = new List<Dictionary<string, object>>();
            var maxRow = cells.MaxDataRow;
            var maxColumn = cells.MaxDataColumn;

            if (maxRow < 0 || maxColumn < 0)
                return result;

            // Read headers
            var headers = new List<string>();
            int startRow = 0;

            if (hasHeader)
            {
                for (int col = 0; col <= maxColumn; col++)
                {
                    var headerValue = cells[0, col].Value?.ToString() ?? $"Column{col}";
                    headers.Add(headerValue);
                }
                startRow = 1;
            }
            else
            {
                for (int col = 0; col <= maxColumn; col++)
                {
                    headers.Add($"Column{col}");
                }
            }

            // Read data rows
            for (int row = startRow; row <= maxRow; row++)
            {
                var rowData = new Dictionary<string, object>();

                for (int col = 0; col <= maxColumn; col++)
                {
                    var cellValue = cells[row, col].Value;
                    rowData[headers[col]] = cellValue ?? string.Empty;
                }

                result.Add(rowData);
            }

            return result;
        });
    }

    public async Task<MemoryStream> WriteExcelAsync(List<Dictionary<string, object>> data, string worksheetName = "Sheet1")
    {
        return await Task.Run(() =>
        {
            if (data == null || data.Count == 0)
                return new MemoryStream();

            var workbook = new Workbook();
            var worksheet = workbook.Worksheets[0];
            worksheet.Name = worksheetName;
            var cells = worksheet.Cells;

            // Get headers from first row
            var headers = data[0].Keys.ToList();

            // Write headers
            for (int col = 0; col < headers.Count; col++)
            {
                var cell = cells[0, col];
                cell.PutValue(headers[col]);
                var style = cell.GetStyle();
                style.Font.IsBold = true;
                cell.SetStyle(style);
            }

            // Write data
            for (int row = 0; row < data.Count; row++)
            {
                var rowData = data[row];
                for (int col = 0; col < headers.Count; col++)
                {
                    var key = headers[col];
                    if (rowData.ContainsKey(key))
                    {
                        cells[row + 1, col].PutValue(rowData[key]);
                    }
                }
            }

            // Auto-fit columns
            worksheet.AutoFitColumns();

            // Save to memory stream
            var memoryStream = new MemoryStream();
            workbook.Save(memoryStream, SaveFormat.Xlsx);
            memoryStream.Position = 0;

            return memoryStream;
        });
    }

    public async Task<MemoryStream> WriteExcelAsync(List<Dictionary<string, object>> data, List<string> headers, string worksheetName = "Sheet1")
    {
        return await Task.Run(() =>
        {
            if (data == null || data.Count == 0 || headers == null || headers.Count == 0)
                return new MemoryStream();

            var workbook = new Workbook();
            var worksheet = workbook.Worksheets[0];
            worksheet.Name = worksheetName;
            var cells = worksheet.Cells;

            // Write headers
            for (int col = 0; col < headers.Count; col++)
            {
                var cell = cells[0, col];
                cell.PutValue(headers[col]);
                var style = cell.GetStyle();
                style.Font.IsBold = true;
                cell.SetStyle(style);
            }

            // Write data
            for (int row = 0; row < data.Count; row++)
            {
                var rowData = data[row];
                for (int col = 0; col < headers.Count; col++)
                {
                    var key = headers[col];
                    if (rowData.ContainsKey(key))
                    {
                        cells[row + 1, col].PutValue(rowData[key]);
                    }
                }
            }

            // Auto-fit columns
            worksheet.AutoFitColumns();

            // Save to memory stream
            var memoryStream = new MemoryStream();
            workbook.Save(memoryStream, SaveFormat.Xlsx);
            memoryStream.Position = 0;

            return memoryStream;
        });
    }

    public async Task<MemoryStream> ConvertDataTableToExcelAsync(System.Data.DataTable dataTable, string worksheetName = "Sheet1")
    {
        return await Task.Run(() =>
        {
            if (dataTable == null || dataTable.Rows.Count == 0)
                return new MemoryStream();

            var workbook = new Workbook();
            var worksheet = workbook.Worksheets[0];
            worksheet.Name = worksheetName;
            var cells = worksheet.Cells;

            // Import DataTable
            cells.ImportData(dataTable, 0, 0, new ImportTableOptions { IsFieldNameShown = true });

            // Style headers
            for (int col = 0; col < dataTable.Columns.Count; col++)
            {
                var cell = cells[0, col];
                var style = cell.GetStyle();
                style.Font.IsBold = true;
                cell.SetStyle(style);
            }

            // Auto-fit columns
            worksheet.AutoFitColumns();

            // Save to memory stream
            var memoryStream = new MemoryStream();
            workbook.Save(memoryStream, SaveFormat.Xlsx);
            memoryStream.Position = 0;

            return memoryStream;
        });
    }
}
