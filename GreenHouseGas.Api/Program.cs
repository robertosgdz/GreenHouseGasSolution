using GreenHouseGas.Api;
using GreenHouseGas.Core.Repositories;
using GreenHouseGas.Core.Services;
using GreenHouseGas.Infrastructure.Persistence;
using GreenHouseGas.Infrastructure.Persistence.Repositories;
using GreenHouseGas.Infrastructure.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

// --- 1. CLAVE PARA FIRMAR LOS TOKENS ---
// No se guarda en el repositorio. Si no se ha configurado, se genera una al arrancar:
// los tokens dejan de valer al reiniciar la API y los clientes vuelven a iniciar sesión.
var claveJwt = configuration["Jwt:Key"];
var claveGenerada = string.IsNullOrWhiteSpace(claveJwt) || Encoding.UTF8.GetByteCount(claveJwt) < 32;
if (claveGenerada)
{
    claveJwt = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
    configuration["Jwt:Key"] = claveJwt;
}

builder.Services.AddControllers();

// --- 2. PERSISTENCIA ---
// El modo inicial (InMemory o MySql) se lee de la configuración.
builder.Services.AddSingleton<IPersistenceStateService, PersistenceStateService>();

// La versión de MySQL se indica en la configuración en vez de detectarla:
// así la API arranca y funciona en memoria aunque MySQL esté apagado.
// La contraseña de MySQL se guarda fuera del repositorio (secretos de usuario o variable de entorno MySqlClave)
var conexionMySql = new MySqlConnector.MySqlConnectionStringBuilder(configuration.GetConnectionString("DefaultConnection") ?? "");
if (!string.IsNullOrEmpty(configuration["MySqlClave"])) conexionMySql.Password = configuration["MySqlClave"];
var connectionString = conexionMySql.ConnectionString;
var versionMySql = new MySqlServerVersion(Version.Parse(configuration["MySqlVersion"] ?? "8.4.0"));
builder.Services.AddDbContext<AppDbContext>(options => options.UseMySql(connectionString, versionMySql));

builder.Services.AddSingleton<InMemoryRepository>(); // Singleton para que guarde los datos en memoria
builder.Services.AddScoped<MySqlRepository>();     // Scoped porque depende de DbContext
builder.Services.AddScoped<IDataRepository, SwitchableDataRepository>();
builder.Services.AddScoped<CsvLoaderService>();

// --- 3. AUTENTICACIÓN JWT ---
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
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(claveJwt!))
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (claveGenerada)
    app.Logger.LogWarning("No hay Jwt:Key configurada: se usa una clave temporal hasta que se reinicie la API.");

// Si se arranca en modo MySql, se crea o actualiza la base de datos
if (app.Services.GetRequiredService<IPersistenceStateService>().CurrentMode == PersistenceMode.MySql)
{
    try
    {
        using var scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }
    catch (Exception ex) when (ErroresMySql.EsDeConexion(ex))
    {
        app.Logger.LogWarning("MySQL no responde. La API arranca igualmente: cambia a InMemory o enciende MySQL.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Si MySQL se cae, se responde con un mensaje claro en vez de con un error interno
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex) when (ErroresMySql.EsDeConexion(ex) && !context.Response.HasStarted)
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await context.Response.WriteAsJsonAsync(new { message = ErroresMySql.Mensaje });
    }
});

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Necesario para que los tests puedan arrancar la API
public partial class Program { }
