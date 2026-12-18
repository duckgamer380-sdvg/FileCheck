using Microsoft.EntityFrameworkCore;

namespace FileCheck.Core.Data;

/// <summary>Фабрика контекстов: каждая операция работает со своим короткоживущим DbContext.</summary>
public sealed class FileCheckDbContextFactory : IDbContextFactory<FileCheckDbContext>
{
    private readonly DbContextOptions<FileCheckDbContext> _options;

    public FileCheckDbContextFactory(DbContextOptions<FileCheckDbContext> options)
    {
        _options = options;
    }

    public FileCheckDbContext CreateDbContext() => new(_options);
}
