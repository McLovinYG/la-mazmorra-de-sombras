using System;
using MySqlConnector; // Si usas el conector oficial antiguo, cambia a: using MySql.Data.MySqlClient;
using UnityEngine;

namespace MazmorraDeSombras
{
    /// <summary>
    /// Configuración centralizada de conexión a MySQL 8.0+.
    /// Se serializa en el Inspector de GameManager2D / UnityGameManager.
    /// Nota técnica: Se configura SslMode = None y AllowPublicKeyRetrieval = true para
    /// garantizar compatibilidad en localhost con el plugin caching_sha2_password de MySQL 8.0+
    /// sin errores de certificado autofirmado en Unity Mono/IL2CPP.
    /// </summary>
    [Serializable]
    public class DatabaseConfig
    {
        [Header("Servidor MySQL 8.0+")]
        public string Host = "127.0.0.1";
        public uint Port = 3306;
        public string Database = "mazmorra_sombras_db";
        public string User = "root";
        // IMPORTANTE: Sustituye por tu contraseña local de MySQL antes de pulsar Play (no subas tu clave real a GitHub).
        public string Password = "TU_PASSWORD_MYSQL";

        public string BuildConnectionString()
        {
            var builder = new MySqlConnectionStringBuilder
            {
                Server = Host,
                Port = Port,
                Database = Database,
                UserID = User,
                Password = Password,
                SslMode = MySqlSslMode.None,
                AllowPublicKeyRetrieval = true,
                CharacterSet = "utf8mb4",
                ConnectionTimeout = 5
            };
            return builder.ConnectionString;
        }
    }
}
