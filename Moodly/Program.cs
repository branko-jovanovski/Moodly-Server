using Microsoft.EntityFrameworkCore;
using Moodly.Data;
using Moodly.Services;

// 1. Učitavamo .env fajl (MOODLE_API_URL i MOODLE_TOKEN)
DotNetEnv.Env.Load();

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 2. Povezujemo SQLite bazu podataka (automatski kreira fajl moodly.db)
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=moodly.db"));

// 3. Registrujemo naš Moodle servis
builder.Services.AddHttpClient<MoodleService>();

var app = builder.Build();

// 4. Automatski kreiramo tabele u SQLite bazi ako ne postoje (radi i na Mac-u i na Windows-u!)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Moodly API v1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();