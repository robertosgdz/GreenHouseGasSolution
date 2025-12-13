using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GreenHouseGas.Core.Services
{
    // Indica el modo de persistencia actual, enum mejor que string para evitar errores de tipeo
    public enum PersistenceMode { InMemory, MySql }

    // Servicio para gestionar el estado de persistencia
    public interface IPersistenceStateService
    {
        PersistenceMode CurrentMode { get; set; }
    }
}