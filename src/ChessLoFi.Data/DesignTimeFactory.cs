// Lets "dotnet ef migrations add" build the database model without running the app.

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ChessLoFi.Data;

public class DesignTimeFactory : IDesignTimeDbContextFactory<LibraryDbContext>
{
    public LibraryDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseSqlite("Data Source=design-time.db")
            .Options;
        return new LibraryDbContext(options);
    }
}
