using GreenHouseGas.Core.DTOs;
using GreenHouseGas.Core.Models;
using GreenHouseGas.Core.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic; 
using System.Linq;               
using System;                      
using System.Threading.Tasks;

namespace GreenHouseGas.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class EmissionsController : ControllerBase
    {
        private readonly IDataRepository _repository;

        public EmissionsController(IDataRepository repository)
        {
            _repository = repository;
        }

        // --- Operación READ ---
        [HttpGet]
        public async Task<IActionResult> GetAllEmissions()
        {
            var emissions = await _repository.GetAllAsync();
            return Ok(emissions);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetEmissionById(int id)
        {
            var emission = await _repository.GetByIdAsync(id);
            if (emission == null)
            {
                return NotFound();
            }
            return Ok(emission);
        }

        // --- Operación CREATE ---
        [HttpPost]
        public async Task<IActionResult> CreateEmissionSet([FromBody] List<GreenHouseGasEmission> newEmissions)
        {
            if (newEmissions == null || !newEmissions.Any())
            {
                return BadRequest("La lista de emisiones no puede estar vacía.");
            }
            await _repository.AddRangeAsync(newEmissions);
            return Ok(new { message = $"Se crearon {newEmissions.Count} registros para el nuevo país." });
        }

        // --- POST para crear UN SOLO registro (usado por WPF) ---
        [HttpPost("single")] // La ruta es /api/emissions/single
        public async Task<IActionResult> CreateSingleEmission([FromBody] EmissionCreateDto emissionDto)
        {
            if (emissionDto == null)
            {
                return BadRequest();
            }

            var newEmission = new GreenHouseGasEmission
            {
                CountryName = emissionDto.CountryName,
                SeriesName = emissionDto.SeriesName,
                YearlyEmissions = emissionDto.YearlyEmissions
            };

            await _repository.AddAsync(newEmission);

            return CreatedAtAction(nameof(GetEmissionById), new { id = newEmission.Id }, newEmission);
        }

        // --- Operación UPDATE ---
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateEmission(int id, [FromBody] GreenHouseGasEmission emissionToUpdate)
        {
            if (id != emissionToUpdate.Id)
            {
                return BadRequest("El ID de la ruta no coincide con el ID del cuerpo de la solicitud.");
            }

            if (await _repository.GetByIdAsync(id) == null)
            {
                return NotFound();
            }
            await _repository.UpdateAsync(emissionToUpdate);
            return NoContent();
        }

        // --- Operación DELETE ---
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEmission(int id)
        {
            var emissionToDelete = await _repository.GetByIdAsync(id);
            if (emissionToDelete == null)
            {
                return NotFound();
            }
            await _repository.DeleteAsync(id);
            return NoContent();
        }

        [HttpDelete("byCountry/{countryName}")]
        public async Task<IActionResult> DeleteEmissionsByCountry(string countryName)
        {
            if (string.IsNullOrWhiteSpace(countryName))
            {
                return BadRequest("El nombre del país no puede estar vacío.");
            }
            var allEmissions = await _repository.GetAllAsync();
            var emissionsToDelete = allEmissions
                .Where(e => e.CountryName.Equals(countryName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (emissionsToDelete.Count == 0)
            {
                return NotFound($"No se encontraron registros para el país '{countryName}'.");
            }
            foreach (var emission in emissionsToDelete)
            {
                await _repository.DeleteAsync(emission.Id);
            }
            return Ok(new { message = $"Se eliminaron {emissionsToDelete.Count} registros para el país '{countryName}'." });
        }
    }
}