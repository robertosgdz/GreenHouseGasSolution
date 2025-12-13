using GreenHouseGas.Core.Services;
namespace GreenHouseGas.Infrastructure.Services
{
    public class PersistenceStateService : IPersistenceStateService
    {
        // Por defecto, empezamos en memoria.
        public PersistenceMode CurrentMode { get; set; } = PersistenceMode.InMemory;
    }
}