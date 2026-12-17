using GreenHouseGas.Core.Services;
using Microsoft.Extensions.Configuration;

namespace GreenHouseGas.Infrastructure.Services
{
    public class PersistenceStateService : IPersistenceStateService
    {
        // El sistema de persistencia inicial se lee del fichero de configuración (clave "PersistenceMode").
        // Después se puede cambiar en caliente desde los clientes.
        public PersistenceStateService(IConfiguration configuration)
        {
            var modo = configuration["PersistenceMode"];
            CurrentMode = Enum.TryParse<PersistenceMode>(modo, ignoreCase: true, out var leido)
                ? leido
                : PersistenceMode.InMemory;
        }

        public PersistenceMode CurrentMode { get; set; }
    }
}
