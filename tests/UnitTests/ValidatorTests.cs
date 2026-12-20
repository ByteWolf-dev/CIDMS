using Dms.Core.Data;
using Dms.Core.Dtos;
using Dms.Core.Queries;
using Dms.Web.DTOs;
using Dms.Web.Validators;
using Microsoft.AspNetCore.Http;

namespace Dms.UnitTests;

public class ValidatorTests
{
    private static readonly byte[] ValidToken = new byte[8];

    [Fact]
    public async Task UploadDocument_ValidPdf_IsAccepted()
    {
        Assert.True(await IsUploadValidAsync("report.pdf", SamplePdf.Create("Report")));
    }

    [Theory]
    [InlineData("report.txt", "%PDF-1.4")]
    [InlineData("report.pdf", "plain text")]
    [InlineData("report.pdf", "%PD")]
    [InlineData("report.pdf", "")]
    public async Task UploadDocument_NotAPdf_IsRefused(string fileName, string content)
    {
        Assert.False(await IsUploadValidAsync(fileName, System.Text.Encoding.ASCII.GetBytes(content)));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public async Task UploadDocument_SizeLimit_IsTenMiB(int extraBytes, bool expected)
    {
        var content = new byte[PdfFileValidator.MaxFileSizeBytes + extraBytes];
        "%PDF-"u8.CopyTo(content);

        Assert.Equal(expected, await IsUploadValidAsync("large.pdf", content));
    }

    [Fact]
    public async Task UploadDocument_MissingFields_ReportsEachField()
    {
        var result = await new UploadDocumentRequestValidator().ValidateAsync(new UploadDocumentRequest());

        Assert.Equal(["CategoryId", "File", "Title"], result.Errors.Select(e => e.PropertyName).Distinct().Order());
    }

    [Fact]
    public async Task UploadVersion_FileError_IsReportedForTheFileField()
    {
        var request = new UploadVersionRequest { ChangeDescription = "Change", File = CreateFile("a.txt", [1]) };

        var result = await new UploadVersionRequestValidator().ValidateAsync(request);

        Assert.Equal("File", Assert.Single(result.Errors).PropertyName);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("Signature missing", true)]
    public void RejectVersion_NeedsReason(string reason, bool expected)
    {
        var result = new RejectVersionRequestValidator().Validate(new RejectVersionRequest(reason, ValidToken));

        Assert.Equal(expected, result.IsValid);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(new byte[] { 1, 2, 3 })]
    public void RowVersion_WrongLength_IsRefused(byte[]? token)
    {
        Assert.False(new RowVersionRequestValidator().Validate(new RowVersionRequest { RowVersion = token! }).IsValid);
    }

    [Theory]
    [InlineData(1, 20, "title", true)]
    [InlineData(0, 20, "title", false)]
    [InlineData(1, 101, "title", false)]
    [InlineData(1, 20, "fileContent", false)]
    public void DocumentQuery_ChecksPagingAndSortField(int page, int pageSize, string sortBy, bool expected)
    {
        var query = new DocumentQuery { Page = page, PageSize = pageSize, SortBy = sortBy };

        Assert.Equal(expected, new DocumentQueryValidator().Validate(query).IsValid);
    }

    [Fact]
    public void Category_TooLongName_IsRefused()
    {
        Assert.False(new CreateCategoryDtoValidator().Validate(new CreateCategoryDto(new string('a', 101), null)).IsValid);
    }

    private static async Task<bool> IsUploadValidAsync(string fileName, byte[] content)
    {
        var request = new UploadDocumentRequest
        {
            Title = "Title",
            CategoryId = Guid.NewGuid(),
            File = CreateFile(fileName, content)
        };
        return (await new UploadDocumentRequestValidator().ValidateAsync(request)).IsValid;
    }

    private static FormFile CreateFile(string name, byte[] content) =>
        new(new MemoryStream(content), 0, content.Length, "file", name);
}
