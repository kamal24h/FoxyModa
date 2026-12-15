using FoxyModa.Identity.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddDbContext<IdentityDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("FoxyModa")
        ?? throw new InvalidOperationException("Set ConnectionStrings__FoxyModa"),
        db => db.MigrationsHistoryTable("__EFMigrationsHistory", "identity")));
var app = builder.Build();
app.MapControllers();
app.Run();
