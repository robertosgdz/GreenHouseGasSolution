// Ubicación: src/GreenHouseGas.WpfApp/Services/ApiClient.cs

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
using System.Windows;

namespace GreenHouseGas.WpfApp.Services
{
    public class ApiClient
    {
        private readonly HttpClient _httpClient;
        private string? _jwtToken;

        public ApiClient(string baseAddress)
        {
            _httpClient = ChatMcp.HttpApi.Crear(baseAddress);
            _httpClient.DefaultRequestHeaders.Accept.Clear();
            _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        public bool IsLoggedIn => !string.IsNullOrEmpty(_jwtToken);

        // El chat MCP entra en la API con el mismo usuario
        public ChatMcp.OpcionesChat? OpcionesChat { get; private set; }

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
                // En WPF, es mejor mostrar los errores en un MessageBox
                MessageBox.Show($"No se pudo conectar a la API. Asegúrate de que está en ejecución.\nDetalle: {ex.Message}", "Error de Conexión");
            }
            _jwtToken = null;
            return false;
        }

        public async Task<string> LoadDataAsync()
        {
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

        public async Task<string> SetPersistenceModeAsync(string mode)
        {
            if (!IsLoggedIn) return "Error: Debes iniciar sesión.";
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
            var response = await _httpClient.PostAsync($"api/admin/set-persistence/{mode}", null);
            var responseMessage = await response.Content.ReadAsStringAsync();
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
                MessageBox.Show($"Error al obtener datos: {ex.Message}", "Error de API");
                return new List<GreenHouseGasEmission>();
            }
        }

        // ▼▼▼ MÉTODO AÑADIDO ▼▼▼
        public async Task<GreenHouseGasEmission?> CreateSingleEmissionAsync(EmissionCreateDto newEmissionDto)
        {
            if (!IsLoggedIn) return null;

            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
            var response = await _httpClient.PostAsJsonAsync("api/emissions/single", newEmissionDto);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<GreenHouseGasEmission>();
            }

            MessageBox.Show($"Error al crear el registro: {response.StatusCode}", "Error de API");
            return null;
        }

        public async Task<bool> CreateEmissionSetAsync(List<GreenHouseGasEmission> newEmissions)
        {
            if (!IsLoggedIn) return false;
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwtToken);
            var response = await _httpClient.PostAsJsonAsync("api/emissions", newEmissions);
            if (!response.IsSuccessStatusCode)
            {
                MessageBox.Show($"Error al crear el conjunto de datos: {response.StatusCode}", "Error de API");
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
                MessageBox.Show($"Error al actualizar el registro: {response.StatusCode}", "Error de API");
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
            var encodedCountryName = Uri.EscapeDataString(countryName);
            var response = await _httpClient.DeleteAsync($"api/emissions/byCountry/{encodedCountryName}");
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<JsonElement>();
                return (true, result.GetProperty("message").GetString() ?? "Eliminación exitosa.");
            }
            return (false, $"Error: {response.StatusCode}.");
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