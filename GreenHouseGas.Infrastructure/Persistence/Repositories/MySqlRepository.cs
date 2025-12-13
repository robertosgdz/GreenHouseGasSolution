// Ubicación: src/GreenHouseGas.Infrastructure/Persistence/Repositories/MySqlRepository.cs

using GreenHouseGas.Core.Models;
using GreenHouseGas.Core.Repositories;
using Microsoft.EntityFrameworkCore; // ¡Importante! Necesitamos las herramientas de EF Core
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GreenHouseGas.Infrastructure.Persistence.Repositories
{
    public class MySqlRepository : IDataRepository
    {
        // A diferencia del repositorio en memoria (que usaba una lista estática), aquí inyectamos AppDbContext
        private readonly AppDbContext _context;

        public MySqlRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(GreenHouseGasEmission emission)
        {
            await _context.Emissions.AddAsync(emission);
            await _context.SaveChangesAsync(); // Guarda los cambios en la BD
        }

        public async Task AddRangeAsync(IEnumerable<GreenHouseGasEmission> emissions)
        {
            await _context.Emissions.AddRangeAsync(emissions);
            await _context.SaveChangesAsync();
        }

        public async Task ClearAllAsync()
        {
            // Borra todos los datos de ambas tablas. Usamos SQL crudo para eficiencia.
            await _context.Database.ExecuteSqlRawAsync("SET FOREIGN_KEY_CHECKS = 0; TRUNCATE TABLE YearlyData; TRUNCATE TABLE Emissions; SET FOREIGN_KEY_CHECKS = 1;");
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var emissionToDelete = await _context.Emissions.FindAsync(id);
            if (emissionToDelete != null)
            {
                _context.Emissions.Remove(emissionToDelete);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<IEnumerable<GreenHouseGasEmission>> GetAllAsync()
        {
            // Usamos Include para decirle a EF Core que también cargue los datos relacionados (YearlyEmissions).
            // Esto es el equivalente a un JOIN en SQL.
            return await _context.Emissions
                                 .Include(e => e.YearlyEmissions)
                                 .ToListAsync();
        }

        public async Task<GreenHouseGasEmission?> GetByIdAsync(int id)
        {
            // FindAsync es la forma más eficiente de buscar por clave primaria.
            return await _context.Emissions
                                 .Include(e => e.YearlyEmissions)
                                 .FirstOrDefaultAsync(e => e.Id == id);
        }

        // En src/GreenHouseGas.Infrastructure/Persistence/Repositories/MySqlRepository.cs

        public async Task UpdateAsync(GreenHouseGasEmission emission)
        {
            // 1. Buscamos la entidad existente en la base de datos, incluyendo su colección de hijos.
            //    A partir de este momento, 'existingEmission' y sus hijos están siendo "vigilados" por EF Core.
            var existingEmission = await _context.Emissions
                                                .Include(e => e.YearlyEmissions)
                                                .FirstOrDefaultAsync(e => e.Id == emission.Id);

            if (existingEmission != null)
            {
                // 2. Copiamos los valores de las propiedades simples (CountryName, SeriesName)
                //    del objeto que llega ('emission') al objeto que ya estamos vigilando ('existingEmission').
                existingEmission.CountryName = emission.CountryName;
                existingEmission.SeriesName = emission.SeriesName;

                // --- MANEJO AVANZADO DE LA COLECCIÓN DE HIJOS ---

                // 3. Identificamos los hijos que deben ser ELIMINADOS.
                //    Son aquellos que existen en la base de datos pero NO vienen en la lista del cliente.
                var yearlyDataToRemove = existingEmission.YearlyEmissions
                    .Where(existingYd => !emission.YearlyEmissions.Any(newYd => newYd.Id == existingYd.Id && newYd.Id != 0))
                    .ToList();

                _context.YearlyData.RemoveRange(yearlyDataToRemove);


                // 4. Identificamos y actualizamos los hijos que han sido MODIFICADOS o AÑADIDOS.
                foreach (var incomingYearlyData in emission.YearlyEmissions)
                {
                    // Buscamos si el hijo que llega del cliente ya existe en la base de datos.
                    var existingYearlyData = existingEmission.YearlyEmissions
                        .FirstOrDefault(yd => yd.Id == incomingYearlyData.Id && yd.Id != 0);

                    if (existingYearlyData != null)
                    {
                        // Si el hijo ya existe (MODIFICACIÓN), actualizamos sus valores.
                        existingYearlyData.Year = incomingYearlyData.Year;
                        existingYearlyData.Value = incomingYearlyData.Value;
                    }
                    else
                    {
                        // Si el hijo no existe (su Id será 0, es NUEVO), lo añadimos a la colección.
                        existingEmission.YearlyEmissions.Add(new YearlyData
                        {
                            Year = incomingYearlyData.Year,
                            Value = incomingYearlyData.Value
                            // EF Core se encargará de asignar el Id y el EmissionRecordId.
                        });
                    }
                }

                // 5. Guardamos todos los cambios (updates, deletes, inserts) en una sola transacción.
                await _context.SaveChangesAsync();
            }
        }
    }
}