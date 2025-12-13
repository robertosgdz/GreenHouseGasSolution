using GreenHouseGas.Core.Models; // Necesario para usar 'YearlyData'
using System.Collections.Generic;

// Los Dtos (Data Transfer Objects) se utilizan para transferir datos entre capas de la aplicación. (frontend y backend)

namespace GreenHouseGas.Core.DTOs
{
    public class EmissionCreateDto
    {
        public string CountryName { get; set; }
        public string SeriesName { get; set; }
        public List<YearlyData> YearlyEmissions { get; set; } = new List<YearlyData>();
    }
}