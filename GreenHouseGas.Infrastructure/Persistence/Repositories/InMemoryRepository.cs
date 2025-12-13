using System;


// Ubicación: src/GreenHouseGas.Infrastructure/Persistence/Repositories/InMemoryRepository.cs

using GreenHouseGas.Core.Models;
using GreenHouseGas.Core.Repositories;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace GreenHouseGas.Infrastructure.Persistence.Repositories
{   //Esto garantiza que tiene los mismos métodos que tendrá tu repositorio de MySQL
    public class InMemoryRepository : IDataRepository
    {
        // Usamos una lista estática para que los datos persistan mientras la aplicación esté en ejecución.
        // Es una forma de simular una base de datos en memoria.
        private static readonly List<GreenHouseGasEmission> _data = new List<GreenHouseGasEmission>();

        // Un contador simple para simular los IDs autoincrementales de una base de datos.
        private static int _nextId = 1;

        public Task AddAsync(GreenHouseGasEmission emission)
        {
            // Sincronizamos el acceso a la lista para evitar problemas si hubiera múltiples peticiones a la vez.
            lock (_data)
            {
                emission.Id = _nextId++;
                _data.Add(emission);
            }
            return Task.CompletedTask;
        }

        public Task AddRangeAsync(IEnumerable<GreenHouseGasEmission> emissions)
        {
            lock (_data)
            {
                foreach (var emission in emissions)
                {
                    emission.Id = _nextId++;
                    _data.Add(emission);
                }
            }
            return Task.CompletedTask;
        }

        public Task ClearAllAsync()
        {
            lock (_data)
            {
                _data.Clear();
                _nextId = 1; // Reseteamos el contador de IDs
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(int id)
        {
            lock (_data)
            {
                // Es el equivalente en C# a SELECT * FROM emissions WHERE Id = id LIMIT 1 (LINQ)
                var emissionToRemove = _data.FirstOrDefault(e => e.Id == id);
                if (emissionToRemove != null)
                {
                    _data.Remove(emissionToRemove);
                }
            }
            return Task.CompletedTask;
        }

        public Task<IEnumerable<GreenHouseGasEmission>> GetAllAsync()
        {
            // Devolvemos una copia de la lista para que no se pueda modificar desde fuera.
            IEnumerable<GreenHouseGasEmission> result;
            lock (_data)
            {
                result = _data.ToList();
            }
            return Task.FromResult(result);
        }

        public Task<GreenHouseGasEmission?> GetByIdAsync(int id)
        {
            GreenHouseGasEmission? result;
            lock (_data)
            {
                result = _data.FirstOrDefault(e => e.Id == id);
            }
            return Task.FromResult(result);
        }

        public Task UpdateAsync(GreenHouseGasEmission emission)
        {
            lock (_data)
            {
                var existingEmission = _data.FirstOrDefault(e => e.Id == emission.Id);
                if (existingEmission != null)
                {
                    // Simple reemplazo en memoria
                    existingEmission.CountryName = emission.CountryName;
                    existingEmission.SeriesName = emission.SeriesName;

                    // Reemplazamos el nombre de la propiedad
                    existingEmission.YearlyEmissions = emission.YearlyEmissions;
                }
            }
            return Task.CompletedTask;
        }
    }
}