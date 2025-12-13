using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


// src/GreenHouseGas.Core/Models/GreenHouseGasEmission.cs
using System.Collections.Generic;

namespace GreenHouseGas.Core.Models
{
    public class GreenHouseGasEmission
    {
        public int Id { get; set; }
        public string CountryName { get; set; }
        public string SeriesName { get; set; }
        public List<YearlyData> YearlyEmissions { get; set; } = new List<YearlyData>();
    }
}