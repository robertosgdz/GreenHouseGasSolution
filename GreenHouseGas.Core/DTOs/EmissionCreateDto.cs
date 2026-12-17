using GreenHouseGas.Core.Models; // Necesario para usar 'YearlyData'
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

// Los Dtos (Data Transfer Objects) se utilizan para transferir datos entre capas de la aplicación. (frontend y backend)

namespace GreenHouseGas.Core.DTOs
{
    public class EmissionCreateDto
    {
        [Required(ErrorMessage = "El país es obligatorio.")]
        [MinLength(2, ErrorMessage = "El país debe tener al menos 2 letras.")]
        public string CountryName { get; set; } = "";
        [Required(ErrorMessage = "La serie es obligatoria.")]
        public string SeriesName { get; set; } = "";
        public List<YearlyData> YearlyEmissions { get; set; } = new List<YearlyData>();
    }
}