using MySqlConnector;

namespace GreenHouseGas.Api
{
    // Reconoce los errores que se producen cuando MySQL no está disponible
    public static class ErroresMySql
    {
        public const string Mensaje =
            "No se puede conectar con MySQL. Enciéndelo o cambia el sistema de persistencia a InMemory.";

        public static bool EsDeConexion(Exception? ex)
        {
            for (; ex != null; ex = ex.InnerException)
            {
                if (ex is MySqlException)
                    return true;
            }
            return false;
        }
    }
}
