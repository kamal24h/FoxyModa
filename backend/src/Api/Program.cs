using FoxyModa.Identity.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddDbContext<IdentityDbContext>(options =>
    IdentityDatabase.Configure(options, builder.Configuration.GetConnectionString("FoxyModa")
        ?? throw new InvalidOperationException("Set ConnectionStrings__FoxyModa")));
builder.AddStorefront();
var app = builder.Build();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapStorefront();
app.MapControllers();
app.Run();
