using Dms.Core.Dtos;
using Dms.Domain.Entities;
using Dms.Web.DTOs;
using Mapster;

namespace Dms.Web.Mapping;

/// <summary>All Mapster rules in one place.</summary>
public static class MappingConfiguration
{
    public static TypeAdapterConfig Create()
    {
        var config = new TypeAdapterConfig();

        config.NewConfig<Category, CategoryDto>();
        config.NewConfig<UpdateDocumentRequest, UpdateDocumentDto>();

        // Only name and description may come from the client. The concurrency token is handled explicitly
        // in CrudService; mapping it here would overwrite the value EF Core has to compare.
        config.NewConfig<CreateCategoryDto, Category>()
            .Ignore(category => category.Id, category => category.NormalizedName, category => category.RowVersion);
        config.NewConfig<UpdateCategoryDto, Category>()
            .Ignore(category => category.Id, category => category.NormalizedName, category => category.RowVersion);

        config.Compile();
        return config;
    }
}
