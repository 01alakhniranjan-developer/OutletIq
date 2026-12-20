using Microsoft.EntityFrameworkCore;
using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Application.Common.Interfaces;
using OutletIQ.Application.Common.Security;
using OutletIQ.Domain.Entities;

namespace OutletIQ.Application.Features.Catalog;

/// <summary>Categories and items (the head-office product master).</summary>
public interface ICatalogService
{
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct);
    Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct);
    Task<IReadOnlyList<ItemDto>> GetItemsAsync(CancellationToken ct);
    Task<ItemDto> CreateItemAsync(CreateItemRequest request, CancellationToken ct);
    Task<ItemDto> UpdateItemAsync(Guid id, UpdateItemRequest request, CancellationToken ct);
}

internal sealed class CatalogService(IAppDbContext db, IAuditWriter audit) : ICatalogService
{
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct) =>
        await db.Categories.AsNoTracking().OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name)).ToListAsync(ct);

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();
        if (await db.Categories.AnyAsync(c => c.Name.ToLower() == name.ToLower(), ct))
            throw new ConflictException($"Category '{name}' already exists.");

        var category = new Category(name);
        db.Categories.Add(category);
        audit.Write(nameof(Category), category.Id, "Created", request);
        await db.SaveChangesAsync(ct);
        return new CategoryDto(category.Id, category.Name);
    }

    public async Task<IReadOnlyList<ItemDto>> GetItemsAsync(CancellationToken ct) =>
        await db.Items.AsNoTracking().OrderBy(i => i.Name)
            .Select(i => new ItemDto(i.Id, i.Sku, i.Name, i.CategoryId, i.Category!.Name, i.GstRate, i.Unit, i.IsActive))
            .ToListAsync(ct);

    public async Task<ItemDto> CreateItemAsync(CreateItemRequest request, CancellationToken ct)
    {
        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await db.Items.AnyAsync(i => i.Sku == sku, ct))
            throw new ConflictException($"SKU '{sku}' already exists.");
        await EnsureCategoryExistsAsync(request.CategoryId, ct);

        var item = new Item(sku, request.Name, request.CategoryId, request.GstRate, request.Unit);
        db.Items.Add(item);
        audit.Write(nameof(Item), item.Id, "Created", request);
        await db.SaveChangesAsync(ct);
        return await GetItemDtoAsync(item.Id, ct);
    }

    public async Task<ItemDto> UpdateItemAsync(Guid id, UpdateItemRequest request, CancellationToken ct)
    {
        var item = await db.Items.FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new NotFoundException(nameof(Item), id);
        await EnsureCategoryExistsAsync(request.CategoryId, ct);

        var before = new { item.Name, item.CategoryId, item.GstRate, item.Unit, item.IsActive };
        item.Update(request.Name, request.CategoryId, request.GstRate, request.Unit, request.IsActive);
        audit.Write(nameof(Item), item.Id, "Updated", new { before, after = request });
        await db.SaveChangesAsync(ct);
        return await GetItemDtoAsync(item.Id, ct);
    }

    private async Task EnsureCategoryExistsAsync(Guid categoryId, CancellationToken ct)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId, ct))
            throw new NotFoundException(nameof(Category), categoryId);
    }

    private Task<ItemDto> GetItemDtoAsync(Guid id, CancellationToken ct) =>
        db.Items.AsNoTracking().Where(i => i.Id == id)
            .Select(i => new ItemDto(i.Id, i.Sku, i.Name, i.CategoryId, i.Category!.Name, i.GstRate, i.Unit, i.IsActive))
            .FirstAsync(ct);
}
