using GreenHouseGas.Core.Models;
using GreenHouseGas.Core.Repositories;
using GreenHouseGas.Core.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GreenHouseGas.Infrastructure.Persistence.Repositories
{
    public class SwitchableDataRepository : IDataRepository
    {
        private readonly IPersistenceStateService _stateService;
        private readonly InMemoryRepository _inMemoryRepo;
        private readonly MySqlRepository _mySqlRepo;

        public SwitchableDataRepository(IPersistenceStateService stateService, InMemoryRepository inMemoryRepo, MySqlRepository mySqlRepo)
        {
            _stateService = stateService;
            _inMemoryRepo = inMemoryRepo;
            _mySqlRepo = mySqlRepo;
        }

        // Para cada método, simplemente elegimos el repositorio correcto y delegamos la llamada
        private IDataRepository CurrentRepository =>
            _stateService.CurrentMode == PersistenceMode.MySql ? _mySqlRepo : _inMemoryRepo;

        public Task AddAsync(GreenHouseGasEmission emission) => CurrentRepository.AddAsync(emission);
        public Task AddRangeAsync(IEnumerable<GreenHouseGasEmission> emissions) => CurrentRepository.AddRangeAsync(emissions);
        public Task ClearAllAsync() => CurrentRepository.ClearAllAsync();
        public Task DeleteAsync(int id) => CurrentRepository.DeleteAsync(id);
        public Task<IEnumerable<GreenHouseGasEmission>> GetAllAsync() => CurrentRepository.GetAllAsync();
        public Task<GreenHouseGasEmission?> GetByIdAsync(int id) => CurrentRepository.GetByIdAsync(id);
        public Task UpdateAsync(GreenHouseGasEmission emission) => CurrentRepository.UpdateAsync(emission);
    }
}