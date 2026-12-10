# Memoria Técnica y Documentación de Ingeniería — "La Mazmorra de Sombras"

> **Autor:** Yohaan Chavez Astochado  
> **Ciclo y Centro:** 1º DAM — Desarrollo de Aplicaciones Multiplataforma (CCC Madrid, Curso 2026–2027)  
> **Entorno Tecnológico:** MySQL Server 8.0+ (InnoDB, Stored Procedures, Triggers, Event Scheduler, JSON) · Unity Engine 2D (C#, Rigidbody2D, Canvas Pixel-Perfect, MySqlConnector)  
> **Repositorio GitHub del Proyecto Completo (Unity 2D + SQL):** `https://github.com/TU_USUARIO/la-mazmorra-de-sombras` *(Nota: sustituye `TU_USUARIO` por tu usuario real de GitHub antes de exportar a PDF)*  
> **Fecha de Versión:** Diciembre 2026

---

## Índice General

1. [La Documentación de Programas (Ciclo de Vida del Software)](#1-la-documentación-de-programas-ciclo-de-vida-del-software)
2. [El Documento de Especificaciones (ERS — Norma IEEE 830)](#2-el-documento-de-especificaciones-ers--norma-ieee-830)
3. [El Documento de Diseño](#3-el-documento-de-diseño)
4. [La Documentación del Código Fuente](#4-la-documentación-del-código-fuente)

---

## 1. La Documentación de Programas (Ciclo de Vida del Software)

En la ingeniería del software profesional, el diseño del modelo de datos y de la arquitectura precede siempre a la fase de codificación. En **"La Mazmorra de Sombras"**, definir previamente el esquema relacional de 13 tablas (`InnoDB`), los contratos de entrada/salida (`IN`/`OUT`) de los 8 Stored Procedures y la separación de responsabilidades entre MySQL (servidor autoritativo) y Unity 2D (cliente gráfico) evitó inconsistencias de integridad referencial, condiciones de carrera en combate y refactorizaciones costosas en el motor de juego.

### 1.1. Las 7 Fases del Ciclo de Vida Aplicadas al Proyecto

| Fase | Objetivo en el Proyecto | Documento / Artefacto Asociado |
| :--- | :--- | :--- |
| **1. Análisis de factibilidad** | Evaluar la viabilidad técnica de ejecutar un motor RPG autoritativo 100 % en MySQL 8.0+ conectado de forma asíncrona desde Unity 6 (`6000.6.3f1`) mediante `MySqlConnector` sin bloquear el hilo principal. | Estudio de viabilidad técnica MySQL 8.0 + Unity 2D (Sección 2.II). |
| **2. Análisis de requerimientos** | Recopilar y formalizar los requisitos funcionales (clases, 8 salas, combate crítico, inventario, mercader, cofres, misiones), no funcionales (ACID, rendimiento `< 50 ms`) y reglas de negocio (Sala 6 bloqueada, Anti-Cheat). | Documento de Especificación de Requisitos de Software — ERS IEEE 830 (Capítulo 2). |
| **3. Diseño del sistema** | Modelar el grafo relacional de 13 tablas, normalización en 3FN, índices de rendimiento, arquitectura de clases C# y protocolos de sincronización 2D/JSON. | Esquema EER de 13 tablas y Diagrama de Clases C# (Capítulo 3). |
| **4. Implementación** | Codificar el DDL/DML, 8 Stored Procedures ACID, Trigger `tg_muerte_jugador`, Event `evt_regeneracion_pasiva`, generador procedural de sprites 16-bit y scripts de Unity 2D. | `Entregables/Script_BaseDeDatos.sql`, `Assets/Scripts/*.cs` y `Assets/Editor/*.cs`. |
| **5. Validación y pruebas** | Verificar integridad referencial, transacciones `FOR UPDATE`, detección de SpeedHack, colisiones 2D, interacciones con `E` y manejo de excepciones de red. | Batería de pruebas SQL en `Script_BaseDeDatos.sql`, `MySqlDiagnosticsTool.cs` y matriz de casos de prueba (Sección 2.V). |
| **6. Explotación** | Desplegar el esquema en MySQL Server local (`127.0.0.1:3306`), construir la escena `MazmorraSombras2D.unity` en 1 clic y ejecutar sesiones de juego reales. | Guía de despliegue en MySQL Workbench + menú `Mazmorra 2D > 1. Construir Escena 2D Completa`. **Repositorio GitHub del Proyecto Completo (Unity 2D + SQL):** `https://github.com/TU_USUARIO/la-mazmorra-de-sombras` *(recuerda sustituir `TU_USUARIO` antes de exportar a PDF)*. |
| **7. Mantenimiento** | Evolucionar el sistema corrigiendo incidencias reales y añadiendo mejoras iterativas sin romper el contrato SQL. | Registro de refactorizaciones: migración a 2D Top-Down de 8 salas, bloqueo físico de puertas hasta pulsar `E` (`RoomDoor2D.cs`), prevención del Error 1442 en `tg_muerte_jugador`, formato numérico invariante (`CultureInfo.InvariantCulture`) en JSON, *input buffering* (`0.18 s`), Dash con invulnerabilidad y animaciones de daño (`DamageFeedback2D.cs`). |

### 1.2. Formulario Guía de Análisis de Requisitos y Diseño

| Campo de Análisis | Especificación del Proyecto |
| :--- | :--- |
| **Nombre del Sistema** | La Mazmorra de Sombras (Motor RPG MySQL 8.0+ & Cliente Unity 2D Top-Down). |
| **Problema a Resolver** | Demostrar cómo una base de datos relacional moderna puede actuar como motor de lógica transaccional ACID para un videojuego interactivo en tiempo real, evitando trampas, corrupción de estado y condiciones de carrera. |
| **Alcance Funcional** | Creación de héroe (3 clases), exploración de 8 salas interconectadas, combate en tiempo real contra 7 enemigos con IA, botín procedural, inventario modal (Usar/Equipar), Mercader (compra con oro), cofres interactivos, misiones, ranking global, Cloud Save JSON y auditoría Anti-Cheat. |
| **Actores del Sistema** | 1) **Jugador Humano** (interactúa vía Unity 2D o MySQL Workbench). 2) **Motor MySQL 8.0+** (validador autoritativo, Triggers y Event Scheduler). 3) **IA Enemiga** (máquina de estados 2D con telegrafiado). |
| **Reglas de Negocio Críticas** | **RN-1:** Acceso a Sala 6 (*Tesorería Real*) exige `nivel >= 3` y poseer Item #4 (`Llave Real de Oro`). **RN-2:** Golpe Crítico x2 si `FLOOR(1 + RAND() * 100) < agilidad`. **RN-3:** Muerte (`HP <= 0`) transporta automáticamente a Sala 1 con 100 % HP y penalización del 20 % de oro (`tg_muerte_jugador`). **RN-4:** Regeneración pasiva de `+5 HP / +5 MP` cada 30 s en zonas seguras (`evt_regeneracion_pasiva`). **RN-5:** Bloqueo Anti-Cheat si velocidad > `25 u/s`. |
| **Decisiones Clave Previas** | Uso de `InnoDB` + `FOR UPDATE` en combate; `BEFORE UPDATE` en `tg_muerte_jugador` para evitar Error 1442; `async/await` con `MySqlConnector` en C#; física 2D con `Rigidbody2D` (`gravityScale = 0`, `Continuous`); barreras sólidas + triggers `[E]` en todas las puertas. |

---

## 2. El Documento de Especificaciones (ERS — Norma IEEE 830)

### I. Introducción

#### A. Referencia del sistema
- **Nombre:** La Mazmorra de Sombras.
- **Esquema de Base de Datos:** `mazmorra_sombras_db` (MySQL Server 8.0+, `InnoDB`, `utf8mb4_unicode_ci`).
- **Módulos Backend (SQL):** Definición DDL (13 tablas), Datos Semilla DML (8 salas, 7 enemigos, 6 ítems, 3 misiones, 4 tiers de loot), 8 Stored Procedures ACID, 1 Trigger (`tg_muerte_jugador`) y 1 Event (`evt_regeneracion_pasiva`).
- **Módulos Cliente (Unity 2D C#):** `GameManager2D`, `PlayerController2D`, `EnemyAI2D`, `EnemyAnimator2D`, `DamageFeedback2D`, `RoomDoor2D`, `ChestInteractable2D`, `MerchantNPC2D`, `CameraFollow2D`, `DatabaseConfig` y constructores de Editor (`ProceduralSpriteGenerator2D`, `Dungeon2DSceneBuilder`, `MySqlDiagnosticsTool`).

#### B. Descripción general
**La Mazmorra de Sombras** es un videojuego RPG de arquitectura híbrida cliente-servidor donde **MySQL 8.0+ actúa como fuente única de verdad autoritativa** y **Unity Engine 2D** proporciona una experiencia visual retro 16-bit en vista cenital (*Top-Down*). El jugador crea un héroe eligiendo entre **Guerrero**, **Mago** o **Pícaro**, explora un mapa de **8 salas interconectadas**, combate contra enemigos con IA y ataques telegrafiados, abre cofres con botín procedural, compra equipamiento al Mercader Errante en la Sala 1, gestiona su inventario y misiones, y sincroniza su progreso en la nube en formato `JSON`.

#### C. Restricciones del proyecto
1. **Motor Relacional:** Obligatoriamente MySQL 8.0+, motor transaccional `InnoDB` y codificación `utf8mb4` (`utf8mb4_unicode_ci`).
2. **Asincronía en Cliente:** Todas las consultas SQL desde Unity deben ejecutarse mediante `async/await` (`MySqlConnector`) para no congelar el hilo principal de renderizado ni la física 2D.
3. **Generación 100 % Procedural:** Todos los sprites pixel-art (`FilterMode.Point`, sin mipmaps, sin compresión), fotogramas de animación y marcos UI 9-Slice se generan por código en Unity Editor, eliminando dependencias de assets externos de pago.
4. **Seguridad de Conexión Local:** Cadena de conexión configurada con `AllowPublicKeyRetrieval=True;SslMode=None;CharSet=utf8mb4;ConnectionTimeout=5;` para compatibilidad directa con `caching_sha2_password` en servidores MySQL 8.0 locales.

---

### II. Descripción de la información

#### Requisitos de Hardware y Software

| Categoría | Componente | Requisito Mínimo / Entorno Validado |
| :--- | :--- | :--- |
| **Hardware** | Procesador | CPU multinúcleo x86_64 o Apple Silicon (M1/M2/M3). |
| **Hardware** | Memoria RAM | 8 GB RAM (16 GB recomendados para Unity + MySQL Workbench simultáneos). |
| **Hardware** | Pantalla | Resolución 1920×1080 (escalado responsivo vía `CanvasScaler`). |
| **Software** | SGBD | MySQL Server 8.0+ y MySQL Workbench 8.0+. |
| **Software** | Motor Gráfico | Unity Engine LTS / Unity 6 (`6000.6.3f1`), soporte 2D (`com.unity.ugui`). |
| **Software** | Conector .NET | `MySqlConnector 2.3.7` (.NET Standard 2.1) + dependencias en `Assets/Plugins/MySqlConnector/`. |

#### A. Representación del flujo de la información

##### 1. Flujo de datos
Las acciones del jugador en Unity generan parámetros tipados hacia los Stored Procedures de MySQL. La base de datos valida las reglas de negocio, persiste los cambios de forma atómica y retorna parámetros `OUT` y `ResultSets` que actualizan el HUD, el minimapa, el inventario y la consola narrativa.

```mermaid
flowchart LR
    U[Jugador en Unity 2D] -->|Nickname y Clase| SP1[sp_crear_jugador]
    U -->|Dirección N/S/E/O con tecla E| SP2[sp_moverse]
    U -->|Espacio / Clic + OverlapCircleAll| SP3[sp_atacar]
    U -->|Posición X,Y + JSON cada 8s| SP4[sp_unity_sincronizar_posicion_cloudsave]
    U -->|Cofres / Muerte Enemigo| SP5[sp_unity_generar_loot_enemigo]
    U -->|Mercader Sala 1| SP6[sp_comprar_objeto]
    SP1 & SP2 & SP3 & SP4 & SP5 & SP6 --> DB[(mazmorra_sombras_db InnoDB)]
    DB -->|sp_obtener_estado_completo| HUD[HUD, Minimapa, Consola, Inventario y Enemigos 2D]
    DB -->|Velocidad > 25 u/s| AC[logs_anticheat]
    DB -->|HP <= 0| TG[tg_muerte_jugador -> Spawn Sala 1]
```

##### 2. Flujo de control
Secuencia asíncrona de una interacción de combate completa con bloqueo pesimista `FOR UPDATE` y liberación garantizada de estado en C#:

```mermaid
sequenceDiagram
    participant J as PlayerController2D
    participant GM as GameManager2D
    participant DB as MySQL (sp_atacar)
    participant E as EnemyAI2D / DamageFeedback2D

    J->>GM: Pulsa Espacio/Clic (Input Buffer 0.18s)
    GM->>GM: _estaAtacando = true; OverlapCircleAll(4.5f)
    GM->>DB: CALL sp_atacar(id_jugador, id_enemigo, @log)
    activate DB
    DB->>DB: START TRANSACTION + SELECT ... FOR UPDATE
    DB->>DB: Tirada Crítico (RAND < agilidad) + Actualizar HP/EXP/Oro/Misiones
    DB->>DB: INSERT log_aventura + COMMIT
    DB-->>GM: OUT @log_combate
    deactivate DB
    GM->>E: PlayDamageAnimation(dir, dano, critico)
    GM->>DB: CALL sp_obtener_estado_completo(id_jugador)
    DB-->>GM: 4 ResultSets (Estado, Inventario, Enemigos, Ranking)
    GM->>GM: finally { _estaAtacando = false; btnAtacar.interactable = true; }
```

#### B. Representación del contenido de la información (Diccionario de las 13 Tablas)

| # | Tabla | Clave Primaria (PK) | Claves Foráneas (FK) e Índices | Propósito Funcional y Campos Principales |
| :---: | :--- | :--- | :--- | :--- |
| 1 | `catalogo_objetos` | `id_objeto` (INT AI) | `IDX(tipo)` | Catálogo maestro de ítems (`nombre`, `tipo ENUM('ARMA','ARMADURA','POCION','LLAVE')`, `efecto_valor`, `descripcion`). **Item #4 obligatorio:** `'Llave Real de Oro'`. |
| 2 | `mapa_salas` | `id_sala` (INT AI) | FK autoreferenciadas `sala_norte/sur/este/oeste_id`, FK `clave_requerida_id` | Grafo de 8 salas (`nombre`, `descripcion`, `es_zona_segura`, `esta_bloqueada`). |
| 3 | `jugadores_rpg` | `id_jugador` (INT AI) | `UNIQUE(nickname)`, FK `sala_actual_id`, `IDX(estado)` | Estado autoritativo del héroe (`clase ENUM`, `nivel`, `puntos_vida/max`, `puntos_mana/max`, `fuerza`, `inteligencia`, `agilidad`, `oro`, `experiencia`, `estado`, `fecha_creacion`). |
| 4 | `inventario_jugador` | `id_inventario` (INT AI) | FK `id_jugador`, FK `id_objeto`, `UNIQUE(id_jugador, id_objeto)` | Relación M:N de pertenencia (`cantidad`, `equipado BOOLEAN`) que habilita `ON DUPLICATE KEY UPDATE`. |
| 5 | `enemigos` | `id_enemigo` (INT AI) | FK `sala_id`, FK `id_item_drop` | Instancias de enemigos (`nombre`, `puntos_vida/max`, `fuerza_ataque`, `exp_recompensa`, `oro_recompensa`). |
| 6 | `misiones` | `id_mision` (INT AI) | FK `recompensa_item_id` | Catálogo de quests (`titulo`, `descripcion`, `objetivo_enemigo_nombre`, `cantidad_requerida`, `recompensa_exp`, `recompensa_oro`). |
| 7 | `misiones_jugador` | `(id_jugador, id_mision)` | FK `id_jugador`, FK `id_mision` | Seguimiento de progreso (`progreso_actual`, `completada`, `entregada`). |
| 8 | `log_aventura` | `id_log` (BIGINT AI) | FK `id_jugador`, `IDX(id_jugador, fecha_evento)` | Bitácora inmutable de eventos (`tipo_evento`, `mensaje`, `fecha_evento TIMESTAMP`). |
| 9 | `personajes_unity` | `id_personaje` (INT AI) | FK `id_jugador` | Persistencia espacial 2D/3D (`nombre_personaje`, `nivel`, `posicion_x/y/z FLOAT`, `escena_actual`, `ultima_conexion ON UPDATE CURRENT_TIMESTAMP`). |
| 10 | `guardado_nube_json` | `id_personaje` (PK/FK) | FK `id_personaje` | Cloud Save semiestructurado (`datos_misiones JSON`, `arbol_habilidades JSON`, `atributos_equipados JSON`). |
| 11 | `tabla_clasificacion` | `id_registro` (INT AI) | FK `id_personaje`, `IDX(puntuacion_maxima DESC, tiempo_record_segundos ASC)` | Leaderboard global optimizado para consultas Top 5. |
| 12 | `sistema_loot` | `id_loot` (INT AI) | `CHECK(0.01 <= drop_rate_pct <= 100.00)`, `IDX(drop_rate_pct)` | Tabla de probabilidades de botín procedural (`nombre_item`, `tipo_item ENUM`, `drop_rate_pct DECIMAL(5,2)`, `valor_oro`). |
| 13 | `logs_anticheat` | `id_log` (BIGINT AI) | FK `id_personaje`, `IDX(id_personaje, fecha_evento)` | Auditoría de anomalías físicas (`distancia_detectada`, `vel_calculada`, `ip_origen`, `fecha_evento`). |

#### C. Descripción de la interfaz del sistema

La interfaz gráfica adopta una estética **16-Bit Retro RPG** (marcos azul medianoche con doble borde dorado/marfil 9-Slice `FilterMode.Point`, `Canvas.pixelPerfect = true` y overlay sutil de scanlines CRT con `raycastTarget = false`):

- **`05_Modal_Login` (Pantalla de Inicio):** Tarjeta de creación con campo de Nickname (validación visual verde/rojo en vivo), selector de 3 clases (`Guerrero`, `Mago`, `Pícaro`), barras de estadísticas en vivo, vista previa pixel-art del héroe e indicador de estado de conexión MySQL.
- **`01_HUD_Jugador` (Top-Left):** Cabecera con nombre, clase y nivel; barras de `HP`, `MP` y `EXP`; fila de Oro y sala actual.
- **`02_Minimapa_8Salas` (Top-Right):** Radar 2D de las 8 salas con líneas conectoras doradas que resalta en dorado la sala actual y en verde las zonas seguras (Salas 1, 6 y 8).
- **`03_Consola_Narrativa` (Bottom-Left):** Caja de diálogo RPG con `ScrollRect`, auto-scroll y Rich Text coloreado (dorado para salas, cian para entorno, rojo para combate, verde para curación/botín).
- **`04_Panel_Acciones` (Bottom-Right):** Cruceta direccional (`Norte`, `Sur`, `Este`, `Oeste`, `Mirar`) y accesos directos (`Atacar`, `Guardar Nube`, `Inventario (I)`, `Misiones (M)`).
- **`06_Ventana_Inventario`, `08_Ventana_Misiones` y `09_Ventana_Mercader`:** Ventanas modales centradas (`760×520` para Inventario) con botones `Usar`/`Equipar`, compra ACID con oro y cierre mediante `[X]`, `Escape` o clic en el fondo oscuro.

| Tecla / Control | Contexto | Acción Ejecutada |
| :--- | :--- | :--- |
| `W / A / S / D` o `Flechas` | Exploración 2D | Movimiento suave con aceleración (`65`) y frenado (`55`) en `Rigidbody2D`. |
| `Shift` o `Clic Derecho` | Exploración / Combate | Esquiva / Dash (`0.18 s`, estela visual e invulnerabilidad temporal). |
| `Espacio`, `F` o `Clic Izquierdo` | Combate | Ataque con *input buffering* (`0.18 s`), auto-apuntado (`4.5 f`) y `sp_atacar`. |
| `E` | Puertas / Cofres / Mercader | Cruzar puerta (`sp_moverse`), abrir cofre (`sp_unity_generar_loot_enemigo`) o abrir tienda (`sp_comprar_objeto`). |
| `I` / `M` / `Escape` | HUD / Modales | Abrir/cerrar Inventario central, Misiones o cerrar cualquier modal activo. |
| `A / D`, `← / →`, `Tab`, `Enter` | Menú Login | Navegación completa sin ratón para elegir clase, foco y entrar al juego. |

---

### III. Descripción funcional

#### A. Partición funcional
El sistema se divide en cinco subsistemas desacoplados:
1. **Capa Relacional (DDL/DML):** Definición de las 13 tablas, claves foráneas, restricciones y carga inicial de 8 salas, 7 enemigos, 6 ítems y 3 misiones.
2. **Motor Transaccional (Stored Procedures):** 8 procedimientos almacenados que encapsulan toda regla de negocio bajo aislamiento ACID.
3. **Automatización Autónoma:** Trigger `tg_muerte_jugador` y evento periódico `evt_regeneracion_pasiva`.
4. **Seguridad y Auditoría:** Control Anti-Cheat en `sp_unity_sincronizar_posicion_cloudsave` y bitácora inmutable `log_aventura`.
5. **Cliente Interactivo Unity 2D:** Renderizado pixel-art, física 2D, IA enemiga con telegrafiado, feedback de daño y UI reactiva.

#### B. Descripción funcional

##### 1. Narrativa de procesamiento
- **Creación de héroe (`sp_crear_jugador`):** Valida unicidad del nickname, asigna atributos base mediante `CASE` (`GUERRERO`: 120 HP / 30 MP / 20 FUE; `MAGO`: 80 HP / 100 MP / 25 INT; `PICARO`: 95 HP / 50 MP / 25 AGI), entrega 2 pociones iniciales, asigna las 3 misiones activas y crea simultáneamente su perfil espejo en `personajes_unity`, `guardado_nube_json` y `tabla_clasificacion`.
- **Exploración (`sp_moverse`):** Bloquea la fila del jugador (`FOR UPDATE`), consulta la sala destino según la dirección, valida la restricción de la Sala 6 (`nivel >= 3` + Item #4) saliendo con `LEAVE sp_main` si no se cumple, actualiza `sala_actual_id` y registra el desplazamiento en `log_aventura`.
- **Combate (`sp_atacar`):** Bloquea jugador y enemigo (`FOR UPDATE`), evalúa crítico x2 (`FLOOR(1 + RAND()*100) < agilidad`), descuenta HP y, si el enemigo cae (`HP <= 0`), otorga EXP/oro, sube nivel cada `nivel * 100` EXP, actualiza `tabla_clasificacion`, entrega botín con `ON DUPLICATE KEY UPDATE` y avanza el progreso en `misiones_jugador`.
- **Loot Procedural (`sp_unity_generar_loot_enemigo`):** Ejecuta `ROUND(RAND() * 100, 2)` y selecciona el objeto más raro en `sistema_loot` con `drop_rate_pct >= tirada`.
- **Mercader (`sp_comprar_objeto`):** Verifica saldo con `FOR UPDATE`, descuenta oro y agrega el objeto al inventario atómicamente.

##### 2. Restricciones / Limitaciones
- La Sala 6 (*Tesorería Real*) permanece físicamente bloqueada y denegada en servidor hasta cumplir `nivel >= 3` y poseer `'Llave Real de Oro'` (`id_objeto = 4`).
- El sistema Anti-Cheat rechaza actualizaciones de coordenadas cuya velocidad euclidiana supere `25.0 u/s` dentro de la misma escena.
- Requiere servicio MySQL Server local activo en `127.0.0.1:3306`.

##### 3. Requisitos de rendimiento
- Consultas de lectura y escritura indexadas (`PK`, `uk_jugador_objeto`, `idx_leaderboard_score`) con tiempo de respuesta `< 50 ms` en local.
- Llamadas no bloqueantes (`async/await`) para mantener `60 FPS` constantes en Unity 2D.
- Sincronización Cloud Save throttled cada `8 segundos` para evitar saturar el pool de conexiones.

##### 4. Restricciones de diseño
- Todas las operaciones de mutación se ejecutan dentro de `START TRANSACTION` / `COMMIT` / `ROLLBACK` con `DECLARE EXIT HANDLER FOR SQLEXCEPTION`.
- `tg_muerte_jugador` se implementa obligatoriamente como `BEFORE UPDATE` para modificar `NEW.*` en vuelo y evitar el **Error 1442** de MySQL (*Can't update table in stored function/trigger*).
- Física 2D basada estrictamente en `Rigidbody2D` (`Continuous`) + `BoxCollider2D` sólidos en muros y puertas (`RoomDoor2D`).

##### 5. Diagramas de soporte

**Flujo de `sp_moverse` y `sp_atacar`:**
```mermaid
flowchart TD
    A[Inicio sp_moverse] --> B[START TRANSACTION + SELECT sala, nivel FOR UPDATE]
    B --> C{Existe salida en dirección?}
    C -- No --> D[ROLLBACK + Mensaje Muro]
    C -- Sí --> E{Sala 6 o Bloqueada?}
    E -- Sí --> F{Nivel >= 3 y tiene Item #4?}
    F -- No --> G[ROLLBACK + ACCESO DENEGADO + LEAVE]
    F -- Sí --> H[UPDATE sala_actual_id + INSERT log_aventura + COMMIT]
    E -- No --> H
```

**Máquina de estados de la IA Enemiga (`EnemyAI2D`):**
```mermaid
stateDiagram-v2
    [*] --> Idle
    Idle --> Perseguir: Jugador <= 6.5 u
    Perseguir --> PreparandoAtaque: Distancia <= rangoAtaque
    PreparandoAtaque --> Perseguir: Telegrafiado 0.35s + Embestida + Daño
    Perseguir --> Regresar: Distancia > 10.5 u
    Regresar --> Idle: Llega al origen
    Regresar --> Perseguir: Jugador vuelve a <= 5.2 u
    Perseguir --> Muerto: HP <= 0 (Partículas)
    PreparandoAtaque --> Muerto: HP <= 0
    Muerto --> [*]
```

#### C. Descripción del control

##### 1. Especificación del control
- **Concurrencia:** `SELECT ... FOR UPDATE` sobre `jugadores_rpg` y `enemigos` serializa accesos concurrentes impidiendo duplicación de recompensas o HP negativos inconsistentes.
- **Manejo de Excepciones SQL:** Cada procedimiento declara `DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; SET p_status = 'ERROR_...'; END;`.
- **Automatización:** `tg_muerte_jugador` detecta `NEW.puntos_vida <= 0 AND OLD.puntos_vida > 0`, reubica al héroe en Sala 1, restaura 100 % HP/MP, aplica `NEW.oro = FLOOR(NEW.oro * 0.80)` y escribe en `log_aventura`. Por su parte, `evt_regeneracion_pasiva` se ejecuta cada `30 SECOND` curando `+5 HP / +5 MP` (acotado con `LEAST`) a jugadores vivos en zonas seguras.

##### 2. Restricciones de diseño
- Orden consistente de adquisición de bloqueos (`jugadores_rpg` antes que `enemigos`) para prevenir *deadlocks*.
- En C#, toda llamada de combate está protegida con `try / catch / finally` para garantizar que `_estaAtacando` y `btnAtacar.interactable` se liberen siempre.

---

### IV. Descripción del comportamiento

#### A. Estados del sistema

```mermaid
stateDiagram-v2
    [*] --> Inicio_SeleccionClase
    Inicio_SeleccionClase --> Exploracion_2D: sp_crear_jugador = SUCCESS
    Exploracion_2D --> Interaccion: Tecla E en Puerta / Cofre / Mercader
    Interaccion --> Exploracion_2D: sp_moverse / Loot / Compra
    Exploracion_2D --> Combate_Activo: Espacio / Clic o Aggro Enemigo
    Combate_Activo --> Exploracion_2D: Enemigo derrotado + Loot
    Combate_Activo --> Muerte_Respawn: HP <= 0 (tg_muerte_jugador)
    Muerte_Respawn --> Exploracion_2D: Respawn Sala 1 (-20% Oro)
    Exploracion_2D --> Inventario_Modal: Tecla I (Pausa jugador)
    Inventario_Modal --> Exploracion_2D: Tecla I / ESC / [X]
    Interaccion --> Victoria_Tesoreria: Entrada válida a Sala 6 (Nv>=3 + Llave #4)
```

#### B. Sucesos y acciones

| Suceso Externo / Interno | Respuesta en Unity 2D | Respuesta en MySQL 8.0+ |
| :--- | :--- | :--- |
| Jugador envía Nickname duplicado | Borde rojo + mensaje de error en `05_Modal_Login`. | `sp_crear_jugador` hace `ROLLBACK` y retorna `'ERROR_NICKNAME_DUPLICADO'`. |
| Jugador camina contra una puerta sin pulsar `E` | La barrera sólida (`BoxCollider2D`) lo detiene; aparece `[E] Entrar a...`. | Ninguna consulta (sin cambios de sala accidentales). |
| Jugador pulsa `E` frente a Sala 6 sin requisitos | Banner rojo de acceso denegado; puerta sigue bloqueada. | `sp_moverse` hace `ROLLBACK` y retorna `'ACCESO DENEGADO'`. |
| Jugador ataca (`Espacio`/Clic) a enemigo | VFX espada/magia, `DamageFeedback2D` (blanco→rojo, squash, knockback, texto flotante) + Screen Shake si crítico. | `sp_atacar` (`FOR UPDATE`), aplica daño (x2 si crítico), actualiza EXP/oro/misiones y genera loot si muere. |
| Enemigo completa ataque telegrafiado (`!`) | Si el jugador hace Dash: `¡ESQUIVADO!`; si impacta: `DamageFeedback2D` en héroe + vignette roja + Screen Shake. | `UPDATE jugadores_rpg SET puntos_vida = GREATEST(0, puntos_vida - @d)`; si llega a `0`, dispara `tg_muerte_jugador`. |
| Temporizador interno de 30 s en Zona Segura | El siguiente refresco actualiza barras de HP y MP. | `evt_regeneracion_pasiva` suma `+5 HP` y `+5 MP` sin superar máximos. |
| Movimiento anómalo (`> 25 u/s`) | Log `[CLOUD SAVE] BLOCKED_ANTICHEAT_SPEEDHACK`. | `sp_unity_sincronizar_posicion_cloudsave` bloquea la posición e inserta en `logs_anticheat`. |

---

### V. Criterios de validación

#### A. Límites de rendimiento
- Umbral físico Anti-Cheat: `25.0 u/s` (el Dash del jugador opera a `15.5 u/s` durante `0.18 s`, manteniéndose siempre en rango legítimo).
- `ConnectionTimeout = 5` segundos para evitar bloqueos indefinidos si el servidor MySQL está detenido.
- Acotación estricta de salud y maná mediante `LEAST(..., puntos_vida_max)` y `GREATEST(0, ...)`.

#### B. Clases de pruebas
1. **Pruebas unitarias SQL:** Ejecución de la batería automatizada al final de `Script_BaseDeDatos.sql`.
2. **Pruebas de diagnóstico e integración:** Ejecución de `Mazmorra 2D > 2. Verificar Conexión MySQL` (`MySqlDiagnosticsTool.cs`).
3. **Pruebas funcionales 2D:** Verificación de colisiones con muros/puertas, tecla `E`, Dash, animaciones de daño, cofres, mercader y modales (`I`, `M`).
4. **Pruebas negativas:** Nickname duplicado, intento de entrada a Sala 6 sin Llave #4, SpeedHack simulado y compra sin oro suficiente.

#### C. Respuesta esperada del SW (Casos de Prueba Validados)

| ID | Caso de Prueba | Entrada | Precondición | Resultado Esperado | Estado |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **CP-01** | Creación válida de héroe | `sp_crear_jugador('HeroeSombras', 'GUERRERO', @st)` | Nickname libre | `@st = 'SUCCESS'`, 120 HP, 20 FUE, Sala 1, perfil Unity y JSON creados. | **OK** |
| **CP-02** | Nickname duplicado | `sp_crear_jugador('HeroeSombras', 'MAGO', @st)` | Nickname ya existente | `@st = 'ERROR_NICKNAME_DUPLICADO'`, sin inserción (`ROLLBACK`). | **OK** |
| **CP-03** | Acceso denegado a Sala 6 | `sp_moverse(id, 'NORTE', @res)` desde Sala 5 | Nivel 1 sin Item #4 | Mensaje `ACCESO DENEGADO`, jugador permanece en Sala 5. | **OK** |
| **CP-04** | Combate ACID y Crítico | `sp_atacar(1, 1, @log)` | Jugador y enemigo en Sala 2 | Descuenta HP (x2 si crítico), contraataque enemigo y registro en `log_aventura`. | **OK** |
| **CP-05** | Muerte y Respawn (Trigger) | `puntos_vida` llega a `<= 0` | Jugador con 100 oro fuera de Sala 1 | `tg_muerte_jugador` mueve a Sala 1, restaura 100 % HP y deja 80 oro (sin Error 1442). | **OK** |
| **CP-06** | Detección Anti-Cheat | Coordenadas con velocidad `> 25 u/s` | Personaje activo en misma escena | `@status = 'BLOCKED_ANTICHEAT_SPEEDHACK'` y registro en `logs_anticheat`. | **OK** |
| **CP-07** | Compra en Mercader | `sp_comprar_objeto(1, 1, 20, @st)` | Jugador con `oro >= 20` | `@st = 'SUCCESS'`, `-20` oro y `+1` Poción en `inventario_jugador`. | **OK** |
| **CP-08** | Puerta bloqueada sin `E` | Caminar hacia puerta abierta | En cualquier sala 2D | Barrera física detiene al jugador; muestra `[E] Entrar a...` sin teletransportar. | **OK** |

#### D. Consideraciones especiales
- Activar `SET GLOBAL event_scheduler = ON;` en MySQL Server para habilitar `evt_regeneracion_pasiva`.
- Mantener `AllowPublicKeyRetrieval=True;SslMode=None;` en `DatabaseConfig.cs` para conexiones locales con MySQL 8.0+ (`caching_sha2_password`).
- Formatear siempre coordenadas float en JSON con `CultureInfo.InvariantCulture` para evitar comas decimales (`1,25`) en sistemas en español.

---

### VI. Bibliografía
1. **IEEE Std 830-1998**, *IEEE Recommended Practice for Software Requirements Specifications*, Institute of Electrical and Electronics Engineers.
2. **Oracle Corporation**, *MySQL 8.0 Reference Manual* (InnoDB Locking, Stored Routines, Triggers, Event Scheduler, JSON Data Type).
3. **Unity Technologies**, *Unity 6 Scripting Reference — 2D Physics (`Rigidbody2D`, `Physics2D`), UI Canvas & Editor Scripting (`SerializedObject`)*.
4. **MySqlConnector Documentation**, *Async ADO.NET Provider for MySQL and MariaDB* (`https://mysqlconnector.net/`).
5. **CCC Madrid — 1º DAM**, *Guía Práctica y Especificación del Proyecto Integrador: La Mazmorra de Sombras* (Curso 2026–2027).

---

### VII. Apéndice

#### Glosario Técnico
- **ACID:** Propiedades de transacciones de bases de datos: *Atomicity, Consistency, Isolation, Durability*.
- **InnoDB:** Motor de almacenamiento por defecto en MySQL 8.0+ con soporte para transacciones, claves foráneas y bloqueo a nivel de fila.
- **`FOR UPDATE`:** Bloqueo pesimista exclusivo de fila durante una transacción hasta `COMMIT` o `ROLLBACK`.
- **Error 1442 (*Mutating Table*):** Restricción de MySQL que impide ejecutar un `UPDATE` sobre la misma tabla que disparó un trigger; se evita usando `BEFORE UPDATE` sobre `NEW.*`.
- **`ON DUPLICATE KEY UPDATE`:** Sentencia atómica que inserta una fila o actualiza la existente si hay colisión de clave única (`uk_jugador_objeto`).
- **`Event Scheduler`:** Planificador interno de tareas periódicas de MySQL Server.
- **`Rigidbody2D` / `SmoothDamp` / *Input Buffering* / *9-Slice*:** Componentes y técnicas de Unity 2D para física continua, seguimiento suave de cámara, ventana de anticipación de comandos de ataque y escalado de marcos UI sin deformar bordes.

#### Matriz de Cumplimiento de la Rúbrica de Evaluación (100 pts)

| Criterio de Evaluación | Peso | Evidencia Implementada en el Proyecto |
| :--- | :---: | :--- |
| **Diseño Relacional y Normalización** | **25 pts** | 13 tablas `InnoDB`/`utf8mb4` en 3FN con PK, FK, índices compuestos (`uk_jugador_objeto`, `idx_leaderboard_score`), `ENUM`, `JSON` y `CHECK`. |
| **Lógica Almacenada y Transacciones ACID** | **35 pts** | 8 Stored Procedures con `START TRANSACTION`, `COMMIT`, `ROLLBACK`, `FOR UPDATE` y `DECLARE EXIT HANDLER FOR SQLEXCEPTION`. |
| **Automatización (Triggers, Events y Anti-Cheat)** | **25 pts** | `tg_muerte_jugador` (`BEFORE UPDATE`, sin Error 1442), `evt_regeneracion_pasiva` (cada 30 s) y detección euclidiana SpeedHack en `logs_anticheat`. |
| **Documentación y Calidad de Código** | **15 pts** | Código SQL y C# modular y comentado, `MySqlDiagnosticsTool.cs`, Memoria Técnica IEEE 830 en Markdown y HTML imprimible a PDF con diagramas Mermaid. |

---

## 3. El Documento de Diseño

### 3.1. Estructuras de datos y su implementación
- **Tipos SQL optimizados:** `ENUM` restringe valores válidos en `clase`, `estado`, `tipo` y `tipo_item` a nivel de motor; `DECIMAL(5,2)` garantiza precisión exacta en porcentajes `drop_rate_pct` (`0.01` a `100.00`); `JSON` almacena árboles de habilidades y misiones semiestructuradas en `guardado_nube_json`; el índice `idx_leaderboard_score (puntuacion_maxima DESC, tiempo_record_segundos ASC)` acelera el Top 5 sin *filesort*.
- **Grafo de 8 Salas:** Implementado como lista de adyacencia autorreferenciada (`sala_norte/sur/este/oeste_id`) en `mapa_salas`, replicada espacialmente en `GameManager2D.CentrosSalas2D` (malla 2D con paso de 16 unidades).
- **Estructuras en C#:** `DatabaseConfig` (serializable en Inspector), `EstadoIA` (`Idle`, `Perseguir`, `PreparandoAtaque`, `Regresar`, `Muerto`) y cachés locales en `GameManager2D` para minimizar latencia de renderizado.

### 3.2. Diseño orientado a objetos (Diagrama de Clases C#)

```mermaid
classDiagram
    class DatabaseConfig {
        +string Host
        +uint Port
        +string Database
        +string User
        +string Password
        +BuildConnectionString() string
    }

    class GameManager2D {
        +DatabaseConfig dbConfig
        -int _idJugador
        -int _idPersonaje
        -int _salaActualId
        -bool _estaAtacando
        +AtacarEnemigoAsync() Task
        +MoverJugadorAsync(string dir) Task
        +RecibirDanoEnemigoAsync(string nom, int dano, Vector2 dir) Task
        +SincronizarCloudSaveAsync(bool sil) Task
        +RefrescarEstadoCompletoAsync(bool narr) Task
    }

    class PlayerController2D {
        -Rigidbody2D _rb
        -float velocidadMaxima
        -float acceleration
        -float deceleration
        +bool EsInvulnerable
        +ConfigurarClaseVisual(string clase)
        +TeletransportarASala(Vector2 destino)
        +PlayHitFeedback(Vector2 dir, int dano)
    }

    class EnemyAI2D {
        +int idEnemigo
        +int salaId
        +int puntosVidaActual
        +int danoAtaque
        -EstadoIA _estado
        +RecibirImpactoVisual(Vector2 origen, int dano, bool crit)
        +SincronizarSalud(int hp, int max)
    }

    class DamageFeedback2D {
        +bool EstaRecibiendoDano
        -bool esHeroe
        +PlayDamageAnimation(Vector2 dir, int dano, bool crit)
    }

    class EnemyAnimator2D {
        +Sprite[] idleFrames
        +Sprite[] walkFrames
        +Sprite[] attackFrames
        +PlayTelegraphAndLunge(Vector2 dir, float dur) IEnumerator
        +SpawnDeathParticles()
    }

    class RoomDoor2D {
        +string direccion
        +string salaDestinoNombre
        +bool esPuertaBloqueada
        +BoxCollider2D barreraSolida
        +DesbloquearVisualmente()
    }

    class ChestInteractable2D {
        +string nombreCofre
        +MarcarAbierto()
    }

    class MerchantNPC2D {
        +bool EstaJugadorCerca
    }

    class CameraFollow2D {
        -float smoothTime
        -float lookAheadDistance
        +TriggerShake(float intensity, float dur)
        +SnapTo(Vector2 pos)
    }

    GameManager2D *-- DatabaseConfig
    GameManager2D --> PlayerController2D
    GameManager2D --> CameraFollow2D
    GameManager2D --> EnemyAI2D
    GameManager2D --> RoomDoor2D
    GameManager2D --> ChestInteractable2D
    GameManager2D --> MerchantNPC2D
    PlayerController2D --> DamageFeedback2D
    PlayerController2D --> EnemyAnimator2D
    EnemyAI2D --> DamageFeedback2D
    EnemyAI2D --> EnemyAnimator2D
    DamageFeedback2D --> CameraFollow2D
```

### 3.3. Diseño relacional (Diagrama EER — 13 Tablas)

```mermaid
erDiagram
    catalogo_objetos ||--o{ mapa_salas : "clave_requerida_id"
    mapa_salas ||--o{ mapa_salas : "N / S / E / O"
    mapa_salas ||--o{ jugadores_rpg : "sala_actual_id"
    mapa_salas ||--o{ enemigos : "sala_id"
    catalogo_objetos ||--o{ enemigos : "id_item_drop"
    catalogo_objetos ||--o{ inventario_jugador : "id_objeto"
    jugadores_rpg ||--o{ inventario_jugador : "id_jugador"
    catalogo_objetos ||--o{ misiones : "recompensa_item_id"
    jugadores_rpg ||--o{ misiones_jugador : "id_jugador"
    misiones ||--o{ misiones_jugador : "id_mision"
    jugadores_rpg ||--o{ log_aventura : "id_jugador"
    jugadores_rpg ||--o{ personajes_unity : "id_jugador"
    personajes_unity ||--|| guardado_nube_json : "id_personaje"
    personajes_unity ||--o{ tabla_clasificacion : "id_personaje"
    personajes_unity ||--o{ logs_anticheat : "id_personaje"

    catalogo_objetos {
        int id_objeto PK
        varchar nombre
        enum tipo
        int efecto_valor
        text descripcion
    }
    mapa_salas {
        int id_sala PK
        varchar nombre
        text descripcion
        int sala_norte_id FK
        int sala_sur_id FK
        int sala_este_id FK
        int sala_oeste_id FK
        boolean es_zona_segura
        boolean esta_bloqueada
        int clave_requerida_id FK
    }
    jugadores_rpg {
        int id_jugador PK
        varchar nickname UK
        enum clase
        int sala_actual_id FK
        int nivel
        int puntos_vida
        int puntos_vida_max
        int puntos_mana
        int puntos_mana_max
        int fuerza
        int inteligencia
        int agilidad
        int oro
        int experiencia
        enum estado
        datetime fecha_creacion
    }
    inventario_jugador {
        int id_inventario PK
        int id_jugador FK
        int id_objeto FK
        int cantidad
        boolean equipado
    }
    enemigos {
        int id_enemigo PK
        varchar nombre
        int sala_id FK
        int puntos_vida
        int puntos_vida_max
        int fuerza_ataque
        int exp_recompensa
        int oro_recompensa
        int id_item_drop FK
    }
    misiones {
        int id_mision PK
        varchar titulo
        text descripcion
        varchar objetivo_enemigo_nombre
        int cantidad_requerida
        int recompensa_exp
        int recompensa_oro
        int recompensa_item_id FK
    }
    misiones_jugador {
        int id_jugador PK, FK
        int id_mision PK, FK
        int progreso_actual
        boolean completada
        boolean entregada
    }
    log_aventura {
        bigint id_log PK
        int id_jugador FK
        varchar tipo_evento
        text mensaje
        timestamp fecha_evento
    }
    personajes_unity {
        int id_personaje PK
        int id_jugador FK
        varchar nombre_personaje
        int nivel
        float posicion_x
        float posicion_y
        float posicion_z
        varchar escena_actual
        datetime ultima_conexion
    }
    guardado_nube_json {
        int id_personaje PK, FK
        json datos_misiones
        json arbol_habilidades
        json atributos_equipados
    }
    tabla_clasificacion {
        int id_registro PK
        int id_personaje FK
        int puntuacion_maxima
        int tiempo_record_segundos
        datetime fecha_alcanzado
    }
    sistema_loot {
        int id_loot PK
        varchar nombre_item
        enum tipo_item
        decimal drop_rate_pct
        int valor_oro
    }
    logs_anticheat {
        bigint id_log PK
        int id_personaje FK
        float distancia_detectada
        float vel_calculada
        varchar ip_origen
        datetime fecha_evento
    }
```

### 3.4. Especificación de procedimientos y algoritmos clave

| Componente | Entradas (`IN`) | Salidas (`OUT` / Retorno) | Tarea Realizada |
| :--- | :--- | :--- | :--- |
| `sp_crear_jugador` | `p_nickname`, `p_clase` | `p_status` (`SUCCESS` / `ERROR_NICKNAME_DUPLICADO`) | Crea héroe con stats por clase, 2 pociones, 3 misiones, perfil Unity, Cloud Save y Ranking. |
| `sp_mirar_alrededor` | `p_id_jugador` | 2 ResultSets | Devuelve estado del jugador, salidas disponibles y enemigos vivos en la sala. |
| `sp_moverse` | `p_id_jugador`, `p_direccion` | `p_resultado` (`TEXT`) | Valida conexión del grafo y regla Sala 6 (`nivel >= 3` + Item #4) con `FOR UPDATE`. |
| `sp_atacar` | `p_id_jugador`, `p_id_enemigo` | `p_log_combate` (`TEXT`) | Combate ACID (`FOR UPDATE`), crítico x2, drop, subida de nivel, misiones y contraataque. |
| `sp_unity_sincronizar_posicion_cloudsave` | `p_id_personaje`, `pos_x/y/z`, `escena`, 3 `JSON`, `ip` | `p_status` (`SUCCESS` / `BLOCKED_ANTICHEAT_SPEEDHACK`) | Valida velocidad euclidiana (`<= 25 u/s`) y persiste posición + Cloud Save JSON. |
| `sp_unity_generar_loot_enemigo` | `p_id_personaje` | `p_item_obtenido` | Tirada `0.00–100.00` sobre `sistema_loot` y suma de valor en oro. |
| `sp_obtener_estado_completo` | `p_id_jugador` | 4 ResultSets | Refresco unificado de stats, inventario, enemigos de la sala y Top 5 Ranking. |
| `sp_comprar_objeto` | `p_id_jugador`, `p_id_objeto`, `p_precio` | `p_status` (`SUCCESS` / `ERROR_ORO_INSUFICIENTE`) | Compra ACID en el Mercader de la Sala 1 con `ON DUPLICATE KEY UPDATE`. |
| `tg_muerte_jugador` | Fila `OLD`/`NEW` de `jugadores_rpg` | Modificación en vuelo `NEW.*` | Respawn en Sala 1 con 100 % HP/MP y `-20 %` oro evitando Error 1442. |

#### Algoritmos Paso a Paso (Pseudocódigo Estructurado)

**1. Algoritmo `sp_atacar`:**
```text
INICIAR TRANSACCIÓN
BLOQUEAR fila jugador (FOR UPDATE) y fila enemigo (FOR UPDATE)
SI enemigo no existe O enemigo.HP <= 0 O jugador.sala != enemigo.sala ENTONCES
    ROLLBACK; RETORNAR mensaje de error; FIN
tirada <- ALEATORIO_ENTERO(1, 100)
dano <- jugador.fuerza * (SI tirada < jugador.agilidad ENTONCES 2 SINO 1)
enemigo.HP <- enemigo.HP - dano
SI enemigo.HP <= 0 ENTONCES
    Sumar EXP y Oro al jugador; SI EXP >= nivel * 100 ENTONCES subir nivel y stats
    Actualizar tabla_clasificacion (+EXP +Oro)
    SI enemigo tiene item_drop ENTONCES INSERT inventario ON DUPLICATE KEY UPDATE cantidad + 1
    Actualizar progreso en misiones_jugador
    Marcar enemigo.HP = 0
SINO
    Actualizar enemigo.HP
    jugador.HP <- jugador.HP - enemigo.fuerza_ataque
    UPDATE jugadores_rpg (si HP <= 0 dispara tg_muerte_jugador automáticamente)
INSERTAR registro en log_aventura
COMMIT
```

**2. Algoritmo `sp_moverse`:**
```text
INICIAR TRANSACCIÓN
BLOQUEAR fila jugador (FOR UPDATE) -> obtener sala_actual, nivel
sala_destino <- consultar sala_norte/sur/este/oeste_id según p_direccion
SI sala_destino ES NULO ENTONCES ROLLBACK; RETORNAR "Muro bloquea el paso"; FIN
SI sala_destino == 6 O sala_destino.esta_bloqueada == TRUE ENTONCES
    tiene_llave <- COUNT(*) en inventario_jugador WHERE id_objeto = 4 AND cantidad > 0
    SI nivel < 3 O tiene_llave == 0 ENTONCES ROLLBACK; RETORNAR "ACCESO DENEGADO"; LEAVE
UPDATE jugadores_rpg SET sala_actual_id = sala_destino
INSERTAR registro en log_aventura; COMMIT
```

**3. Algoritmo `sp_unity_sincronizar_posicion_cloudsave` (Anti-Cheat):**
```text
INICIAR TRANSACCIÓN
BLOQUEAR fila personajes_unity (FOR UPDATE) -> pos_anterior, escena_anterior, ultima_conexion
SI escena_anterior == p_escena ENTONCES
    distancia <- RAIZ((x2-x1)^2 + (y2-y1)^2 + (z2-z1)^2)
    segundos <- MAX(TIMESTAMPDIFF(SECOND, ultima_conexion, NOW()), 1)
    SI (distancia / segundos) > 25.0 ENTONCES
        INSERTAR alerta en logs_anticheat; COMMIT; RETORNAR 'BLOCKED_ANTICHEAT_SPEEDHACK'
UPDATE personajes_unity SET posicion_x/y/z, escena_actual, ultima_conexion = NOW()
INSERT INTO guardado_nube_json ... ON DUPLICATE KEY UPDATE datos_misiones, arbol_habilidades, atributos_equipados
COMMIT; RETORNAR 'SUCCESS'
```

**4. Algoritmo de IA Enemiga (`EnemyAI2D`):**
```text
EN CADA FixedUpdate (si vivo, sin knockback, sin daño activo y jugador en la misma sala):
    distJug <- Distancia(enemigo, jugador)
    SEGÚN estado:
        Idle: SI distJug <= 6.5 -> estado = Perseguir
        Perseguir:
            SI distJug > 10.5 -> estado = Regresar
            SI distJug <= rangoAtaque Y cooldown listo -> Lanzar Corrutina Telegrafiado (0.35s con icono '!' + embestida)
                SI tras embestida distJug <= rangoAtaque + 0.9 -> RecibirDanoEnemigoAsync(dano)
            SINO -> Mover con Rigidbody2D dentro de los límites de la sala
        Regresar: Mover hacia origen; SI distOrigen <= 0.35 -> estado = Idle
```

---

## 4. La Documentación del Código Fuente

### 4.1. Convenciones de Nomenclatura y Comentarios
- **SQL (`Entregables/Script_BaseDeDatos.sql`):** Prefijos semánticos obligatorios (`sp_` para Stored Procedures, `tg_` para Triggers, `evt_` para Events, `fk_`/`uk_`/`idx_` para restricciones e índices, `p_` para parámetros y `v_` para variables locales) en `snake_case`.
- **C# (`Assets/Scripts/` y `Assets/Editor/`):** `PascalCase` para clases, métodos y propiedades públicas; `_camelCase` para campos privados; cabeceras XML (`/// <summary>`) explicando propósito, invariantes y decisiones técnicas críticas.

### 4.2. Inventario Comentado de Módulos

| Archivo | Responsabilidad Principal | Decisiones Técnicas Documentadas |
| :--- | :--- | :--- |
| `Entregables/Script_BaseDeDatos.sql` | Esquema completo de 13 tablas, datos semilla (8 salas, 7 enemigos, 3 misiones), 8 Stored Procedures ACID, Trigger y Event. | `SET FOREIGN_KEY_CHECKS = 0/1`, `BEFORE UPDATE` en `tg_muerte_jugador` (evita Error 1442), `FOR UPDATE` en combate y reseteo de HP tras batería de pruebas. |
| `Assets/Scripts/DatabaseConfig.cs` | Construcción centralizada de `ConnectionString` para MySQL 8.0+. | `AllowPublicKeyRetrieval = true` y `SslMode = MySqlSslMode.None` para compatibilidad local con `caching_sha2_password` en macOS/Windows. |
| `Assets/Scripts/GameManager2D.cs` | Orquestador asíncrono de Login, combate `OverlapCircleAll`, minimapa 8 salas, modales (Inventario/Misiones/Mercader), Cloud Save y narrativa. | `try/catch/finally` en ataque, `CultureInfo.InvariantCulture` para JSON sin comas decimales y cierre seguro con `await using`. |
| `Assets/Scripts/PlayerController2D.cs` | Movimiento físico 2D (`Rigidbody2D`), Dash con invulnerabilidad y *input buffering* de ataque (`0.18 s`). | Aceleración (`65`) y frenado (`55`) en `FixedUpdate()`, Dash `< 25 u/s` para respetar Anti-Cheat y pausa durante `EstaRecibiendoDano`. |
| `Assets/Scripts/EnemyAI2D.cs` | Máquina de estados IA 2D con límites de sala, telegrafiado de ataque y sincronización de HP. | Corrutina `SecuenciaAtaqueTelegrafiado` (`0.35 s`) para dar ventana de esquiva al jugador. |
| `Assets/Scripts/EnemyAnimator2D.cs` | Reproducción multiframe pixel-art (`Idle_0..3`, `Walk_0..3`, `Attack_0..2`), polvo y partículas de muerte. | Comprueba `damageFeedback.EstaRecibiendoDano` antes de modificar escala o color. |
| `Assets/Scripts/DamageFeedback2D.cs` | Secuencia visual/física de daño compartida entre Héroe y Enemigos. | Destello blanco (`0.06 s`) → rojo (`0.16 s`), squash & stretch, micro-temblor, knockback `AddForce` y vignette roja + Screen Shake en el Héroe. |
| `Assets/Scripts/RoomDoor2D.cs` | Puertas físicas entre salas con barrera sólida y zona de interacción `[E]`. | Separa `BoxCollider2D` sólido (`isTrigger = false`) del trigger (`isTrigger = true`) para impedir salir caminando sin pulsar `E`. |
| `Assets/Scripts/ChestInteractable2D.cs` y `MerchantNPC2D.cs` | Cofres de botín procedural y Mercader Errante en Sala 1. | Integración directa con `sp_unity_generar_loot_enemigo` y `sp_comprar_objeto`. |
| `Assets/Scripts/CameraFollow2D.cs` | Cámara 2D ortográfica con `SmoothDamp`, *look-ahead* y *Screen Shake*. | Desacoplada de la física para seguimiento fluido sin *jitter*. |
| `Assets/Editor/ProceduralSpriteGenerator2D.cs` y `Dungeon2DSceneBuilder.cs` | Generación 100 % procedural de sprites 16-bit multiframe, arquitectura 2.5D de 8 salas y auto-enlazado `SerializedObject`. | Importación estricta `FilterMode.Point`, `mipmapEnabled = false` y `Uncompressed` para nitidez total. |
| `Assets/Editor/MySqlDiagnosticsTool.cs` | Herramienta QA en Unity Editor (`Mazmorra 2D > 2. Verificar Conexión MySQL`). | Valida DLL, conexión, 13 tablas, datos semilla, 8 SPs, Trigger y Event Scheduler. |
