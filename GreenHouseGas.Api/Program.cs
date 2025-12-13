using GreenHouseGas.Core.Repositories;
using GreenHouseGas.Core.Services;
using GreenHouseGas.Infrastructure.Persistence;
using GreenHouseGas.Infrastructure.Persistence.Repositories;
using GreenHouseGas.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

builder.Services.AddControllers();

// --- Configuración de Persistencia Dinámica ---
// Registramos el servicio de estado como Singleton para que sea compartido por toda la app.
builder.Services.AddSingleton<IPersistenceStateService, PersistenceStateService>();

// Registramos las implementaciones concretas de los repositorios.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddSingleton<InMemoryRepository>(); // Singleton para que guarde los datos en memoria
builder.Services.AddScoped<MySqlRepository>();     // Scoped porque depende de DbContext

// Registramos nuestro "Selector" como la implementación principal de IDataRepository.
builder.Services.AddScoped<IDataRepository, SwitchableDataRepository>();

builder.Services.AddScoped<CsvLoaderService>();
// --- Fin Configuración ---

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = configuration["Jwt:Issuer"],
        ValidAudience = configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]))
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();