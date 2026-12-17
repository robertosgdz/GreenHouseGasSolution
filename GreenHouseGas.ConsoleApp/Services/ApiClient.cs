// Ubicación: src/GreenHouseGas.ConsoleApp/Services/ApiClient.cs

using GreenHouseGas.Core.DTOs;
using GreenHouseGas.Core.Models;
using ChatMcp = GreenHouseGas.ChatMcp;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace GreenHouseGas.ConsoleApp.Services
{
    public class ApiClient
    {
        private readonly HttpClient _httpClient;
        private string? _jwtToken;

        // Constructor que recibe la URL base de la API
        public ApiClient(string baseAddress)
        {
            _httpClient = ChatMcp.HttpApi.Crear(baseAddress);
            _httpClient.DefaultRequestHeaders.Accept.Clear();
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public bool IsLoggedIn => !string.IsNullOrEmpty(_jwtToken);

        // El chat MCP entra en la API con el mismo usuario
        public ChatMcp.OpcionesChat? OpcionesChat { get; private set; }

        // Método para iniciar sesión y obtener el token JWT, Si la api dice ok, guarda el token, si no devuelve false
        public async Task<bool> LoginAsync(string username, string password)
        {
            var loginData = new { Username = username, Password = password };
            try
            {
                var response = await _httpClient.PostAsJsonAsync("api/auth/login", loginData);
                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                    _jwtToken = result.GetProperty("token").GetString();
                    OpcionesChat = new ChatMcp.OpcionesChat(_httpClient.BaseAddress!.ToString(), username, password);
                    return !string.IsNullOrEmpty(_jwtToken);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERROR] No se pudo conectar a la API. Detalle: {ex.Message}");
            }
            _jwtToken = null;
            return false;
        }

        // Método para cargar datos desde el CSV a la base de datos a través de la API
        public async Task<string> LoadDataAsync()
        {
            // Verificamos si el usuario ha iniciado sesión por la api que tienen [Authorize]
            if (!IsLoggedIn) return "Error: Debes iniciar sesión primero.";
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
            var response = await _httpClient.PostAsync("api/admin/load-data", null);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                return result.GetProperty("message").GetString() ?? "Datos cargados con éxito.";
            }
            return $"Error: {response.StatusCode} - {await response.Content.ReadAsStringAsync()}";
        }

        // --- MÉTODOS CRUD ---

        public async Task<List<GreenHouseGasEmission>> GetAllEmissionsAsync()
        {
            if (!IsLoggedIn) return new List<GreenHouseGasEmission>();
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
            try
            {
                return await _httpClient.GetFromJsonAsync<List<GreenHouseGasEmission>>("api/emissions")
                       ?? new List<GreenHouseGasEmission>();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al obtener datos: {ex.Message}");
                return new List<GreenHouseGasEmission>();
            }
        }

        // La firma ahora espera una lista de objetos del modelo completo
        public async Task<bool> CreateEmissionSetAsync(List<GreenHouseGasEmission> newEmissions)
        {
            if (!IsLoggedIn) return false;

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);

            var response = await _httpClient.PostAsJsonAsync("api/emissions", newEmissions);

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"Error al crear: {response.StatusCode}.");
            }

            return response.IsSuccessStatusCode;
        }

        public async Task<bool> UpdateEmissionAsync(GreenHouseGasEmission emissionToUpdate)
        {
            if (!IsLoggedIn) return false;
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
            var response = await _httpClient.PutAsJsonAsync($"api/emissions/{emissionToUpdate.Id}", emissionToUpdate);
            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"Error al actualizar: {response.StatusCode}.");
            }
            return response.IsSuccessStatusCode;
        }

        public async Task<bool> DeleteEmissionAsync(int id)
        {
            if (!IsLoggedIn) return false;
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
            var response = await _httpClient.DeleteAsync($"api/emissions/{id}");
            return response.IsSuccessStatusCode;
        }

        
        public async Task<(bool Success, string Message)> DeleteEmissionsByCountryAsync(string countryName)
        {
            if (!IsLoggedIn) return (false, "Error: Debes iniciar sesión primero.");

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);

            // Codificamos el nombre del país para que pueda ir en la URL sin problemas (ej. espacios en rep dem congo) 
            var encodedCountryName = Uri.EscapeDataString(countryName);

            var response = await _httpClient.DeleteAsync($"api/emissions/byCountry/{encodedCountryName}");

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                return (true, result.GetProperty("message").GetString() ?? "Eliminación exitosa.");
            }

            return (false, $"Error: {response.StatusCode}.");
        }

        // llama al endpoint para cambiar el modo de persistencia
        public async Task<string> SetPersistenceModeAsync(string mode)
        {
            if (!IsLoggedIn) return "Error: Debes iniciar sesión.";

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);

            var response = await _httpClient.PostAsync($"api/admin/set-persistence/{mode}", null);

            var responseMessage = await response.Content.ReadAsStringAsync();

            // Extraemos el mensaje del JSON de respuesta
            try
            {
                var jsonDoc = JsonDocument.Parse(responseMessage);
                return jsonDoc.RootElement.GetProperty("message").GetString() ?? "Respuesta desconocida.";
            }
            catch
            {
                return responseMessage;
            }
        }

        // Modo de persistencia en el que está la API (InMemory o MySql)
        public async Task<string> GetPersistenceModeAsync()
        {
            if (!IsLoggedIn) return "?";
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
            try
            {
                var result = await _httpClient.GetFromJsonAsync<JsonElement>("api/admin/persistence");
                return result.GetProperty("mode").GetString() ?? "?";
            }
            catch (Exception)
            {
                return "?";
            }
        }
    }
}