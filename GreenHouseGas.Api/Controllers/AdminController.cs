// Ubicación: src/GreenHouseGas.Api/Controllers/AdminController.cs

using GreenHouseGas.Core.Repositories;
using GreenHouseGas.Core.Services; // <-- AÑADIR: Para usar IPersistenceStateService
using GreenHouseGas.Infrastructure.Persistence;
using GreenHouseGas.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Threading.Tasks;

namespace GreenHouseGas.Api.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class AdminController : ControllerBase
    {
        private readonly IDataRepository _repository;
        private readonly CsvLoaderService _csvLoaderService;
        private readonly IPersistenceStateService _stateService; // <-- El servicio de estado
        private readonly AppDbContext _db;

        // Constructor actualizado con las nuevas dependencias
        public AdminController(
            IDataRepository repository,
            CsvLoaderService csvLoaderService,
            IPersistenceStateService stateService, // <-- Inyectamos el servicio de estado
            AppDbContext db)
        {
            _repository = repository;
            _csvLoaderService = csvLoaderService;
            _stateService = stateService;
            _db = db;
        }

        [HttpPost("load-data")]
        public async Task<IActionResult> LoadDataFromCsv()
        {
            try
            {
                await _repository.ClearAllAsync();

                var csvFilePath = Path.Combine(AppContext.BaseDirectory, "Data", "Green_House_Gas_Emission.csv");
                if (!System.IO.File.Exists(csvFilePath))
                {
                    return NotFound(new { message = "Fichero CSV no encontrado.", path = csvFilePath });
                }

                var emissions = await _csvLoaderService.LoadEmissionsFromCsvAsync(csvFilePath);

                await _repository.AddRangeAsync(emissions);

                // El mensaje ahora refleja el modo de persistencia actual
                var currentMode = _stateService.CurrentMode.ToString();
                return Ok(new { message = $"Los datos del CSV se han cargado exitosamente en '{currentMode}'." });
            }
            catch (Exception ex) when (!Api.ErroresMySql.EsDeConexion(ex))
            {
                return StatusCode(500, new { message = $"Ocurrió un error al cargar los datos: {ex.Message}" });
            }
        }

        // Nuevo endpoint para cambiar el modo de persistencia
        [HttpGet("persistence")]
        public IActionResult GetPersistenceMode() =>
            Ok(new { mode = _stateService.CurrentMode.ToString() });

        [HttpPost("set-persistence/{mode}")]
        public async Task<IActionResult> SetPersistenceMode(string mode)
        {
            if (mode.Equals("MySql", StringComparison.OrdinalIgnoreCase))
            {
                // Antes de cambiar se comprueba que MySQL responde y se crean las tablas si faltan.
                // Si no responde, se sigue en el modo actual.
                try
                {
                    await _db.Database.MigrateAsync();
                }
                catch (Exception ex) when (Api.ErroresMySql.EsDeConexion(ex))
                {
                    return StatusCode(StatusCodes.Status503ServiceUnavailable,
                        new { message = $"{Api.ErroresMySql.Mensaje} Se mantiene el modo {_stateService.CurrentMode}." });
                }

                _stateService.CurrentMode = PersistenceMode.MySql;
                return Ok(new { message = "Modo de persistencia cambiado a MySql." });
            }
            else if (mode.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
            {
                _stateService.CurrentMode = PersistenceMode.InMemory;
                return Ok(new { message = "Modo de persistencia cambiado a InMemory." });
            }

            return BadRequest(new { message = "Modo no válido. Use 'InMemory' o 'MySql'." });
        }
    }
}