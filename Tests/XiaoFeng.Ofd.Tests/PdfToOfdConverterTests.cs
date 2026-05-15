using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;
using XiaoFeng.Ofd.Converters;
using XiaoFeng.Ofd.Graph;
using XiaoFeng.Ofd.Internal;

namespace XiaoFeng.Ofd.Tests
{
    public class PdfToOfdConverterTests
    {
        [Fact]
        public void Convert_WithMissingPdf_ReturnsFailureResult()
        {
            var converter = new PdfToOfdConverter();
            var result = converter.Convert("missing.pdf", "missing.ofd");

            Assert.False(result.Success);
            Assert.NotEmpty(result.Errors);
        }

        [Fact]
        public void Convert_TestPdf_CreatesReadableOfd()
        {
            var rootPath = Path.GetFullPath(Path.Combine(System.AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
            var pdfPath = Path.Combine(rootPath, "Test", "test.pdf");
            var ofdPath = Path.Combine(Path.GetTempPath(), $"pdf-to-ofd-test-{System.Guid.NewGuid():N}.ofd");
            if (File.Exists(ofdPath)) File.Delete(ofdPath);

            var converter = new PdfToOfdConverter();
            var result = converter.Convert(pdfPath, ofdPath);

            Assert.True(result.Success);
            Assert.True(File.Exists(ofdPath));
            Assert.True(result.PageCount > 0);
            Assert.True(result.TextObjectCount > 0);
            Assert.True(result.PathObjectCount > 0);

            using (var ofd = new OFDDocument(ofdPath))
            {
                Assert.True(ofd.Pages.Count > 0);
                Assert.Contains(ofd.Pages[0].Content, a => a.PageBlock != null && a.PageBlock.Exists(b => b is PathObject));
            }
        }

        [Fact]
        public void Convert_TestPdf_WritesPathDataInLocalBoundaryCoordinates()
        {
            var rootPath = Path.GetFullPath(Path.Combine(System.AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
            var pdfPath = Path.Combine(rootPath, "Test", "test.pdf");
            var ofdPath = Path.Combine(Path.GetTempPath(), $"pdf-to-ofd-path-test-{System.Guid.NewGuid():N}.ofd");
            if (File.Exists(ofdPath)) File.Delete(ofdPath);

            var converter = new PdfToOfdConverter();
            var result = converter.Convert(pdfPath, ofdPath);

            Assert.True(result.Success);

            var contentXml = this.ReadZipEntryText(ofdPath, "Doc_0/Pages/Page_0/Content.xml");
            var matches = Regex.Matches(
                contentXml,
                "<ofd:PathObject[^>]*Boundary=\"(?<boundary>[^\"]+)\"[^>]*><ofd:StrokeColor[^>]*/><ofd:AbbreviatedData>(?<data>[^<]+)</ofd:AbbreviatedData></ofd:PathObject>");

            Assert.NotEmpty(matches);

            var hasLocalPath = matches
                .Select(match => new
                {
                    Boundary = this.ParseNumbers(match.Groups["boundary"].Value),
                    Data = match.Groups["data"].Value
                })
                .Where(item => item.Boundary.Length >= 4)
                .Any(item => this.IsLocalBoundaryPath(item.Boundary[2], item.Boundary[3], item.Data));

            Assert.True(hasLocalPath);
        }

        [Fact]
        public void Convert_TestPdfStream_CreatesOfdBytes()
        {
            var rootPath = Path.GetFullPath(Path.Combine(System.AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
            var pdfPath = Path.Combine(rootPath, "Test", "test.pdf");
            using (var pdfStream = File.OpenRead(pdfPath))
            using (var ofdStream = new MemoryStream())
            {
                var converter = new PdfToOfdConverter();
                var result = converter.Convert(pdfStream, ofdStream);

                Assert.True(result.Success);
                Assert.True(ofdStream.Length > 0);
            }
        }

        [Fact]
        public void ManualFixture_GeneratesTestOfd()
        {
            var rootPath = Path.GetFullPath(Path.Combine(System.AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
            var pdfPath = Path.Combine(rootPath, "Test", "test.pdf");
            var ofdPath = Path.Combine(rootPath, "Test", "test.ofd");

            var converter = new PdfToOfdConverter();
            var result = converter.Convert(pdfPath, ofdPath);

            Assert.True(result.Success);
            Assert.True(File.Exists(ofdPath));
        }

        /// <summary>
        /// 读取压缩包中的文本条目
        /// </summary>
        /// <param name="zipPath">压缩包路径</param>
        /// <param name="entryName">条目名称</param>
        /// <returns>文本内容</returns>
        private string ReadZipEntryText(string zipPath, string entryName)
        {
            using var archive = ZipFile.OpenRead(zipPath);
            var entry = archive.GetEntry(entryName);
            Assert.NotNull(entry);
            using var stream = entry.Open();
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        /// <summary>
        /// 解析数值数组
        /// </summary>
        /// <param name="value">原始字符串</param>
        /// <returns>数值数组</returns>
        private float[] ParseNumbers(string value)
        {
            return value
                .Split(' ', System.StringSplitOptions.RemoveEmptyEntries)
                .Select(part => float.Parse(part, System.Globalization.CultureInfo.InvariantCulture))
                .ToArray();
        }

        /// <summary>
        /// 判断路径数据是否位于对象局部坐标系
        /// </summary>
        /// <param name="width">边界宽度</param>
        /// <param name="height">边界高度</param>
        /// <param name="data">路径数据</param>
        /// <returns>是否为局部坐标</returns>
        private bool IsLocalBoundaryPath(float width, float height, string data)
        {
            var commands = data.Split(' ', System.StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i + 2 < commands.Length; i++)
            {
                if (commands[i] != "M" && commands[i] != "L") continue;
                if (!float.TryParse(commands[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x)) continue;
                if (!float.TryParse(commands[i + 2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y)) continue;
                if (x >= 0F && x <= width + 0.5F && y >= 0F && y <= height + 0.5F)
                    return true;
            }

            return false;
        }
    }
}
