using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// src/GreenHouseGas.Core/Models/YearlyData.cs
public class YearlyData
{
    public int Id { get; set; }
    public int Year { get; set; }
    public double Value { get; set; }
    public int EmissionRecordId { get; set; } // Clave foránea para la relación
}