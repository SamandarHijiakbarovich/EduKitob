using EduKitob.Application.Common;
using EduKitob.Application.DTOs.Books;

namespace EduKitob.Application.Services.Interfaces;

public interface IBookService
{
    Task<Result<PagedResult<BookListDto>>> GetBooksAsync(BookFilterDto filter, CancellationToken ct = default);
    Task<Result<BookDto>> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Result<BookDto>> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<Result<BookDto>> CreateAsync(CreateBookDto dto, CancellationToken ct = default);
    Task<Result<BookDto>> UpdateAsync(Guid id, UpdateBookDto dto, CancellationToken ct = default);
    Task<Result<bool>> DeleteAsync(Guid id, CancellationToken ct = default);
    Task<Result<List<BookListDto>>> GetFeaturedAsync(int count = 10, CancellationToken ct = default);
    Task<Result<List<BookListDto>>> GetByNashriyotAsync(Guid nashriyotId, CancellationToken ct = default);
    Task<Result<List<BookListDto>>> SearchAsync(string query, CancellationToken ct = default);
}
