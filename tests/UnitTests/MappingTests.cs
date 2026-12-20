using Dms.Core.Dtos;
using Dms.Domain.Entities;
using Dms.Web.DTOs;
using Dms.Web.Mapping;
using Mapster;

namespace Dms.UnitTests;

public class MappingTests
{
    private static readonly TypeAdapterConfig Mapping = MappingConfiguration.Create();

    [Fact]
    public void Category_MapsToDto()
    {
        var category = new Category { Name = "Legal", Description = "Contracts" };

        var dto = category.Adapt<CategoryDto>(Mapping);

        Assert.Equal((category.Id, "Legal", "Contracts"), (dto.Id, dto.Name, dto.Description));
    }

    [Fact]
    public void CreateCategory_SetsNormalizedNameAndNewId()
    {
        var category = new CreateCategoryDto(" Legal ", null).Adapt<Category>(Mapping);

        Assert.Equal("Legal", category.Name);
        Assert.Equal("LEGAL", category.NormalizedName);
        Assert.NotEqual(Guid.Empty, category.Id);
    }

    [Fact]
    public void UpdateCategory_DoesNotOverwriteIdOrConcurrencyToken()
    {
        var category = new Category { Name = "Old" };
        var id = category.Id;

        new UpdateCategoryDto("New", "Text", [1, 2, 3, 4, 5, 6, 7, 8]).Adapt(category, Mapping);

        Assert.Equal("New", category.Name);
        Assert.Equal("NEW", category.NormalizedName);
        Assert.Equal(id, category.Id);
        Assert.Empty(category.RowVersion);
    }

    [Fact]
    public void UpdateDocumentRequest_MapsAllFields()
    {
        var request = new UpdateDocumentRequest("Title", Guid.NewGuid(), [1, 2, 3, 4, 5, 6, 7, 8]);

        var input = request.Adapt<UpdateDocumentDto>(Mapping);

        Assert.Equal(request.Title, input.Title);
        Assert.Equal(request.CategoryId, input.CategoryId);
        Assert.Equal(request.RowVersion, input.RowVersion);
    }
}
