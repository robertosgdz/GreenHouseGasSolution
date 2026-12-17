// Ubicación: src/GreenHouseGas.ConsoleApp/Program.cs

using GreenHouseGas.ChatMcp;
using GreenHouseGas.ConsoleApp.Services;
using GreenHouseGas.Core.DTOs;
using GreenHouseGas.Core.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Configuración de consola para caracteres especiales, como acentos en español
Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

// cliente API para reutilizar en todo el programa
const string ApiBaseUrl = "https://localhost:7265";
var apiClient = new ApiClient(ApiBaseUrl);

Console.WriteLine("--- Cliente de Consola para la API de Emisiones de Gases ---");

// ==========================================================
// BUCLE DE AUTENTICACIÓN
// ==========================================================
while (!apiClient.IsLoggedIn)
{
    Console.WriteLine("\nPor favor, inicia sesión.");
    Console.Write("Usuario: ");
    var username = Console.ReadLine();
    if (username == null) return; // se ha cerrado la entrada
    Console.Write("Contraseña: ");
    var password = LeerOculto();

    if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
    {
        Console.WriteLine("Usuario y contraseña no pueden estar vacíos.");
        continue;
    }
    // booleano de exito de login
    bool success = await apiClient.LoginAsync(username, password);
    if (!success)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Login fallido. Inténtalo de nuevo.");
        Console.ResetColor();
    }
}

Console.ForegroundColor = ConsoleColor.Green;
Console.WriteLine("\n¡Login exitoso!");
Console.ResetColor();

// El modo inicial lo decide la configuración de la API
string currentPersistence = await apiClient.GetPersistenceModeAsync();

// ==========================================================
// BUCLE DEL MENÚ PRINCIPAL
// ==========================================================
while (true)
{
    Console.WriteLine($"\n--- Menú Principal [Persistencia: {currentPersistence}] ---");
    Console.WriteLine("1. Cargar datos del CSV en el servidor");
    Console.WriteLine("-------------------------------------");
    Console.WriteLine("2. Listar todos los datos (READ)");
    Console.WriteLine("3. Crear un nuevo dato (CREATE)");
    Console.WriteLine("4. Actualizar un dato por ID (UPDATE)");
    Console.WriteLine("5. Eliminar un dato por ID (DELETE)");
    Console.WriteLine("6. Eliminar todos los datos de un País");
    Console.WriteLine("-------------------------------------");
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("7. 🤖 Chat con IA / MCP (Consultas Naturales)");
    Console.ResetColor();
    Console.WriteLine("-------------------------------------");
    Console.WriteLine("9. Configuración");
    Console.WriteLine("0. Salir");
    Console.Write("Elige una opción: ");

    switch (Console.ReadLine() ?? "0") // si se cierra la entrada, sale
    {
        case "1": await HandleLoadData(); break;
        case "2": await HandleListEmissions(); break;
        case "3": await HandleCreateEmission(); break;
        case "4": await HandleUpdateEmission(); break;
        case "5": await HandleDeleteEmissionById(); break;
        case "6": await HandleDeleteEmissionsByCountry(); break;
        case "7": await HandleMcpChat(); break;

        case "9": await HandleConfiguration(); break;
        case "0": Console.WriteLine("Saliendo..."); return;
        default: Console.WriteLine("Opción no válida."); break;
    }
}

// ==========================================================
// NUEVO MÉTODO: CHAT MCP (IA + MANUAL)
// ==========================================================
async Task HandleMcpChat()
{
    if (!Console.IsOutputRedirected) Console.Clear();
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine("=============================================");
    Console.WriteLine("   MODO CHAT INTELIGENTE (MCP + IA)");
    Console.WriteLine("=============================================");
    Console.ResetColor();
    Console.WriteLine("Escribe 'salir' para volver al menú principal.");

    await using var chat = new ClienteChatMcp(apiClient.OpcionesChat!);
    chat.Registro += msg =>
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"   {msg}");
        Console.ResetColor();
    };

    try
    {
        await chat.IniciarAsync();
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error al iniciar el chat: {ex.Message}");
        return;
    }

    while (true)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.Write("\nPregunta > ");
        Console.ResetColor();
        var input = Console.ReadLine();
        if (input == null || input.Trim().Equals("salir", StringComparison.OrdinalIgnoreCase)) break;
        if (string.IsNullOrWhiteSpace(input)) continue;

        try
        {
            var respuesta = await chat.PreguntarAsync(input);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\n   >>> {respuesta.Texto}");
            Console.ResetColor();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"   Error: {ex.Message}");
        }
    }
    Console.WriteLine("Cerrando chat...");
}

async Task HandleConfiguration()
{
    Console.WriteLine("\n--- Configuración de Persistencia ---");
    Console.WriteLine("Elige el modo de persistencia para el backend:");
    Console.WriteLine("1. InMemory (en Memoria RAM)");
    Console.WriteLine("2. MySql (Base de Datos)");
    Console.Write("Elige una opción: ");

    string newMode;
    switch (Console.ReadLine())
    {
        case "1": newMode = "InMemory"; break;
        case "2": newMode = "MySql"; break;
        default:
            Console.WriteLine("Opción no válida.");
            return;
    }

    Console.WriteLine($"\nCambiando modo a {newMode}...");
    var response = await apiClient.SetPersistenceModeAsync(newMode);

    Console.WriteLine($"Respuesta del servidor: {response}");
    currentPersistence = await apiClient.GetPersistenceModeAsync();
}

async Task HandleLoadData()
{
    Console.WriteLine("\nEnviando petición para cargar datos del CSV...");
    var response = await apiClient.LoadDataAsync();
    Console.WriteLine($"Respuesta del servidor: {response}");
}

async Task HandleListEmissions()
{
    Console.WriteLine("\nObteniendo todos los datos del servidor...");
    var emissions = await apiClient.GetAllEmissionsAsync();

    if (emissions.Count == 0)
    {
        Console.WriteLine("No hay datos cargados en el servidor. (Prueba la opción 1 primero).");
        return;
    }

    Console.Write("\nFiltra por Serie (ej: GDP, Total, CPIA). Deja en blanco para ver todo: ");
    var filterKeyword = Console.ReadLine() ?? "";

    List<GreenHouseGasEmission> filteredEmissions;

    if (string.IsNullOrWhiteSpace(filterKeyword))
    {
        filteredEmissions = emissions;
    }
    else
    {
        filteredEmissions = emissions
            .Where(e => e.SeriesName.Contains(filterKeyword, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    if (filteredEmissions.Count == 0)
    {
        Console.WriteLine("Ningún registro coincide con tu filtro.");
        return;
    }

    Console.WriteLine($"\nSe encontraron {filteredEmissions.Count} registros. Mostrando todos:");
    Console.WriteLine("--------------------------------------------------------------------------------------------------");

    foreach (var item in filteredEmissions)
    {
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"ID: {item.Id,-4} | País: {item.CountryName,-25} | Serie: {item.SeriesName}");

        var yearlyDataStrings = item.YearlyEmissions
                                    .OrderBy(y => y.Year)
                                    .Select(y => $"{y.Year}: {y.Value}");

        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine($"   └─ Datos: {string.Join(" | ", yearlyDataStrings)}");
        Console.WriteLine("--------------------------------------------------------------------------------------------------");
    }

    Console.ResetColor();
}

async Task HandleCreateEmission()
{
    Console.WriteLine("\n--- Creando un Nuevo Conjunto de Datos de País ---");
    Console.Write("Nombre del Nuevo País: ");
    var countryName = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(countryName))
    {
        Console.WriteLine("El nombre del país no puede estar vacío.");
        return;
    }

    var seriesNames = new List<string> { "CPIA quality...", "GDP per capita...", "Government Effectiveness...", "Total greenhouse gas..." };
    var years = new List<int> { 2018, 2019, 2020, 2021, 2022, 2023 };
    var newEmissionsSet = new List<GreenHouseGasEmission>();

    Console.WriteLine($"\nAhora, introduce los valores para cada serie y año para '{countryName}':");

    foreach (var seriesName in seriesNames)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"\n--- Serie: {seriesName} ---");
        Console.ResetColor();

        var newRecord = new GreenHouseGasEmission
        {
            CountryName = countryName,
            SeriesName = seriesName,
            YearlyEmissions = new List<YearlyData>()
        };

        foreach (var year in years)
        {
            Console.Write($"  Valor para el año {year}: ");
            if (double.TryParse(Console.ReadLine(), NumberStyles.Any, CultureInfo.InvariantCulture, out double value))
            {
                newRecord.YearlyEmissions.Add(new YearlyData { Year = year, Value = value });
            }
            else
            {
                Console.WriteLine("  Valor no válido, se guardará como 0.");
                newRecord.YearlyEmissions.Add(new YearlyData { Year = year, Value = 0 });
            }
        }
        newEmissionsSet.Add(newRecord);
    }

    Console.WriteLine("\nEnviando el nuevo conjunto de datos a la API...");
    bool success = await apiClient.CreateEmissionSetAsync(newEmissionsSet);

    if (success) Console.WriteLine("¡Conjunto de datos para el nuevo país creado con éxito!");
    else Console.WriteLine("Error al crear el conjunto de datos.");
}

async Task HandleUpdateEmission()
{
    Console.Write("\nIntroduce el ID del registro a actualizar: ");
    if (!int.TryParse(Console.ReadLine(), out int id))
    {
        Console.WriteLine("ID no válido."); return;
    }

    var emissions = await apiClient.GetAllEmissionsAsync();
    var emissionToUpdate = emissions.FirstOrDefault(e => e.Id == id);

    if (emissionToUpdate == null)
    {
        Console.WriteLine("No se encontró ningún registro con ese ID."); return;
    }

    Console.Write($"Introduce el AÑO que quieres modificar para {emissionToUpdate.CountryName}: ");
    if (!int.TryParse(Console.ReadLine(), out int yearToUpdate))
    {
        Console.WriteLine("Año no válido."); return;
    }

    Console.Write($"Introduce el NUEVO VALOR para el año {yearToUpdate}: ");
    if (!double.TryParse(Console.ReadLine(), NumberStyles.Any, CultureInfo.InvariantCulture, out double newValue))
    {
        Console.WriteLine("Valor no válido."); return;
    }

    var yearlyData = emissionToUpdate.YearlyEmissions.FirstOrDefault(y => y.Year == yearToUpdate);
    if (yearlyData != null) yearlyData.Value = newValue;
    else emissionToUpdate.YearlyEmissions.Add(new YearlyData { Year = yearToUpdate, Value = newValue });

    bool success = await apiClient.UpdateEmissionAsync(emissionToUpdate);
    if (success) Console.WriteLine("¡Registro actualizado correctamente!");
    else Console.WriteLine("Error al actualizar el registro.");
}

async Task HandleDeleteEmissionById()
{
    Console.Write("\nIntroduce el ID del registro a eliminar: ");
    if (int.TryParse(Console.ReadLine(), out int id))
    {
        Console.WriteLine($"Eliminando ID {id}...");
        bool success = await apiClient.DeleteEmissionAsync(id);
        if (success) Console.WriteLine("¡Registro eliminado correctamente!");
        else Console.WriteLine("Error al eliminar. Puede que el ID no exista.");
    }
    else
    {
        Console.WriteLine("ID no válido.");
    }
}

async Task HandleDeleteEmissionsByCountry()
{
    Console.Write("\nIntroduce el NOMBRE del país a eliminar: ");
    var countryName = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(countryName))
    {
        Console.WriteLine("El nombre del país no puede estar vacío.");
        return;
    }

    Console.WriteLine($"Eliminando todos los registros para '{countryName}'...");
    var (success, message) = await apiClient.DeleteEmissionsByCountryAsync(countryName);
    if (success)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine($"Éxito: {message}");
        Console.ResetColor();
    }
    else
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"Fallo: {message}");
        Console.ResetColor();
    }
}

// Lee la contraseña sin mostrarla en pantalla
static string LeerOculto()
{
    if (Console.IsInputRedirected) return Console.ReadLine() ?? "";
    var clave = new System.Text.StringBuilder();
    while (true)
    {
        var tecla = Console.ReadKey(intercept: true);
        if (tecla.Key == ConsoleKey.Enter) break;
        if (tecla.Key == ConsoleKey.Backspace) { if (clave.Length > 0) { clave.Length--; Console.Write("\b \b"); } }
        else if (!char.IsControl(tecla.KeyChar)) { clave.Append(tecla.KeyChar); Console.Write('*'); }
    }
    Console.WriteLine();
    return clave.ToString();
}
