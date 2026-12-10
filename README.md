# La Mazmorra de Sombras

**Motor RPG Transaccional en MySQL 8.0+ integrado con Cliente 2D Top-Down en Unity Engine (C#)**  
*Proyecto Integrador — 1º DAM (CCC Madrid, Curso 2026–2027) · Autor: Yohaan Chavez Astochado*

---

## Descripción General

**La Mazmorra de Sombras** combina una base de datos relacional autoritativa (**MySQL 8.0+ / InnoDB**) con un videojuego **RPG 2D Top-Down estilo 16-Bit Retro** desarrollado en **Unity Engine (C#)**. Toda la lógica crítica del juego —creación de héroes, exploración por grafo de salas, combate por turnos en tiempo real, economía, misiones, botín procedural, Cloud Save JSON y auditoría Anti-Cheat— se ejecuta de forma atómica bajo transacciones **ACID** directamente en el servidor MySQL.

## Características Técnicas Principales

- **Base de Datos Relacional (13 Tablas `InnoDB`, `utf8mb4`):** Grafo de **8 salas interconectadas**, 3 clases jugables (**Guerrero**, **Mago**, **Pícaro**), inventario M:N, 7 enemigos, 3 misiones, ranking global y tabla de botín procedural.
- **8 Stored Procedures ACID:** `sp_crear_jugador`, `sp_mirar_alrededor`, `sp_moverse` (validando **Nivel ≥ 3 + Llave Real de Oro #4** para la Sala 6), `sp_atacar` (bloqueos pesimistas `SELECT ... FOR UPDATE` y **golpe crítico x2 por Agilidad**), `sp_unity_sincronizar_posicion_cloudsave`, `sp_unity_generar_loot_enemigo`, `sp_obtener_estado_completo` y `sp_comprar_objeto`.
- **Automatización y Seguridad en Servidor:**
  - Trigger **`tg_muerte_jugador`** (`BEFORE UPDATE`, evitando el Error 1442 *Mutating Table*): respawn automático en Sala 1 con 100 % HP y penalización del 20 % de oro.
  - Event Scheduler **`evt_regeneracion_pasiva`**: regenera `+5 HP` y `+5 MP` cada 30 segundos en zonas seguras.
  - **Anti-Cheat Euclidiano (`logs_anticheat`)**: detecta y bloquea velocidades anómalas (`> 25 u/s`).
  - **Cloud Save JSON (`guardado_nube_json`)**: persistencia asíncrona de estado, misiones y atributos.
- **Cliente Unity 2D Retro 16-Bit:**
  - Física 2D con `Rigidbody2D` (`Continuous`), aceleración/fricción, **Dash/Esquiva** (`Shift`), *input buffering* de ataque (`0.18 s`) y barreras físicas en puertas (`RoomDoor2D`, transición estricta con `E`).
  - Sprites pixel-art multiframe generados 100 % por código (`FilterMode.Point`), telegrafiado de ataques enemigos (`!`), animaciones de daño (`DamageFeedback2D`), minimapa de 8 salas, inventario modal (`I`), misiones (`M`), cofres interactivos y Mercader Errante.

---

## Estructura del Repositorio

```text
La_Mazmorra_de_Sombras/
├── Entregables/
│   ├── Script_BaseDeDatos.sql      # DDL (13 tablas), DML (8 salas), 8 SPs ACID, Trigger, Event y tests
│   ├── Memoria_Tecnica.md          # Memoria Técnica completa (Norma IEEE 830 + Mermaid)
│   ├── Memoria_Tecnica.html        # Versión editorial imprimible a PDF
│   └── Jugar_Comandos.sql          # Comandos rápidos de prueba en MySQL Workbench
└── Unity_Project/
    ├── Assets/
    │   ├── Editor/                 # Generadores 2D, Constructor de Escena y Diagnóstico MySQL
    │   ├── Plugins/MySqlConnector/ # Conector asíncrono MySqlConnector (.NET Standard 2.1)
    │   ├── Scenes/                 # Escena MazmorraSombras2D.unity
    │   ├── Scripts/                # GameManager2D, PlayerController2D, EnemyAI2D, DamageFeedback2D, etc.
    │   └── Sprites/                # Sprites pixel-art 16-bit generados proceduralmente
    ├── Packages/
    └── ProjectSettings/
```

---

## Guía Rápida de Ejecución (4 Pasos)

1. **Desplegar la Base de Datos:** Abre `Entregables/Script_BaseDeDatos.sql` en **MySQL Workbench** y ejecútalo completo (`Ctrl/Cmd + Shift + Enter`) para crear el esquema `mazmorra_sombras_db`.
2. **Configurar Credenciales y Conector:** Abre `Unity_Project/Assets/Scripts/DatabaseConfig.cs`, introduce tu contraseña local de MySQL en `Password` y verifica que `MySqlConnector.dll` esté presente en `Unity_Project/Assets/Plugins/MySqlConnector/`.
3. **Construir la Escena 2D en Unity:** Abre la carpeta `Unity_Project/` desde **Unity Hub**, espera a que compile y haz clic en el menú superior **`Mazmorra 2D > 1. Construir Escena 2D Completa`** *(opcional: ejecuta `Mazmorra 2D > 2. Verificar Conexión MySQL` para comprobar la conexión)*.
4. **Jugar:** Pulsa **Play**, elige tu clase (`A/D` o flechas), escribe tu nickname y pulsa **`Enter`** para entrar en la mazmorra.
