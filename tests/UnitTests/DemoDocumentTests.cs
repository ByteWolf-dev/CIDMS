using Dms.Core.Data;
using Dms.Core.Services;

namespace Dms.UnitTests;

public class DemoDocumentTests
{
    [Fact]
    public void EveryDemoVersion_HasItsOwnPdfFile()
    {
        foreach (var document in DemoDocuments.All)
        {
            var files = document.Versions
                .Select((_, index) => DemoDocuments.ReadFile(document.FileName(index + 1)))
                .ToList();

            Assert.All(files, file => Assert.True(file.AsSpan().StartsWith("%PDF-"u8)));
            Assert.Equal(files.Count, files.Select(FileHasher.ComputeSha256).Distinct().Count());
            Assert.NotEqual(document.Owner, document.Reviewer);
        }
    }
}
