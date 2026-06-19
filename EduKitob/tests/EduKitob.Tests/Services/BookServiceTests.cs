using EduKitob.Application.DTOs.Books;
using EduKitob.Domain.Entities;
using EduKitob.Infrastructure.Services;
using EduKitob.Tests.Helpers;
using FluentAssertions;
using Xunit;

namespace EduKitob.Tests.Services;

public class BookServiceTests
{
    private (BookService service, Guid catId, Guid nashId) SeedAndCreateService()
    {
        var db = TestDbContextFactory.Create();
        var category = new Category { Name = "Test", Slug = "test" };
        var user = new User
        {
            FullName = "Test Nashriyot",
            Phone = "+998900000000",
            PasswordHash = "x",
            Role = Domain.Enums.UserRole.Nashriyot
        };
        var nashriyot = new Nashriyot { UserId = user.Id, Name = "Test Nashriyot" };
        db.Categories.Add(category);
        db.Users.Add(user);
        db.Nashriyotlar.Add(nashriyot);
        db.SaveChanges();

        return (new BookService(db, new FakeAuditService()), category.Id, nashriyot.Id);
    }

    [Fact]
    public async Task CreateAsync_ShouldCreateBook_WhenValidData()
    {
        var (service, catId, nashId) = SeedAndCreateService();
        var dto = new CreateBookDto(
            "Test Book", "Test Author", "Description", null, null, 2025, 100,
            30000m, null, 50, nashId, catId
        );

        var result = await service.CreateAsync(dto);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data!.Title.Should().Be("Test Book");
        result.Data.Price.Should().Be(30000m);
        result.Data.StockQuantity.Should().Be(50);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnBook_WhenExists()
    {
        var (service, catId, nashId) = SeedAndCreateService();
        var created = await service.CreateAsync(new CreateBookDto(
            "Sample", null, null, null, null, null, null, 20000m, null, 10, nashId, catId));

        var result = await service.GetByIdAsync(created.Data!.Id);

        result.IsSuccess.Should().BeTrue();
        result.Data!.Title.Should().Be("Sample");
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNotFound_WhenIdInvalid()
    {
        var (service, _, _) = SeedAndCreateService();

        var result = await service.GetByIdAsync(Guid.NewGuid());

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task GetBooksAsync_ShouldFilterByCategory()
    {
        var (service, catId, nashId) = SeedAndCreateService();
        await service.CreateAsync(new CreateBookDto("Book 1", null, null, null, null, null, null, 10000m, null, 10, nashId, catId));
        await service.CreateAsync(new CreateBookDto("Book 2", null, null, null, null, null, null, 20000m, null, 10, nashId, catId));

        var result = await service.GetBooksAsync(new BookFilterDto(CategoryId: catId, PageSize: 100));

        result.IsSuccess.Should().BeTrue();
        result.Data!.Items.Should().HaveCount(2);
    }
}
