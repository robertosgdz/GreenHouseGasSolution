using System;

using System.Linq;
using System.Text;


// Ubicación: src/GreenHouseGas.Core/Repositories/IDataRepository.cs

using GreenHouseGas.Core.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GreenHouseGas.Core.Repositories
{
    public interface IDataRepository
    {
        // Método para obtener todos los datos 
        Task<IEnumerable<GreenHouseGasEmission>> GetAllAsync();

        // Método para obtener los datos por ID (Puede devolver null por ?)
        Task<GreenHouseGasEmission?> GetByIdAsync(int id);

        // Reciben la entidad completa GreenHouseGasEmission para agregar un nuevo dato
        Task AddAsync(GreenHouseGasEmission emission);

        // Es fundamental para la carga masiva del fichero de Kaggle y enviar una lista de datos completa
        Task AddRangeAsync(IEnumerable<GreenHouseGasEmission> emissions);

        // Reciben la entidad completa GreenHouseGasEmission para actualizar un dato existente
        Task UpdateAsync(GreenHouseGasEmission emission);

        // Método para eliminar un dato por su Id
        Task DeleteAsync(int id);

        // Un método para limpiar los datos
        Task ClearAllAsync();
    }
}