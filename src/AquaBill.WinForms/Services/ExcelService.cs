using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using AquaBill.WinForms.Data;
using AquaBill.WinForms.Models;

namespace AquaBill.WinForms.Services
{
    public enum ExcelCellFormat
    {
        Text,
        Integer,
        Currency,
        Quantity,
        Percent,
        Date,
        DateTime
    }

    public enum ExcelAlign
    {
        Left,
        Center,
        Right
    }

    public class ExcelColumnDef
    {
        public string Header { get; set; }
        public ExcelCellFormat Format { get; set; }
        public ExcelAlign Align { get; set; }
        public bool IsSummable { get; set; }
        public Func<object, object> ValueSelector { get; set; }

        public ExcelColumnDef(string header, ExcelCellFormat format, ExcelAlign align, bool summable, Func<object, object> selector)
        {
            Header = header;
            Format = format;
            Align = align;
            IsSummable = summable;
            ValueSelector = selector;
        }
    }

    public class ExcelSheetResult
    {
        public List<string> Headers { get; set; }
        public List<List<string>> Rows { get; set; }
    }

    public class CustomerImportPreviewRow
    {
        public int ExcelRowNumber { get; set; }
        public string CustomerCode { get; set; }
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Address { get; set; }
        public string CustomerTypeText { get; set; }
        public int CustomerTypeId { get; set; }
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
    }

    public class ReadingImportPreviewRow
    {
        public int ExcelRowNumber { get; set; }
        public string PeriodCode { get; set; }
        public string MeterCode { get; set; }
        public int MeterId { get; set; }
        public string CustomerName { get; set; }
        public decimal PreviousReading { get; set; }
        public decimal CurrentReading { get; set; }
        public decimal Consumption { get; set; }
        public string ReadingType { get; set; }
        public decimal? MaxScale { get; set; }
        public DateTime ReadingDate { get; set; }
        public string Note { get; set; }
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
    }

    public static class ExcelService
    {
        private static readonly XNamespace NsMain = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        private static readonly XNamespace NsRel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private const long MaxImportFileBytes = 50L * 1024L * 1024L;
        private const int MaxImportRows = 5000;

        public static void ExportWorkbook<T>(string filePath, string sheetTitle, string subtitle, List<ExcelColumnDef> columns, IList<T> items)
        {
            if (columns == null || columns.Count == 0)
                throw new ArgumentException("Không có cột nào để xuất Excel.");
            if (items == null || items.Count == 0)
                throw new InvalidOperationException("Không có dữ liệu để xuất ra file Excel.");

            string ext = Path.GetExtension(filePath) ?? string.Empty;
            if (!string.Equals(ext, ".xlsx", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Chỉ hỗ trợ xuất file Excel định dạng .xlsx.");

            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            double[] colWidths = new double[columns.Count];
            for (int c = 0; c < columns.Count; c++)
            {
                colWidths[c] = Math.Max(12.0, (columns[c].Header ?? string.Empty).Length + 5.0);
            }

            List<object[]> matrix = new List<object[]>(items.Count);
            foreach (T item in items)
            {
                object[] rowVals = new object[columns.Count];
                for (int c = 0; c < columns.Count; c++)
                {
                    object raw = columns[c].ValueSelector(item);
                    rowVals[c] = raw;
                    string disp = FormatPreviewString(raw, columns[c].Format);
                    double needed = disp.Length + 4.0;
                    if (needed > colWidths[c]) colWidths[c] = Math.Min(46.0, needed);
                }
                matrix.Add(rowVals);
            }

            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Create, false))
                {
                    WriteZipEntry(zip, "[Content_Types].xml", BuildContentTypesXml());
                    WriteZipEntry(zip, "_rels/.rels", BuildRootRelsXml());
                    WriteZipEntry(zip, "xl/workbook.xml", BuildWorkbookXml(sheetTitle));
                    WriteZipEntry(zip, "xl/_rels/workbook.xml.rels", BuildWorkbookRelsXml());
                    WriteZipEntry(zip, "xl/styles.xml", BuildStylesXml());
                    WriteZipEntry(zip, "xl/worksheets/sheet1.xml", BuildSheetXml(sheetTitle, subtitle, columns, matrix, colWidths));
                }
                if (AuthService.CurrentUser != null)
                {
                    AppRepositories.LogDataExport(sheetTitle, filePath, items.Count);
                }
            }
            catch (UnauthorizedAccessException)
            {
                throw new UnauthorizedAccessException("Bạn không có quyền ghi file vào thư mục đã chọn.");
            }
            catch (IOException ex)
            {
                throw new IOException("Không thể ghi file Excel (có thể file đang được mở bởi Excel). Vui lòng đóng file rồi thử lại. Chi tiết: " + ex.Message, ex);
            }
        }

        private static string FormatPreviewString(object val, ExcelCellFormat fmt)
        {
            if (val == null || val == DBNull.Value) return string.Empty;
            if (fmt == ExcelCellFormat.Currency) return string.Format("{0:N0} đ", Convert.ToDecimal(val));
            if (fmt == ExcelCellFormat.Integer) return string.Format("{0:N0}", Convert.ToDecimal(val));
            if (fmt == ExcelCellFormat.Quantity) return string.Format("{0:0.##}", Convert.ToDecimal(val));
            if (fmt == ExcelCellFormat.Percent) return string.Format("{0:0.0}%", Convert.ToDecimal(val) * 100m);
            if (fmt == ExcelCellFormat.Date && val is DateTime) return ((DateTime)val).ToString("dd/MM/yyyy");
            if (fmt == ExcelCellFormat.DateTime && val is DateTime) return ((DateTime)val).ToString("dd/MM/yyyy HH:mm");
            return Convert.ToString(val);
        }

        private static string SanitizeXmlString(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            StringBuilder sb = new StringBuilder(text.Length);
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '\t' || ch == '\n' || ch == '\r' || ch >= 0x20)
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }

        private static string GuardFormulaInjection(string text)
        {
            string clean = SanitizeXmlString(text);
            if (clean.Length > 0)
            {
                char c0 = clean[0];
                if (c0 == '=' || c0 == '+' || c0 == '-' || c0 == '@' || c0 == '\t' || c0 == '\r')
                {
                    return "'" + clean;
                }
            }
            return clean;
        }

        private static string GetColumnLetter(int colIndexZeroBased)
        {
            int n = colIndexZeroBased + 1;
            string s = string.Empty;
            while (n > 0)
            {
                int rem = (n - 1) % 26;
                s = (char)('A' + rem) + s;
                n = (n - 1) / 26;
            }
            return s;
        }

        private static void WriteZipEntry(ZipArchive zip, string entryName, string content)
        {
            ZipArchiveEntry entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
            using (Stream s = entry.Open())
            using (StreamWriter w = new StreamWriter(s, new UTF8Encoding(false)))
            {
                w.Write(content);
            }
        }

        private static string BuildContentTypesXml()
        {
            return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
                "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
                "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
                "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
                "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
                "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
                "</Types>";
        }

        private static string BuildRootRelsXml()
        {
            return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
                "</Relationships>";
        }

        private static string BuildWorkbookXml(string title)
        {
            string safeName = SanitizeXmlString(title ?? "AquaBill");
            if (safeName.Length > 28) safeName = safeName.Substring(0, 28);
            foreach (char bad in new char[] { ':', '\\', '/', '?', '*', '[', ']' })
            {
                safeName = safeName.Replace(bad, ' ');
            }
            safeName = string.IsNullOrWhiteSpace(safeName) ? "DuLieu" : safeName.Trim();

            XDocument doc = new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(NsMain + "workbook",
                    new XAttribute(XNamespace.Xmlns + "r", NsRel),
                    new XElement(NsMain + "sheets",
                        new XElement(NsMain + "sheet",
                            new XAttribute("name", safeName),
                            new XAttribute("sheetId", "1"),
                            new XAttribute(NsRel + "id", "rId1")))));
            return doc.ToString(SaveOptions.DisableFormatting);
        }

        private static string BuildWorkbookRelsXml()
        {
            return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
                "<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
                "</Relationships>";
        }

        private static string BuildStylesXml()
        {
            return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
                "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
                "<numFmts count=\"5\">" +
                "<numFmt numFmtId=\"164\" formatCode=\"#,##0 &quot;đ&quot;\"/>" +
                "<numFmt numFmtId=\"165\" formatCode=\"#,##0.##\"/>" +
                "<numFmt numFmtId=\"166\" formatCode=\"dd/mm/yyyy\"/>" +
                "<numFmt numFmtId=\"167\" formatCode=\"0.0%\"/>" +
                "<numFmt numFmtId=\"168\" formatCode=\"dd/mm/yyyy hh:mm\"/>" +
                "</numFmts>" +
                "<fonts count=\"5\">" +
                "<font><sz val=\"11\"/><color rgb=\"FF0F2740\"/><name val=\"Segoe UI\"/></font>" +
                "<font><b/><sz val=\"14\"/><color rgb=\"FF0C4A6E\"/><name val=\"Segoe UI\"/></font>" +
                "<font><i/><sz val=\"10\"/><color rgb=\"FF47627D\"/><name val=\"Segoe UI\"/></font>" +
                "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Segoe UI\"/></font>" +
                "<font><b/><sz val=\"11\"/><color rgb=\"FF0284C7\"/><name val=\"Segoe UI\"/></font>" +
                "</fonts>" +
                "<fills count=\"5\">" +
                "<fill><patternFill patternType=\"none\"/></fill>" +
                "<fill><patternFill patternType=\"gray125\"/></fill>" +
                "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF0C4A6E\"/></patternFill></fill>" +
                "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFF0F9FF\"/></patternFill></fill>" +
                "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFE0F2FE\"/></patternFill></fill>" +
                "</fills>" +
                "<borders count=\"2\">" +
                "<border><left/><right/><top/><bottom/><diagonal/></border>" +
                "<border><left style=\"thin\"><color rgb=\"FFCFE2F3\"/></left><right style=\"thin\"><color rgb=\"FFCFE2F3\"/></right><top style=\"thin\"><color rgb=\"FFCFE2F3\"/></top><bottom style=\"thin\"><color rgb=\"FFCFE2F3\"/></bottom><diagonal/></border>" +
                "</borders>" +
                "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
                "<cellXfs count=\"14\">" +
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
                "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyAlignment=\"1\"><alignment horizontal=\"left\" vertical=\"center\"/></xf>" +
                "<xf numFmtId=\"0\" fontId=\"2\" fillId=\"0\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyAlignment=\"1\"><alignment horizontal=\"left\" vertical=\"center\"/></xf>" +
                "<xf numFmtId=\"0\" fontId=\"3\" fillId=\"2\" borderId=\"1\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\" wrapText=\"1\"/></xf>" +
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"left\" vertical=\"center\"/></xf>" +
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"3\" borderId=\"1\" xfId=\"0\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"left\" vertical=\"center\"/></xf>" +
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\"/></xf>" +
                "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"3\" borderId=\"1\" xfId=\"0\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\"/></xf>" +
                "<xf numFmtId=\"164\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"right\" vertical=\"center\"/></xf>" +
                "<xf numFmtId=\"165\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"right\" vertical=\"center\"/></xf>" +
                "<xf numFmtId=\"166\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\"/></xf>" +
                "<xf numFmtId=\"167\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"right\" vertical=\"center\"/></xf>" +
                "<xf numFmtId=\"168\" fontId=\"0\" fillId=\"0\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"center\" vertical=\"center\"/></xf>" +
                "<xf numFmtId=\"164\" fontId=\"4\" fillId=\"4\" borderId=\"1\" xfId=\"0\" applyNumberFormat=\"1\" applyFont=\"1\" applyFill=\"1\" applyBorder=\"1\" applyAlignment=\"1\"><alignment horizontal=\"right\" vertical=\"center\"/></xf>" +
                "</cellXfs>" +
                "</styleSheet>";
        }

        private static string BuildSheetXml(string title, string subtitle, List<ExcelColumnDef> columns, List<object[]> matrix, double[] colWidths)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            sb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">");
            sb.Append("<cols>");
            for (int c = 0; c < columns.Count; c++)
            {
                sb.AppendFormat(CultureInfo.InvariantCulture, "<col min=\"{0}\" max=\"{0}\" width=\"{1:0.0}\" customWidth=\"1\"/>", c + 1, colWidths[c]);
            }
            sb.Append("</cols>");
            sb.Append("<sheetData>");

            string lastCol = GetColumnLetter(columns.Count - 1);
            sb.Append("<row r=\"1\" ht=\"28\" customHeight=\"1\">");
            sb.AppendFormat("<c r=\"A1\" s=\"1\" t=\"inlineStr\"><is><t>{0}</t></is></c>", EscapeXml(GuardFormulaInjection(title ?? "BÁO CÁO AQUABILL")));
            sb.Append("</row>");

            sb.Append("<row r=\"2\" ht=\"20\" customHeight=\"1\">");
            sb.AppendFormat("<c r=\"A2\" s=\"2\" t=\"inlineStr\"><is><t>{0}</t></is></c>", EscapeXml(GuardFormulaInjection(subtitle ?? string.Format("Xuất lúc {0:dd/MM/yyyy HH:mm}", DateTime.Now))));
            sb.Append("</row>");

            sb.Append("<row r=\"3\" ht=\"25\" customHeight=\"1\">");
            for (int c = 0; c < columns.Count; c++)
            {
                string cellRef = GetColumnLetter(c) + "3";
                sb.AppendFormat("<c r=\"{0}\" s=\"3\" t=\"inlineStr\"><is><t>{1}</t></is></c>", cellRef, EscapeXml(GuardFormulaInjection(columns[c].Header)));
            }
            sb.Append("</row>");

            int startDataRow = 4;
            for (int r = 0; r < matrix.Count; r++)
            {
                int rowNum = startDataRow + r;
                bool alt = (r % 2) == 1;
                sb.AppendFormat("<row r=\"{0}\" ht=\"21\" customHeight=\"1\">", rowNum);
                object[] rowVals = matrix[r];
                for (int c = 0; c < columns.Count; c++)
                {
                    string cellRef = GetColumnLetter(c) + rowNum;
                    ExcelColumnDef col = columns[c];
                    object val = rowVals[c];
                    WriteCellXml(sb, cellRef, col, val, alt);
                }
                sb.Append("</row>");
            }

            if (columns.Any(c => c.IsSummable) && matrix.Count > 0)
            {
                int endDataRow = startDataRow + matrix.Count - 1;
                int sumRow = endDataRow + 1;
                sb.AppendFormat("<row r=\"{0}\" ht=\"24\" customHeight=\"1\">", sumRow);
                for (int c = 0; c < columns.Count; c++)
                {
                    string colLet = GetColumnLetter(c);
                    string cellRef = colLet + sumRow;
                    if (c == 0)
                    {
                        sb.AppendFormat("<c r=\"{0}\" s=\"13\" t=\"inlineStr\"><is><t>TỔNG CỘNG</t></is></c>", cellRef);
                    }
                    else if (columns[c].IsSummable)
                    {
                        int styleIdx = columns[c].Format == ExcelCellFormat.Currency ? 13 : 9;
                        sb.AppendFormat("<c r=\"{0}\" s=\"{1}\"><f>SUM({2}{3}:{2}{4})</f></c>", cellRef, styleIdx, colLet, startDataRow, endDataRow);
                    }
                    else
                    {
                        sb.AppendFormat("<c r=\"{0}\" s=\"13\" t=\"inlineStr\"><is><t></t></is></c>", cellRef);
                    }
                }
                sb.Append("</row>");
            }

            sb.Append("</sheetData>");
            if (columns.Count > 1)
            {
                sb.AppendFormat("<mergeCells count=\"2\"><mergeCell ref=\"A1:{0}1\"/><mergeCell ref=\"A2:{0}2\"/></mergeCells>", lastCol);
            }
            sb.Append("</worksheet>");
            return sb.ToString();
        }

        private static void WriteCellXml(StringBuilder sb, string cellRef, ExcelColumnDef col, object val, bool alt)
        {
            if (val == null || val == DBNull.Value)
            {
                sb.AppendFormat("<c r=\"{0}\" s=\"{1}\" t=\"inlineStr\"><is><t></t></is></c>", cellRef, alt ? 5 : 4);
                return;
            }

            if (col.Format == ExcelCellFormat.Currency)
            {
                decimal d = Convert.ToDecimal(val, CultureInfo.InvariantCulture);
                sb.AppendFormat(CultureInfo.InvariantCulture, "<c r=\"{0}\" s=\"8\"><v>{1}</v></c>", cellRef, d);
                return;
            }

            if (col.Format == ExcelCellFormat.Integer || col.Format == ExcelCellFormat.Quantity)
            {
                decimal d = Convert.ToDecimal(val, CultureInfo.InvariantCulture);
                sb.AppendFormat(CultureInfo.InvariantCulture, "<c r=\"{0}\" s=\"9\"><v>{1}</v></c>", cellRef, d);
                return;
            }

            if (col.Format == ExcelCellFormat.Percent)
            {
                decimal d = Convert.ToDecimal(val, CultureInfo.InvariantCulture);
                sb.AppendFormat(CultureInfo.InvariantCulture, "<c r=\"{0}\" s=\"11\"><v>{1}</v></c>", cellRef, d);
                return;
            }

            if (col.Format == ExcelCellFormat.Date && val is DateTime)
            {
                double oa = ((DateTime)val).ToOADate();
                sb.AppendFormat(CultureInfo.InvariantCulture, "<c r=\"{0}\" s=\"10\"><v>{1}</v></c>", cellRef, oa);
                return;
            }

            if (col.Format == ExcelCellFormat.DateTime && val is DateTime)
            {
                double oa = ((DateTime)val).ToOADate();
                sb.AppendFormat(CultureInfo.InvariantCulture, "<c r=\"{0}\" s=\"12\"><v>{1}</v></c>", cellRef, oa);
                return;
            }

            int style = col.Align == ExcelAlign.Center ? (alt ? 7 : 6) : (alt ? 5 : 4);
            string txt = GuardFormulaInjection(Convert.ToString(val));
            sb.AppendFormat("<c r=\"{0}\" s=\"{1}\" t=\"inlineStr\"><is><t>{2}</t></is></c>", cellRef, style, EscapeXml(txt));
        }

        private static string EscapeXml(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("&", "&amp;")
                    .Replace("<", "&lt;")
                    .Replace(">", "&gt;")
                    .Replace("\"", "&quot;")
                    .Replace("'", "&apos;");
        }

        public static ExcelSheetResult ReadSpreadsheetFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                throw new FileNotFoundException("Không tìm thấy file cần nhập.");

            FileInfo fi = new FileInfo(filePath);
            if (fi.Length == 0)
                throw new InvalidOperationException("File được chọn hoàn toàn rỗng.");
            if (fi.Length > MaxImportFileBytes)
                throw new InvalidOperationException("File vượt quá giới hạn an toàn 50 MB.");

            string ext = Path.GetExtension(filePath) ?? string.Empty;
            if (string.Equals(ext, ".xlsm", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Không hỗ trợ file Excel có chứa Macro (.xlsm) để đảm bảo bảo mật.");

            try
            {
                if (string.Equals(ext, ".xlsx", StringComparison.OrdinalIgnoreCase))
                {
                    return ReadXlsxFile(filePath);
                }
                if (string.Equals(ext, ".xls", StringComparison.OrdinalIgnoreCase))
                {
                    return ReadLegacyXlsFile(filePath);
                }
                if (string.Equals(ext, ".csv", StringComparison.OrdinalIgnoreCase))
                {
                    return ReadCsvFile(filePath);
                }
                throw new InvalidOperationException("Định dạng file không được hỗ trợ. Chỉ chấp nhận .xlsx, .xls hoặc .csv.");
            }
            catch (UnauthorizedAccessException)
            {
                throw new UnauthorizedAccessException("Bạn không có quyền đọc file này.");
            }
            catch (IOException ex)
            {
                throw new IOException("Không thể đọc file (có thể file đang được mở độc quyền bởi Excel). Vui lòng đóng file rồi thử lại. Chi tiết: " + ex.Message, ex);
            }
        }

        private static ExcelSheetResult ReadXlsxFile(string filePath)
        {
            List<List<string>> rawRows = new List<List<string>>();

            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (ZipArchive zip = new ZipArchive(fs, ZipArchiveMode.Read, false))
                {
                    if (zip.Entries.Any(e => e.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)))
                    {
                        throw new InvalidOperationException("File chứa mã Macro VBA không an toàn và đã bị chặn.");
                    }

                    List<string> sharedStrings = ReadSharedStrings(zip);
                    string sheetPath = ResolveFirstSheetPath(zip);
                    ZipArchiveEntry sheetEntry = zip.GetEntry(sheetPath);
                    if (sheetEntry == null)
                        throw new InvalidDataException("Không tìm thấy trang tính dữ liệu trong file .xlsx.");

                    XmlReaderSettings settings = new XmlReaderSettings
                    {
                        DtdProcessing = DtdProcessing.Prohibit,
                        XmlResolver = null
                    };

                    using (Stream s = sheetEntry.Open())
                    using (XmlReader reader = XmlReader.Create(s, settings))
                    {
                        List<string> currentRow = null;
                        int nextExpectedCol = 0;

                        while (reader.Read())
                        {
                            if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "row")
                            {
                                currentRow = new List<string>();
                                nextExpectedCol = 0;
                                if (reader.IsEmptyElement)
                                {
                                    currentRow = null;
                                }
                            }
                            else if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "c" && currentRow != null)
                            {
                                string cellRef = reader.GetAttribute("r");
                                string cellType = reader.GetAttribute("t") ?? string.Empty;
                                int colIdx = string.IsNullOrEmpty(cellRef) ? nextExpectedCol : ParseColIndex(cellRef);
                                while (currentRow.Count < colIdx) currentRow.Add(string.Empty);

                                string cellValue = ReadCellElementValue(reader, cellType, sharedStrings);
                                if (currentRow.Count == colIdx)
                                    currentRow.Add(cellValue);
                                else
                                    currentRow[colIdx] = cellValue;

                                nextExpectedCol = colIdx + 1;
                            }
                            else if (reader.NodeType == XmlNodeType.EndElement && reader.LocalName == "row" && currentRow != null)
                            {
                                if (currentRow.Any(v => !string.IsNullOrWhiteSpace(v)))
                                {
                                    rawRows.Add(currentRow);
                                }
                                currentRow = null;
                            }
                        }
                    }
                }
            }
            catch (InvalidDataException)
            {
                throw new InvalidOperationException("File .xlsx không đúng định dạng hoặc bị hỏng.");
            }
            catch (XmlException)
            {
                throw new InvalidOperationException("Nội dung XML bên trong file .xlsx bị lỗi hoặc không hợp lệ.");
            }

            return ExtractHeaderAndBody(rawRows);
        }

        private static List<string> ReadSharedStrings(ZipArchive zip)
        {
            List<string> list = new List<string>();
            ZipArchiveEntry entry = zip.GetEntry("xl/sharedStrings.xml");
            if (entry == null) return list;

            XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
            using (Stream s = entry.Open())
            using (XmlReader xr = XmlReader.Create(s, settings))
            {
                XDocument doc = XDocument.Load(xr);
                foreach (XElement si in doc.Root.Elements(NsMain + "si"))
                {
                    StringBuilder sb = new StringBuilder();
                    foreach (XElement t in si.Descendants(NsMain + "t"))
                    {
                        sb.Append(t.Value);
                    }
                    list.Add(sb.ToString());
                }
            }
            return list;
        }

        private static string ResolveFirstSheetPath(ZipArchive zip)
        {
            ZipArchiveEntry wb = zip.GetEntry("xl/workbook.xml");
            ZipArchiveEntry rels = zip.GetEntry("xl/_rels/workbook.xml.rels");
            if (wb != null && rels != null)
            {
                XmlReaderSettings settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
                XDocument wbDoc;
                using (Stream s = wb.Open())
                using (XmlReader xr = XmlReader.Create(s, settings))
                {
                    wbDoc = XDocument.Load(xr);
                }
                XElement firstSheet = wbDoc.Descendants(NsMain + "sheet").FirstOrDefault();
                if (firstSheet != null)
                {
                    XAttribute ridAttr = firstSheet.Attribute(NsRel + "id");
                    if (ridAttr != null)
                    {
                        XDocument relDoc;
                        using (Stream rs = rels.Open())
                        using (XmlReader rxr = XmlReader.Create(rs, settings))
                        {
                            relDoc = XDocument.Load(rxr);
                        }
                        XElement rel = relDoc.Root.Elements().FirstOrDefault(e => (string)e.Attribute("Id") == ridAttr.Value);
                        if (rel != null)
                        {
                            string target = ((string)rel.Attribute("Target") ?? string.Empty).TrimStart('/');
                            if (!target.StartsWith("xl/", StringComparison.OrdinalIgnoreCase)) target = "xl/" + target;
                            return target;
                        }
                    }
                }
            }
            return "xl/worksheets/sheet1.xml";
        }

        private static int ParseColIndex(string cellRef)
        {
            int col = 0;
            for (int i = 0; i < cellRef.Length; i++)
            {
                char ch = char.ToUpperInvariant(cellRef[i]);
                if (ch >= 'A' && ch <= 'Z')
                {
                    col = col * 26 + (ch - 'A' + 1);
                }
                else
                {
                    break;
                }
            }
            return Math.Max(0, col - 1);
        }

        private static string ReadCellElementValue(XmlReader reader, string cellType, List<string> sharedStrings)
        {
            if (reader.IsEmptyElement) return string.Empty;
            string rawVal = string.Empty;
            StringBuilder inlineSb = new StringBuilder();
            int depth = reader.Depth;

            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth && reader.LocalName == "c")
                {
                    break;
                }
                if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "v")
                {
                    rawVal = reader.ReadElementContentAsString();
                    if (reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth && reader.LocalName == "c") break;
                }
                if (reader.NodeType == XmlNodeType.Element && reader.LocalName == "t")
                {
                    inlineSb.Append(reader.ReadElementContentAsString());
                }
            }

            if (cellType == "s")
            {
                int idx;
                if (int.TryParse(rawVal, out idx) && idx >= 0 && idx < sharedStrings.Count)
                {
                    return StripGuardQuote(sharedStrings[idx]);
                }
                return string.Empty;
            }
            if (cellType == "inlineStr")
            {
                return StripGuardQuote(inlineSb.ToString());
            }
            if (cellType == "b")
            {
                return rawVal == "1" ? "TRUE" : "FALSE";
            }
            if (cellType == "e")
            {
                return rawVal;
            }
            return StripGuardQuote(rawVal);
        }

        private static string StripGuardQuote(string s)
        {
            if (!string.IsNullOrEmpty(s) && s.Length > 1 && s[0] == '\'' &&
                (s[1] == '=' || s[1] == '+' || s[1] == '-' || s[1] == '@' || s[1] == '\t' || s[1] == '\r'))
            {
                return s.Substring(1);
            }
            return s;
        }

        private static ExcelSheetResult ReadLegacyXlsFile(string filePath)
        {
            DataTable dt = new DataTable();
            string[] providers = new string[] { "Microsoft.ACE.OLEDB.16.0", "Microsoft.ACE.OLEDB.12.0", "Microsoft.Jet.OLEDB.4.0" };
            Exception lastEx = null;
            bool opened = false;

            foreach (string prov in providers)
            {
                string connStr = string.Format("Provider={0};Data Source={1};Extended Properties=\"Excel 8.0;HDR=YES;IMEX=1\";", prov, filePath);
                try
                {
                    using (OleDbConnection conn = new OleDbConnection(connStr))
                    {
                        conn.Open();
                        DataTable schema = conn.GetOleDbSchemaTable(OleDbSchemaGuid.Tables, null);
                        if (schema == null || schema.Rows.Count == 0)
                            throw new InvalidOperationException("File .xls không có trang tính nào.");
                        string sheetName = Convert.ToString(schema.Rows[0]["TABLE_NAME"]) ?? string.Empty;
                        string safeSheet = sheetName.Trim().Trim('\'', '[', ']').Replace("]", "]]");
                        if (string.IsNullOrWhiteSpace(safeSheet))
                            throw new InvalidOperationException("Tên trang tính .xls không hợp lệ.");
                        using (OleDbCommand cmd = new OleDbCommand("SELECT * FROM [" + safeSheet + "]", conn))
                        using (OleDbDataAdapter adapter = new OleDbDataAdapter(cmd))
                        {
                            adapter.Fill(dt);
                        }
                        opened = true;
                        break;
                    }
                }
                catch (Exception ex)
                {
                    lastEx = ex;
                }
            }

            if (!opened)
            {
                throw new InvalidOperationException("Không thể đọc file .xls cũ (thiếu trình điều khiển Excel OLEDB hoặc file bị hỏng). Hãy lưu file thành .xlsx rồi nhập lại. Chi tiết: " + (lastEx != null ? lastEx.Message : ""));
            }

            if (dt.Rows.Count == 0)
                throw new InvalidOperationException("File .xls không có dòng dữ liệu nào.");

            List<string> headers = new List<string>();
            foreach (DataColumn c in dt.Columns) headers.Add(c.ColumnName.Trim());
            List<List<string>> rows = new List<List<string>>();
            foreach (DataRow dr in dt.Rows)
            {
                List<string> r = new List<string>();
                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    object val = dr[i];
                    r.Add(val == DBNull.Value ? string.Empty : StripGuardQuote(Convert.ToString(val).Trim()));
                }
                if (r.Any(x => !string.IsNullOrWhiteSpace(x))) rows.Add(r);
            }

            if (rows.Count == 0) throw new InvalidOperationException("File .xls không có dòng dữ liệu nào.");
            return new ExcelSheetResult { Headers = headers, Rows = rows };
        }

        private static ExcelSheetResult ReadCsvFile(string filePath)
        {
            string content;
            using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader sr = new StreamReader(fs, Encoding.UTF8, true))
            {
                content = sr.ReadToEnd();
            }

            List<List<string>> rawRows = ParseCsvContent(content);
            return ExtractHeaderAndBody(rawRows);
        }

        private static List<List<string>> ParseCsvContent(string content)
        {
            List<List<string>> rows = new List<List<string>>();
            if (string.IsNullOrWhiteSpace(content)) return rows;

            int firstLineEnd = content.IndexOfAny(new char[] { '\r', '\n' });
            string firstLine = firstLineEnd > 0 ? content.Substring(0, firstLineEnd) : content;
            char delim = firstLine.Count(c => c == ';') > firstLine.Count(c => c == ',') ? ';' : ',';

            List<string> row = new List<string>();
            StringBuilder cell = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < content.Length; i++)
            {
                char ch = content[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < content.Length && content[i + 1] == '"')
                        {
                            cell.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        cell.Append(ch);
                    }
                }
                else
                {
                    if (ch == '"')
                    {
                        inQuotes = true;
                    }
                    else if (ch == delim)
                    {
                        row.Add(StripGuardQuote(cell.ToString().Trim()));
                        cell.Clear();
                    }
                    else if (ch == '\r' || ch == '\n')
                    {
                        if (ch == '\r' && i + 1 < content.Length && content[i + 1] == '\n') i++;
                        row.Add(StripGuardQuote(cell.ToString().Trim()));
                        cell.Clear();
                        if (row.Any(x => !string.IsNullOrWhiteSpace(x))) rows.Add(row);
                        row = new List<string>();
                    }
                    else
                    {
                        cell.Append(ch);
                    }
                }
            }

            row.Add(StripGuardQuote(cell.ToString().Trim()));
            if (row.Any(x => !string.IsNullOrWhiteSpace(x))) rows.Add(row);
            return rows;
        }

        private static ExcelSheetResult ExtractHeaderAndBody(List<List<string>> rawRows)
        {
            if (rawRows == null || rawRows.Count == 0)
                throw new InvalidOperationException("File không có dữ liệu.");

            int headerIdx = 0;
            bool hasMultiColRow = rawRows.Any(r => r.Count(x => !string.IsNullOrWhiteSpace(x)) >= 2);
            if (hasMultiColRow)
            {
                while (headerIdx < rawRows.Count - 1 &&
                       rawRows[headerIdx].Count(x => !string.IsNullOrWhiteSpace(x)) <= 1)
                {
                    headerIdx++;
                }
            }

            List<string> headers = rawRows[headerIdx].Select(h => (h ?? string.Empty).Trim()).ToList();
            int width = headers.Count;
            List<List<string>> body = new List<List<string>>();

            for (int r = headerIdx + 1; r < rawRows.Count; r++)
            {
                List<string> line = new List<string>(rawRows[r]);
                while (line.Count < width) line.Add(string.Empty);
                if (line.Take(width).Any(x => !string.IsNullOrWhiteSpace(x)))
                {
                    body.Add(line);
                }
            }

            if (body.Count == 0)
                throw new InvalidOperationException("File chỉ có tiêu đề, không có dòng dữ liệu nào để nhập.");
            if (body.Count > MaxImportRows)
                throw new InvalidOperationException(string.Format("Tệp vượt quá giới hạn tối đa {0:N0} dòng mỗi lần nhập để đảm bảo hiệu năng. Vui lòng chia nhỏ tệp.", MaxImportRows));

            return new ExcelSheetResult { Headers = headers, Rows = body };
        }

        private static int FindColumn(List<string> headers, params string[] aliases)
        {
            for (int i = 0; i < headers.Count; i++)
            {
                string norm = NormalizeHeader(headers[i]);
                foreach (string a in aliases)
                {
                    if (norm == NormalizeHeader(a)) return i;
                }
            }
            return -1;
        }

        private static string NormalizeHeader(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            string formD = s.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder();
            foreach (char ch in formD)
            {
                UnicodeCategory uc = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (uc == UnicodeCategory.NonSpacingMark) continue;
                if (ch == 'đ') sb.Append('d');
                else if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            }
            return sb.ToString();
        }

        public static bool TryParseExcelDecimal(string raw, out decimal value)
        {
            value = 0m;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string s = raw.Trim().Replace("đ", "").Replace("m³", "").Replace(" ", "");
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out value)) return true;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.GetCultureInfo("vi-VN"), out value)) return true;
            return false;
        }

        public static bool TryParseExcelDate(string raw, out DateTime dt)
        {
            dt = DateTime.Today;
            if (string.IsNullOrWhiteSpace(raw)) return false;
            string s = raw.Trim();
            double serial;
            if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out serial) && serial >= 20000 && serial <= 80000)
            {
                dt = DateTime.FromOADate(serial).Date;
                return true;
            }
            string[] fmts = new string[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "MM/dd/yyyy" };
            if (DateTime.TryParseExact(s, fmts, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) return true;
            return DateTime.TryParse(s, CultureInfo.GetCultureInfo("vi-VN"), DateTimeStyles.None, out dt);
        }

        public static List<CustomerImportPreviewRow> PreviewCustomersFromFile(string filePath)
        {
            ExcelSheetResult sheet = ReadSpreadsheetFile(filePath);
            int idxCode = FindColumn(sheet.Headers, "MaKH", "CustomerCode", "MaKhachHang");
            int idxName = FindColumn(sheet.Headers, "HoTen", "TenKhachHang", "HoTenDonVi", "FullName");
            int idxPhone = FindColumn(sheet.Headers, "DienThoai", "SoDienThoai", "SDT", "Phone");
            int idxEmail = FindColumn(sheet.Headers, "Email");
            int idxAddr = FindColumn(sheet.Headers, "DiaChi", "Address");
            int idxType = FindColumn(sheet.Headers, "NhomKH", "NhomKhachHang", "CustomerType", "MaNhom");

            List<string> missing = new List<string>();
            if (idxCode < 0) missing.Add("Mã KH");
            if (idxName < 0) missing.Add("Họ tên / Đơn vị");
            if (idxPhone < 0) missing.Add("Điện thoại");
            if (idxAddr < 0) missing.Add("Địa chỉ");
            if (idxType < 0) missing.Add("Nhóm khách hàng");
            if (missing.Count > 0)
            {
                throw new InvalidOperationException("File thiếu cột bắt buộc: " + string.Join(", ", missing) + ".");
            }

            List<CustomerType> types = AppRepositories.GetCustomerTypes();
            HashSet<string> existingCodes = new HashSet<string>(
                AppRepositories.GetCustomers().Select(c => c.CustomerCode.Trim().ToUpperInvariant()));
            HashSet<string> seenInFile = new HashSet<string>();

            List<CustomerImportPreviewRow> result = new List<CustomerImportPreviewRow>();
            for (int r = 0; r < sheet.Rows.Count; r++)
            {
                List<string> row = sheet.Rows[r];
                string code = row[idxCode].Trim();
                string name = row[idxName].Trim();
                string phone = row[idxPhone].Trim();
                string email = idxEmail >= 0 ? row[idxEmail].Trim() : string.Empty;
                string addr = row[idxAddr].Trim();
                string typeText = row[idxType].Trim();

                List<string> errs = new List<string>();
                if (string.IsNullOrEmpty(code)) errs.Add("Thiếu Mã KH");
                if (string.IsNullOrEmpty(name)) errs.Add("Thiếu Họ tên");
                if (string.IsNullOrEmpty(phone)) errs.Add("Thiếu SĐT");
                if (string.IsNullOrEmpty(addr)) errs.Add("Thiếu Địa chỉ");

                string normCode = code.ToUpperInvariant();
                if (!string.IsNullOrEmpty(normCode))
                {
                    if (!seenInFile.Add(normCode)) errs.Add("Trùng Mã KH trong file");
                    else if (existingCodes.Contains(normCode)) errs.Add("Mã KH đã có trong CSDL");
                }

                CustomerType matchedType = types.FirstOrDefault(t =>
                    string.Equals(t.Code, typeText, StringComparison.OrdinalIgnoreCase) ||
                    NormalizeHeader(t.Name) == NormalizeHeader(typeText));
                if (matchedType == null) errs.Add("Không khớp Nhóm KH");

                result.Add(new CustomerImportPreviewRow
                {
                    ExcelRowNumber = r + 2,
                    CustomerCode = code,
                    FullName = name,
                    Phone = phone,
                    Email = email,
                    Address = addr,
                    CustomerTypeText = matchedType != null ? matchedType.Name : typeText,
                    CustomerTypeId = matchedType != null ? matchedType.Id : 0,
                    IsValid = errs.Count == 0,
                    ErrorMessage = string.Join("; ", errs)
                });
            }
            return result;
        }

        public static int ImportCustomersTransactional(List<CustomerImportPreviewRow> rows)
        {
            if (AuthService.CurrentUser == null || !AuthService.HasRole("admin", "staff"))
                throw new UnauthorizedAccessException("Tài khoản hiện tại không có quyền nhập danh sách khách hàng.");

            List<CustomerImportPreviewRow> validRows = rows.Where(x => x.IsValid).ToList();
            if (validRows.Count == 0)
                throw new InvalidOperationException("Không có dòng dữ liệu hợp lệ nào để nhập.");

            int inserted = 0;
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    foreach (CustomerImportPreviewRow item in validRows)
                    {
                        using (SqlCommand dup = new SqlCommand("SELECT COUNT(1) FROM dbo.customers WHERE customer_code = @c", conn, tx))
                        {
                            dup.Parameters.AddWithValue("@c", item.CustomerCode.Trim());
                            if (Convert.ToInt32(dup.ExecuteScalar()) > 0)
                                throw new InvalidOperationException("Mã KH " + item.CustomerCode + " đã tồn tại khi lưu.");
                        }

                        using (SqlCommand cmd = new SqlCommand(@"
                            INSERT INTO dbo.customers (customer_code, full_name, phone, email, address, customer_type_id, registered_at, status)
                            VALUES (@code, @name, @phone, @email, @addr, @typeId, CAST(GETDATE() AS DATE), 'active');", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@code", item.CustomerCode.Trim());
                            cmd.Parameters.AddWithValue("@name", item.FullName.Trim());
                            cmd.Parameters.AddWithValue("@phone", item.Phone.Trim());
                            cmd.Parameters.AddWithValue("@email", string.IsNullOrWhiteSpace(item.Email) ? (object)DBNull.Value : item.Email.Trim());
                            cmd.Parameters.AddWithValue("@addr", item.Address.Trim());
                            cmd.Parameters.AddWithValue("@typeId", item.CustomerTypeId);
                            cmd.ExecuteNonQuery();
                            inserted++;
                        }
                    }
                    tx.Commit();
                    AppRepositories.LogActivity(AuthService.CurrentUser.FullName, "Nhập tệp Excel " + inserted + " khách hàng", "customer", null);
                    return inserted;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }

        public static List<ReadingImportPreviewRow> PreviewReadingsFromFile(string filePath)
        {
            ExcelSheetResult sheet = ReadSpreadsheetFile(filePath);
            int idxPeriod = FindColumn(sheet.Headers, "KyGhi", "Ky", "Period", "PeriodCode");
            int idxMeter = FindColumn(sheet.Headers, "MaDH", "MaDongHo", "MeterCode");
            int idxPrev = FindColumn(sheet.Headers, "DauKy", "ChiSoDau", "ChiSoDauKy", "PreviousReading");
            int idxCurr = FindColumn(sheet.Headers, "CuoiKy", "ChiSoCuoi", "ChiSoCuoiKy", "CurrentReading");
            int idxType = FindColumn(sheet.Headers, "LoaiGhi", "ReadingType");
            int idxMax = FindColumn(sheet.Headers, "NguongQuayVong", "MaxScale");
            int idxDate = FindColumn(sheet.Headers, "NgayGhi", "ReadingDate");
            int idxNote = FindColumn(sheet.Headers, "GhiChu", "Note");

            List<string> missing = new List<string>();
            if (idxPeriod < 0) missing.Add("Kỳ ghi (MM/yyyy)");
            if (idxMeter < 0) missing.Add("Mã ĐH");
            if (idxCurr < 0) missing.Add("Chỉ số cuối kỳ");
            if (missing.Count > 0)
            {
                throw new InvalidOperationException("File thiếu cột bắt buộc: " + string.Join(", ", missing) + ".");
            }

            List<WaterMeter> meters = AppRepositories.GetWaterMeters();
            Dictionary<string, WaterMeter> meterMap = new Dictionary<string, WaterMeter>(StringComparer.OrdinalIgnoreCase);
            foreach (WaterMeter m in meters) meterMap[m.MeterCode.Trim()] = m;

            List<MeterReading> existingReadings = AppRepositories.GetReadings();
            HashSet<string> existingKeys = new HashSet<string>(
                existingReadings.Select(x => x.Period.Trim() + "|" + x.MeterCode.Trim().ToUpperInvariant()));
            HashSet<string> seenKeys = new HashSet<string>();

            DataTable closedPeriodsDt = DbHelper.QueryTable("SELECT period_code FROM dbo.billing_periods WHERE status = 'closed'");
            HashSet<string> closedPeriods = new HashSet<string>();
            foreach (DataRow dr in closedPeriodsDt.Rows) closedPeriods.Add(DbHelper.SafeString(dr, "period_code").Trim());

            List<ReadingImportPreviewRow> result = new List<ReadingImportPreviewRow>();
            for (int r = 0; r < sheet.Rows.Count; r++)
            {
                List<string> row = sheet.Rows[r];
                string period = row[idxPeriod].Trim();
                string meterCode = row[idxMeter].Trim();
                string rType = idxType >= 0 && !string.IsNullOrWhiteSpace(row[idxType]) ? row[idxType].Trim().ToLowerInvariant() : "normal";
                string note = idxNote >= 0 ? row[idxNote].Trim() : string.Empty;

                List<string> errs = new List<string>();
                DateTime parsedPeriod;
                if (!DateTime.TryParseExact(period, "MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedPeriod))
                {
                    errs.Add("Kỳ ghi sai định dạng MM/yyyy");
                }
                else if (closedPeriods.Contains(period))
                {
                    errs.Add("Kỳ " + period + " đã đóng sổ");
                }

                WaterMeter meter;
                if (!meterMap.TryGetValue(meterCode, out meter))
                {
                    errs.Add("Không tìm thấy Mã ĐH");
                }
                else if (string.Equals(meter.Status, "replaced", StringComparison.OrdinalIgnoreCase))
                {
                    errs.Add("Đồng hồ đã thay thế");
                }
                else if (string.Equals(meter.Status, "broken", StringComparison.OrdinalIgnoreCase) &&
                         !string.Equals(rType, "broken_estimate", StringComparison.OrdinalIgnoreCase))
                {
                    errs.Add("ĐH đang hỏng (chỉ nhận loại broken_estimate)");
                }

                decimal prev = meter != null ? meter.LastReading : 0m;
                if (idxPrev >= 0 && !string.IsNullOrWhiteSpace(row[idxPrev]))
                {
                    if (!TryParseExcelDecimal(row[idxPrev], out prev)) errs.Add("Sai số đầu kỳ");
                }

                decimal curr = 0m;
                if (!TryParseExcelDecimal(row[idxCurr], out curr)) errs.Add("Sai số cuối kỳ");

                decimal? maxScale = null;
                if (idxMax >= 0 && !string.IsNullOrWhiteSpace(row[idxMax]))
                {
                    decimal ms;
                    if (!TryParseExcelDecimal(row[idxMax], out ms)) errs.Add("Sai ngưỡng quay vòng");
                    else maxScale = ms;
                }

                DateTime rDate = DateTime.Today;
                if (idxDate >= 0 && !string.IsNullOrWhiteSpace(row[idxDate]))
                {
                    if (!TryParseExcelDate(row[idxDate], out rDate)) errs.Add("Sai ngày ghi");
                }

                string dupKey = period + "|" + meterCode.ToUpperInvariant();
                if (!seenKeys.Add(dupKey)) errs.Add("Trùng đồng hồ & kỳ trong file");
                else if (existingKeys.Contains(dupKey)) errs.Add("Đã ghi chỉ số kỳ này trong CSDL");

                decimal cons = 0m;
                if (errs.Count == 0)
                {
                    try
                    {
                        cons = BillingCalculator.ComputeConsumption(prev, curr, rType, maxScale);
                    }
                    catch (Exception ex)
                    {
                        errs.Add(ex.Message);
                    }
                }

                result.Add(new ReadingImportPreviewRow
                {
                    ExcelRowNumber = r + 2,
                    PeriodCode = period,
                    MeterCode = meterCode,
                    MeterId = meter != null ? meter.Id : 0,
                    CustomerName = meter != null ? meter.CustomerName : string.Empty,
                    PreviousReading = prev,
                    CurrentReading = curr,
                    Consumption = cons,
                    ReadingType = rType,
                    MaxScale = maxScale,
                    ReadingDate = rDate,
                    Note = note,
                    IsValid = errs.Count == 0,
                    ErrorMessage = string.Join("; ", errs)
                });
            }
            return result;
        }

        public static int ImportReadingsTransactional(List<ReadingImportPreviewRow> rows, int? recordedBy)
        {
            if (AuthService.CurrentUser == null || !AuthService.HasRole("admin", "reader"))
                throw new UnauthorizedAccessException("Tài khoản hiện tại không có quyền nhập chỉ số nước.");

            List<ReadingImportPreviewRow> validRows = rows.Where(x => x.IsValid).ToList();
            if (validRows.Count == 0)
                throw new InvalidOperationException("Không có dòng chỉ số hợp lệ nào để nhập.");

            DbSchemaCapabilities cap = DbSchemaCapabilities.Current();
            int count = 0;
            using (SqlConnection conn = DbHelper.CreateConnection())
            using (SqlTransaction tx = conn.BeginTransaction())
            {
                try
                {
                    foreach (ReadingImportPreviewRow item in validRows)
                    {
                        string mStatus;
                        string cStatus;
                        using (SqlCommand mcCmd = new SqlCommand(@"
                            SELECT wm.status, c.status
                            FROM dbo.water_meters wm WITH (UPDLOCK, ROWLOCK)
                            INNER JOIN dbo.customers c ON c.id = wm.customer_id
                            WHERE wm.id = @mid;", conn, tx))
                        {
                            mcCmd.Parameters.AddWithValue("@mid", item.MeterId);
                            using (SqlDataReader mrdr = mcCmd.ExecuteReader())
                            {
                                if (!mrdr.Read()) throw new InvalidOperationException("Không tìm thấy đồng hồ " + item.MeterCode);
                                mStatus = mrdr.GetString(0);
                                cStatus = mrdr.GetString(1);
                            }
                        }
                        if (!string.Equals(cStatus, "active", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Khách hàng của ĐH " + item.MeterCode + " đã ngừng hoạt động.");
                        if (string.Equals(mStatus, "replaced", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Đồng hồ " + item.MeterCode + " đã được thay thế.");
                        if (string.Equals(mStatus, "broken", StringComparison.OrdinalIgnoreCase) && !string.Equals(item.ReadingType, "broken_estimate", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Đồng hồ " + item.MeterCode + " đang hỏng (chỉ nhận loại broken_estimate).");

                        DateTime parsedPeriod = DateTime.ParseExact(item.PeriodCode, "MM/yyyy", CultureInfo.InvariantCulture);
                        int periodId = 0;
                        string periodStatus = "open";
                        using (SqlCommand pCmd = new SqlCommand("SELECT id, status FROM dbo.billing_periods WITH (UPDLOCK, HOLDLOCK) WHERE period_code = @p", conn, tx))
                        {
                            pCmd.Parameters.AddWithValue("@p", item.PeriodCode);
                            using (SqlDataReader rdr = pCmd.ExecuteReader())
                            {
                                if (rdr.Read())
                                {
                                    periodId = rdr.GetInt32(0);
                                    periodStatus = rdr.GetString(1);
                                }
                            }
                        }

                        if (periodId > 0 && string.Equals(periodStatus, "closed", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("Kỳ " + item.PeriodCode + " đã đóng sổ.");

                        if (periodId == 0)
                        {
                            DateTime firstDay = new DateTime(parsedPeriod.Year, parsedPeriod.Month, 1);
                            DateTime lastDay = firstDay.AddMonths(1).AddDays(-1);
                            using (SqlCommand insP = new SqlCommand(@"
                                INSERT INTO dbo.billing_periods (period_code, period_name, start_date, end_date, status)
                                VALUES (@p, @pname, @s, @e, 'open');
                                SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                            {
                                insP.Parameters.AddWithValue("@p", item.PeriodCode);
                                insP.Parameters.AddWithValue("@pname", "Kỳ tháng " + item.PeriodCode);
                                insP.Parameters.AddWithValue("@s", firstDay);
                                insP.Parameters.AddWithValue("@e", lastDay);
                                periodId = Convert.ToInt32(insP.ExecuteScalar());
                            }
                        }

                        string dupSql = cap.HasReadingVoidColumns
                            ? "SELECT COUNT(1) FROM dbo.meter_readings WHERE water_meter_id = @mid AND billing_period_id = @pid AND is_voided = 0"
                            : "SELECT COUNT(1) FROM dbo.meter_readings WHERE water_meter_id = @mid AND billing_period_id = @pid";

                        using (SqlCommand dupCmd = new SqlCommand(dupSql, conn, tx))
                        {
                            dupCmd.Parameters.AddWithValue("@mid", item.MeterId);
                            dupCmd.Parameters.AddWithValue("@pid", periodId);
                            if (Convert.ToInt32(dupCmd.ExecuteScalar()) > 0)
                                throw new InvalidOperationException("Đồng hồ " + item.MeterCode + " đã có chỉ số hiệu lực kỳ " + item.PeriodCode + ".");
                        }

                        decimal pendingOldCons = 0m;
                        string effType = item.ReadingType;
                        decimal effCons = item.Consumption;
                        if (cap.HasMeterReplacementsTable)
                        {
                            using (SqlCommand rCmd = new SqlCommand(
                                "SELECT ISNULL(SUM(old_unbilled_consumption), 0) FROM dbo.meter_replacements WITH (UPDLOCK, ROWLOCK) WHERE new_meter_id = @mid AND consumed_in_reading_id IS NULL;", conn, tx))
                            {
                                rCmd.Parameters.AddWithValue("@mid", item.MeterId);
                                object o = rCmd.ExecuteScalar();
                                if (o != null && o != DBNull.Value) pendingOldCons = Convert.ToDecimal(o);
                            }
                            if (pendingOldCons > 0m)
                            {
                                effType = "replacement";
                                effCons = BillingCalculator.ComputeConsumption(item.PreviousReading, item.CurrentReading, effType, item.MaxScale, pendingOldCons);
                            }
                        }

                        int newReadingId;
                        string insSql = cap.HasReadingVoidColumns
                            ? @"INSERT INTO dbo.meter_readings (water_meter_id, billing_period_id, previous_reading, current_reading, replacement_old_consumption, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note, is_voided)
                                VALUES (@mid, @pid, @prev, @curr, @replOld, @cons, @rtype, @maxS, @rdate, @uid, @note, 0);
                                SELECT CAST(SCOPE_IDENTITY() AS INT);"
                            : @"INSERT INTO dbo.meter_readings (water_meter_id, billing_period_id, previous_reading, current_reading, consumption, reading_type, meter_max_scale, reading_date, recorded_by, note)
                                VALUES (@mid, @pid, @prev, @curr, @cons, @rtype, @maxS, @rdate, @uid, @note);
                                SELECT CAST(SCOPE_IDENTITY() AS INT);";

                        using (SqlCommand insR = new SqlCommand(insSql, conn, tx))
                        {
                            insR.Parameters.AddWithValue("@mid", item.MeterId);
                            insR.Parameters.AddWithValue("@pid", periodId);
                            insR.Parameters.AddWithValue("@prev", item.PreviousReading);
                            insR.Parameters.AddWithValue("@curr", item.CurrentReading);
                            if (cap.HasReadingVoidColumns) insR.Parameters.AddWithValue("@replOld", pendingOldCons);
                            insR.Parameters.AddWithValue("@cons", effCons);
                            insR.Parameters.AddWithValue("@rtype", effType);
                            insR.Parameters.AddWithValue("@maxS", item.MaxScale.HasValue ? (object)item.MaxScale.Value : DBNull.Value);
                            insR.Parameters.AddWithValue("@rdate", item.ReadingDate.Date);
                            insR.Parameters.AddWithValue("@uid", recordedBy.HasValue ? (object)recordedBy.Value : DBNull.Value);
                            insR.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(item.Note) ? (object)DBNull.Value : item.Note);
                            newReadingId = Convert.ToInt32(insR.ExecuteScalar());
                        }

                        if (cap.HasMeterReplacementsTable && pendingOldCons > 0m)
                        {
                            using (SqlCommand linkRepl = new SqlCommand(
                                "UPDATE dbo.meter_replacements SET consumed_in_reading_id = @rid WHERE new_meter_id = @mid AND consumed_in_reading_id IS NULL;", conn, tx))
                            {
                                linkRepl.Parameters.AddWithValue("@rid", newReadingId);
                                linkRepl.Parameters.AddWithValue("@mid", item.MeterId);
                                linkRepl.ExecuteNonQuery();
                            }
                        }

                        using (SqlCommand updM = new SqlCommand("UPDATE dbo.water_meters SET last_reading = @curr WHERE id = @mid", conn, tx))
                        {
                            updM.Parameters.AddWithValue("@curr", item.CurrentReading);
                            updM.Parameters.AddWithValue("@mid", item.MeterId);
                            updM.ExecuteNonQuery();
                        }
                        count++;
                    }
                    tx.Commit();
                    AppRepositories.LogActivity(AuthService.CurrentUser.FullName, "Nhập tệp Excel " + count + " bản ghi chỉ số", "reading", null);
                    return count;
                }
                catch
                {
                    tx.Rollback();
                    throw;
                }
            }
        }
    }
}
