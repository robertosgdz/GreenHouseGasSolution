# Emisiones África

Aplicación para consultar y editar datos del Banco Mundial de 54 países africanos entre 2018 y 2023: emisiones de gases de efecto invernadero, PIB per cápita, eficacia del gobierno y nota CPIA de la administración pública.

Una API con inicio de sesión guarda los datos en memoria o en MySQL. Tres aplicaciones (consola, escritorio WPF y MAUI) los consultan y los editan, y todas tienen un chat que responde preguntas en lenguaje natural a través de un servidor MCP.

![Lista de datos y chat MCP de la aplicación MAUI](docs/capturas.png)

**Tecnologías:** C#, ASP.NET Core, JWT, Entity Framework Core, MySQL, Model Context Protocol (MCP), .NET MAUI, WPF, xUnit, Docker y GitHub Actions.

## Qué hace

1. **Inicio de sesión.** La API entrega un token JWT; sin él no se puede leer ni cambiar nada.
2. **Dos sistemas de guardado.** En memoria (listas con LINQ) o en MySQL. El de arranque se elige en la configuración y se puede cambiar en marcha.
3. **Importa el CSV.** Carga los 220 registros del dataset en el sistema elegido.
4. **Crear, editar y borrar.** Desde las tres aplicaciones, con validación de cada campo.
5. **Chat en lenguaje natural.** «emisiones de Kenia en 2020», «¿cómo de eficaz era el gobierno de Ghana en 2021?» o «lista de países».

## Cómo funciona

```mermaid
flowchart LR
    C[Consola] --> API
    W[WPF] --> API
    M[MAUI] --> API
    C & W & M --> CH[Chat MCP: reglas]
    CH -->|si las reglas no la entienden| IA[IA local: LM Studio u Ollama]
    CH -->|lanza y consulta| S[Servidor MCP]
    S -->|con el mismo usuario| API[API con JWT]
    API --> MEM[(Memoria)]
    API --> SQL[(MySQL)]
```

- **Dos enrutadores para el chat.** Primero unas reglas reconocen la herramienta, el país y el año. Si no están seguras, la pregunta pasa a un modelo de lenguaje local. El país que propone el modelo se comprueba contra el dataset, para no consultar uno inventado.
- **Servidor MCP.** Ofrece cinco herramientas (emisiones, PIB, gobierno, CPIA y lista de países) y lee los datos a través de la API, con el usuario de quien abre el chat.
- **Un solo chat para todos.** La consola, WPF y MAUI usan la misma librería, `GreenHouseGas.ChatMcp`.
- **Sin claves en el código.** El usuario, la clave de los tokens y la contraseña de MySQL se configuran fuera del repositorio.
- **Si MySQL se apaga**, la API lo explica con un mensaje claro y sigue funcionando; se recupera sola cuando vuelve.

## Instalación

Necesitas Windows, los SDK de [.NET 8 y .NET 9](https://dotnet.microsoft.com/download) y, para MySQL, [Docker](https://www.docker.com/products/docker-desktop/).

```powershell
git clone https://github.com/robertosgdz/GreenHouseGasSolution.git
cd GreenHouseGasSolution
```

### 1. La API

```powershell
dotnet run --project GreenHouseGas.Api --launch-profile https
```

En modo desarrollo hay un usuario de prueba, `admin` / `1234` (en `appsettings.Development.json`). Para cualquier otro uso, define el tuyo y la clave de los tokens con los secretos de usuario:

```powershell
dotnet user-secrets set "Auth:Usuario" "tu-usuario" --project GreenHouseGas.Api
dotnet user-secrets set "Auth:Clave" "tu-contraseña" --project GreenHouseGas.Api
dotnet user-secrets set "Jwt:Key" "una-clave-larga-de-al-menos-32-caracteres" --project GreenHouseGas.Api
```

La API arranca con los datos en memoria. Para que arranque en MySQL, cambia `PersistenceMode` a `MySql` en `appsettings.json`.

### 2. MySQL (opcional)

Crea el archivo de contraseñas, elige dos y enciende la base de datos:

```powershell
Copy-Item .env.example .env
notepad .env
docker compose up -d
```

Indica a la API la contraseña de `MYSQL_PASSWORD`. Las tablas se crean solas la primera vez:

```powershell
dotnet user-secrets set "MySqlClave" "la-contraseña-de-MYSQL_PASSWORD" --project GreenHouseGas.Api
```

### 3. Una aplicación

```powershell
dotnet run --project GreenHouseGas.Maui -f net9.0-windows10.0.19041.0
dotnet run --project GreenHouseGas.WpfApp
dotnet run --project GreenHouseGas.ConsoleApp
dotnet run --project GreenHouseGas.McpClientConsole
```

Entra con tu usuario, ve a **Configuración** e importa el CSV.

### 4. La IA del chat (opcional)

Las preguntas sencillas las resuelven las reglas sin IA. Para las demás, enciende el servidor de [LM Studio](https://lmstudio.ai/) con un modelo de chat cargado. También sirve [Ollama](https://ollama.com/) u otro servidor compatible con la API de OpenAI:

```powershell
$env:LLM_API_URL = "http://127.0.0.1:11434/v1"   # por defecto, LM Studio: http://127.0.0.1:1234/v1
$env:LLM_MODEL = "gemma3:4b"                     # por defecto, el primer modelo que ofrezca el servidor
```

Ejemplo en el cliente MCP de consola:

```text
Pregunta > emisiones de Sudán en 2020
   [enrutador: reglas -> GetGreenhouseGasEmission]
Emisiones de gases de efecto invernadero de Sudan en 2020: 144,7 millones de toneladas de CO2 equivalente.

Pregunta > How rich was Ghana in 2021?
   [enrutador: IA -> GetGdpPerCapita]
PIB per cápita de Ghana en 2021: 2.446 dólares.
```

## Tests

```powershell
dotnet test GreenHouseGas.Tests
```

Prueban la lectura del CSV, los dos enrutadores, las respuestas del servidor MCP y la API completa (inicio de sesión, validación, errores y el aviso cuando MySQL no responde). Un test más usa un MySQL real si defines `MYSQL_PRUEBAS` con su cadena de conexión. GitHub Actions los ejecuta todos, con MySQL incluido, y compila las aplicaciones de Windows.

## Estructura

| Proyecto | Contenido |
|---|---|
| `GreenHouseGas.Api` | API REST con JWT, cambio de persistencia e importación del CSV |
| `GreenHouseGas.Core` | Modelos y validaciones |
| `GreenHouseGas.Infrastructure` | Lectura del CSV, repositorio en memoria y en MySQL (EF Core) |
| `GreenHouseGas.McpServer` | Servidor MCP con las cinco herramientas |
| `GreenHouseGas.ChatMcp` | Cliente MCP y los dos enrutadores, compartido por las aplicaciones |
| `GreenHouseGas.Maui` | Aplicación MAUI: menú, inicio de sesión, lista, detalle, configuración y chat |
| `GreenHouseGas.WpfApp` | Aplicación de escritorio con pestañas |
| `GreenHouseGas.ConsoleApp` | Aplicación de consola con menú |
| `GreenHouseGas.McpClientConsole` | Chat MCP de consola |
| `GreenHouseGas.Tests` | Tests con xUnit |

## Limitaciones

- Hay un solo usuario, configurado en la API; no hay registro de usuarios ni roles.
- El chat necesita lanzar el servidor MCP en el mismo equipo, así que funciona en Windows pero no en Android. La versión de Android de MAUI compila, pero no está probada en un dispositivo.
- Los datos en memoria se pierden al parar la API.
- En el dataset, un 0 significa que no hay dato (salvo en la eficacia del gobierno). La aplicación lo trata así al mostrarlo y en el chat.
- Las respuestas de la IA dependen del modelo; las reglas cubren las preguntas más habituales sin ella.

## Datos

[World Bank Open Data](https://data.worldbank.org/): indicadores de desarrollo de países africanos, 2018-2023 (licencia CC BY 4.0). El archivo original incluye también a Rusia.
