using Dms.Core.Dtos;
using Dms.Core.Interfaces;
using Dms.Core.Queries;
using Dms.Web.DTOs;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Dms.Web.Controllers;

[Route("api/categories")]
public class CategoriesController(
    ICrudService<CategoryDto, CreateCategoryDto, UpdateCategoryDto> service,
    IValidator<PageQuery> pageValidator,
    IValidator<CreateCategoryDto> createValidator,
    IValidator<UpdateCategoryDto> updateValidator,
    IValidator<RowVersionRequest> deleteValidator)
    : CrudController<CategoryDto, CreateCategoryDto, UpdateCategoryDto>(
        service, pageValidator, createValidator, updateValidator, deleteValidator);
