using Helpdesk.Application.Abstractions;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Helpdesk.UnitTests.Application;

/// <summary>A real EF Core model on in-memory SQLite: fast, and closer to production than the InMemory provider.</summary>
internal sealed class TestDb : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestDb()
    {
        _connection.Open();
        Context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options);
        Context.Database.EnsureCreated();
    }

    public AppDbContext Context { get; }

    public User AddUser(string email, UserRole role)
    {
        var user = new User(email, email.Split('@')[0], role);
        user.SetPasswordHash("hash");
        Context.Users.Add(user);
        Context.SaveChanges();
        return user;
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}

internal sealed class FakeCurrentUser(User user) : ICurrentUser
{
    public int Id => user.Id;
    public UserRole Role => user.Role;
}
