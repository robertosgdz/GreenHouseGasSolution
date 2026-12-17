using System.ComponentModel.DataAnnotations;

// src/GreenHouseGas.Core/Models/YearlyData.cs
public class YearlyData
{
    public int Id { get; set; }
    [Range(1960, 2100, ErrorMessage = "El año debe estar entre 1960 y 2100.")]
    public int Year { get; set; }
    public double Value { get; set; }
    public int EmissionRecordId { get; set; } // Clave foránea para la relación
}