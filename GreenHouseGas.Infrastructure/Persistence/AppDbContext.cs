// Ubicación: src/GreenHouseGas.Infrastructure/Persistence/AppDbContext.cs

using GreenHouseGas.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace GreenHouseGas.Infrastructure.Persistence
{
    public class AppDbContext : DbContext
    {
        // El constructor es necesario para que la inyección de dependencias funcione.
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Cada DbSet<T> representa una tabla en nuestra base de datos.
        // El nombre de la propiedad será el nombre de la tabla por defecto.
        public DbSet<GreenHouseGasEmission> Emissions { get; set; }
        public DbSet<YearlyData> YearlyData { get; set; }

        // (Opcional pero recomendado) Configuramos explícitamente las relaciones.
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Le decimos a EF Core que hay una relación de "uno a muchos":
            // Una GreenHouseGasEmission tiene muchas YearlyData.
            modelBuilder.Entity<GreenHouseGasEmission>()
                .HasMany(e => e.YearlyEmissions) // La propiedad de colección en el modelo principal
                .WithOne()                       // Cada YearlyData se relaciona con un GreenHouseGasEmission
                .HasForeignKey(yd => yd.EmissionRecordId); // La clave foránea en la tabla secundaria
        }
    }
}