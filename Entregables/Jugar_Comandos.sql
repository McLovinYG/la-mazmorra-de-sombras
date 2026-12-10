-- =============================================================================
-- LA MAZMORRA DE SOMBRAS — Comandos para Jugar en MySQL Workbench
-- =============================================================================
-- Coloca el cursor en cualquier bloque/línea y pulsa Cmd + Enter para ejecutar.
-- =============================================================================

USE mazmorra_sombras_db;

-- -----------------------------------------------------------------------------
-- 1. CREAR UN NUEVO HÉROE (Clases disponibles: GUERRERO, MAGO, PICARO)
-- -----------------------------------------------------------------------------
CALL sp_crear_jugador('MiHeroe', 'PICARO', @status);
SELECT @status AS resultado_creacion;

-- Ver todos los jugadores creados y sus IDs:
SELECT id_jugador, nickname, clase, nivel, puntos_vida, puntos_vida_max, oro, sala_actual_id, estado
FROM jugadores_rpg;

-- -----------------------------------------------------------------------------
-- 2. MIRAR ALREDEDOR (cambia el 1 por tu id_jugador)
-- -----------------------------------------------------------------------------
CALL sp_mirar_alrededor(1);

-- -----------------------------------------------------------------------------
-- 3. MOVERSE ENTRE SALAS (Direcciones: 'NORTE', 'SUR', 'ESTE', 'OESTE')
-- -----------------------------------------------------------------------------
CALL sp_moverse(1, 'NORTE', @res);
SELECT @res AS movimiento;

CALL sp_moverse(1, 'SUR', @res);
SELECT @res AS movimiento;

CALL sp_moverse(1, 'ESTE', @res);
SELECT @res AS movimiento;

CALL sp_moverse(1, 'OESTE', @res);
SELECT @res AS movimiento;

-- -----------------------------------------------------------------------------
-- 4. COMBATE ACID (sp_atacar(id_jugador, id_enemigo, @log))
-- -----------------------------------------------------------------------------
-- Ver enemigos vivos y en qué sala están:
SELECT e.id_enemigo, e.nombre, e.puntos_vida, e.puntos_vida_max, s.nombre AS sala
FROM enemigos e
JOIN mapa_salas s ON e.sala_id = s.id_sala
WHERE e.puntos_vida > 0;

-- Atacar al enemigo (ej: jugador 1 ataca a enemigo 1):
CALL sp_atacar(1, 1, @log);
SELECT @log AS resultado_combate;

-- -----------------------------------------------------------------------------
-- 5. GENERAR LOOT PROCEDURAL (sp_unity_generar_loot_enemigo(id_personaje, @item))
-- -----------------------------------------------------------------------------
CALL sp_unity_generar_loot_enemigo(1, @item);
SELECT @item AS botin_obtenido;

-- -----------------------------------------------------------------------------
-- 6. CONSULTAS RÁPIDAS DEL ESTADO DEL JUEGO
-- -----------------------------------------------------------------------------
-- Inventario del jugador 1:
SELECT c.nombre, c.tipo, c.efecto_valor, i.cantidad, i.equipado
FROM inventario_jugador i
JOIN catalogo_objetos c ON i.id_objeto = c.id_objeto
WHERE i.id_jugador = 1;

-- Misiones activas y progreso:
SELECT m.titulo, mj.progreso_actual, m.cantidad_requerida, mj.completada, mj.entregada
FROM misiones_jugador mj
JOIN misiones m ON mj.id_mision = m.id_mision
WHERE mj.id_jugador = 1;

-- Historial reciente de la aventura:
SELECT tipo_evento, mensaje, fecha_evento
FROM log_aventura
WHERE id_jugador = 1
ORDER BY id_log DESC
LIMIT 15;

-- Clasificación global y registros Anti-Cheat:
SELECT * FROM tabla_clasificacion ORDER BY puntuacion_maxima DESC;
SELECT * FROM logs_anticheat ORDER BY id_log DESC LIMIT 10;
