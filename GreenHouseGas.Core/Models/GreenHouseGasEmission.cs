using System.ComponentModel.DataAnnotations;

// src/GreenHouseGas.Core/Models/GreenHouseGasEmission.cs
using System.Collections.Generic;

namespace GreenHouseGas.Core.Models
{
    public class GreenHouseGasEmission
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "El país es obligatorio.")]
        [MinLength(2, ErrorMessage = "El país debe tener al menos 2 letras.")]
        public string CountryName { get; set; } = "";
        [Required(ErrorMessage = "La serie es obligatoria.")]
        public string SeriesName { get; set; } = "";
        public List<YearlyData> YearlyEmissions { get; set; } = new List<YearlyData>();
    }
}