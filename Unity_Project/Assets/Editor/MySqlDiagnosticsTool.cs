#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using MySqlConnector;
using UnityEditor;
using UnityEngine;

namespace MazmorraDeSombras.EditorTools
{
    /// <summary>
    /// Herramienta de diagnóstico automático MySQL 8.0+ en Unity Editor.
    /// Menú: Mazmorra > 2. Verificar Conexión MySQL y Diagnóstico
    /// </summary>
    public static class MySqlDiagnosticsTool
    {
        private static readonly string[] ExpectedTables =
        {
            "catalogo_objetos", "mapa_salas", "jugadores_rpg", "inventario_jugador",
            "enemigos", "misiones", "misiones_jugador", "log_aventura",
            "personajes_unity", "guardado_nube_json", "tabla_clasificacion",
            "sistema_loot", "logs_anticheat"
        };

        private static readonly string[] ExpectedProcedures =
        {
            "sp_crear_jugador", "sp_mirar_alrededor", "sp_moverse", "sp_atacar",
            "sp_unity_sincronizar_posicion_cloudsave", "sp_unity_generar_loot_enemigo",
            "sp_obtener_estado_completo", "sp_comprar_objeto"
        };

        [MenuItem("Mazmorra 2D/2. Verificar Conexión MySQL")]
        [MenuItem("Mazmorra/2. Verificar Conexión MySQL y Diagnóstico")]
        public static void RunDiagnostics()
        {
            var sb = new StringBuilder();
            bool todoOk = true;
            sb.AppendLine("=== DIAGNÓSTICO MYSQL 8.0+ — LA MAZMORRA DE SOMBRAS ===\n");

            // 1. Verificar DLL en Assets/Plugins
            string dllPath = "Assets/Plugins/MySqlConnector/MySqlConnector.dll";
            if (File.Exists(dllPath))
            {
                sb.AppendLine("[OK] MySqlConnector.dll detectado en Assets/Plugins/MySqlConnector/.");
            }
            else
            {
                todoOk = false;
                sb.AppendLine("[ERROR] Falta Assets/Plugins/MySqlConnector/MySqlConnector.dll. Instala el conector MySqlConnector.");
            }

            // 2. Obtener DatabaseConfig de la escena o por defecto
            DatabaseConfig cfg = new DatabaseConfig();
            var gm2d = UnityEngine.Object.FindFirstObjectByType<GameManager2D>();
            if (gm2d != null && gm2d.dbConfig != null) cfg = gm2d.dbConfig;
            else
            {
                var gm = UnityEngine.Object.FindFirstObjectByType<UnityGameManager>();
                if (gm != null && gm.dbConfig != null) cfg = gm.dbConfig;
            }

            sb.AppendLine($"[INFO] Probando conexión a {cfg.Host}:{cfg.Port} | DB: {cfg.Database} | User: {cfg.User}");

            // 3. Probar conexión real al servidor
            try
            {
                var baseBuilder = new MySqlConnectionStringBuilder
                {
                    Server = cfg.Host,
                    Port = cfg.Port,
                    UserID = cfg.User,
                    Password = cfg.Password,
                    SslMode = MySqlSslMode.None,
                    AllowPublicKeyRetrieval = true,
                    CharacterSet = "utf8mb4",
                    ConnectionTimeout = 5
                };

                using (var conn = new MySqlConnection(baseBuilder.ConnectionString))
                {
                    conn.Open();
                    sb.AppendLine($"[OK] Conexión establecida con MySQL Server v{conn.ServerVersion}.");

                    // 4. Verificar existencia de la base de datos
                    using (var cmdDb = new MySqlCommand("SELECT SCHEMA_NAME FROM information_schema.SCHEMATA WHERE SCHEMA_NAME = @db;", conn))
                    {
                        cmdDb.Parameters.AddWithValue("@db", cfg.Database);
                        object dbExists = cmdDb.ExecuteScalar();
                        if (dbExists == null)
                        {
                            todoOk = false;
                            sb.AppendLine($"[ERROR] La base de datos '{cfg.Database}' NO existe. Solución: ejecuta Entregables/Script_BaseDeDatos.sql en MySQL Workbench.");
                            FinishReport(sb, todoOk);
                            return;
                        }
                        sb.AppendLine($"[OK] Base de datos '{cfg.Database}' encontrada.");
                    }
                }

                // 5. Conectar directamente al esquema y auditar tablas, semillas, SPs, Trigger y Event
                using (var connDb = new MySqlConnection(cfg.BuildConnectionString()))
                {
                    connDb.Open();

                    // Tablas (13)
                    var existingTables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    using (var cmdT = new MySqlCommand("SELECT TABLE_NAME FROM information_schema.TABLES WHERE TABLE_SCHEMA = @db;", connDb))
                    {
                        cmdT.Parameters.AddWithValue("@db", cfg.Database);
                        using (var r = cmdT.ExecuteReader())
                            while (r.Read()) existingTables.Add(r.GetString(0));
                    }

                    var missingTables = new List<string>();
                    foreach (string t in ExpectedTables)
                        if (!existingTables.Contains(t)) missingTables.Add(t);

                    if (missingTables.Count == 0)
                        sb.AppendLine($"[OK] Las 13 tablas relacionales existen correctamente.");
                    else
                    {
                        todoOk = false;
                        sb.AppendLine($"[ERROR] Faltan tablas ({missingTables.Count}): {string.Join(", ", missingTables)}. Ejecuta Script_BaseDeDatos.sql.");
                    }

                    // Conteo de datos semilla
                    sb.AppendLine($"[INFO] Datos semilla -> mapa_salas: {CountRows(connDb, "mapa_salas")}, enemigos: {CountRows(connDb, "enemigos")}, catalogo_objetos: {CountRows(connDb, "catalogo_objetos")}, sistema_loot: {CountRows(connDb, "sistema_loot")}.");

                    // Stored Procedures (7)
                    var existingProcs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    using (var cmdP = new MySqlCommand("SELECT ROUTINE_NAME FROM information_schema.ROUTINES WHERE ROUTINE_SCHEMA = @db AND ROUTINE_TYPE = 'PROCEDURE';", connDb))
                    {
                        cmdP.Parameters.AddWithValue("@db", cfg.Database);
                        using (var r = cmdP.ExecuteReader())
                            while (r.Read()) existingProcs.Add(r.GetString(0));
                    }

                    var missingProcs = new List<string>();
                    foreach (string p in ExpectedProcedures)
                        if (!existingProcs.Contains(p)) missingProcs.Add(p);

                    if (missingProcs.Count == 0)
                        sb.AppendLine("[OK] Los 7 Stored Procedures ACID existen correctamente.");
                    else
                    {
                        todoOk = false;
                        sb.AppendLine($"[ERROR] Faltan Stored Procedures: {string.Join(", ", missingProcs)}.");
                    }

                    // Trigger tg_muerte_jugador
                    using (var cmdTrig = new MySqlCommand("SELECT ACTION_TIMING FROM information_schema.TRIGGERS WHERE TRIGGER_SCHEMA = @db AND TRIGGER_NAME = 'tg_muerte_jugador';", connDb))
                    {
                        cmdTrig.Parameters.AddWithValue("@db", cfg.Database);
                        object timing = cmdTrig.ExecuteScalar();
                        if (timing != null)
                            sb.AppendLine($"[OK] Trigger 'tg_muerte_jugador' activo ({timing} UPDATE).");
                        else
                        {
                            todoOk = false;
                            sb.AppendLine("[ERROR] Falta el trigger 'tg_muerte_jugador'.");
                        }
                    }

                    // Event evt_regeneracion_pasiva + event_scheduler
                    using (var cmdEvt = new MySqlCommand("SELECT STATUS FROM information_schema.EVENTS WHERE EVENT_SCHEMA = @db AND EVENT_NAME = 'evt_regeneracion_pasiva';", connDb))
                    {
                        cmdEvt.Parameters.AddWithValue("@db", cfg.Database);
                        object status = cmdEvt.ExecuteScalar();
                        if (status != null)
                            sb.AppendLine($"[OK] Event 'evt_regeneracion_pasiva' encontrado (Estado: {status}).");
                        else
                        {
                            todoOk = false;
                            sb.AppendLine("[ERROR] Falta el evento 'evt_regeneracion_pasiva'.");
                        }
                    }

                    using (var cmdSched = new MySqlCommand("SELECT @@event_scheduler;", connDb))
                    {
                        string sched = cmdSched.ExecuteScalar()?.ToString() ?? "OFF";
                        sb.AppendLine($"[INFO] MySQL event_scheduler = {sched}.");
                    }
                }
            }
            catch (MySqlException mex)
            {
                todoOk = false;
                sb.AppendLine($"[ERROR MYSQL #{mex.Number}] {mex.Message}");
                if (mex.Number == 1045)
                    sb.AppendLine("→ Solución: Usuario o contraseña incorrectos en DatabaseConfig.cs (revisa el Inspector de GameManager).");
                else if (mex.Number == 0 || mex.Number == 1042)
                    sb.AppendLine("→ Solución: El servicio MySQL está detenido o el Host/Puerto no coincide. Inicia MySQL Server en tu equipo.");
                else
                    sb.AppendLine("→ Solución: Verifica que MySQL 8.0+ esté encendido y ejecutado Script_BaseDeDatos.sql.");
            }
            catch (Exception ex)
            {
                todoOk = false;
                sb.AppendLine($"[ERROR GENERAL] {ex.Message}");
            }

            FinishReport(sb, todoOk);
        }

        private static long CountRows(MySqlConnection conn, string table)
        {
            try
            {
                using (var cmd = new MySqlCommand($"SELECT COUNT(*) FROM `{table}`;", conn))
                    return Convert.ToInt64(cmd.ExecuteScalar());
            }
            catch { return -1; }
        }

        private static void FinishReport(StringBuilder sb, bool ok)
        {
            string report = sb.ToString();
            if (ok)
                Debug.Log(report);
            else
                Debug.LogError(report);

            EditorUtility.DisplayDialog(
                ok ? "Diagnóstico MySQL: TODO OK" : "Diagnóstico MySQL: SE DETECTARON PROBLEMAS",
                report,
                "Entendido");
        }
    }
}
#endif
