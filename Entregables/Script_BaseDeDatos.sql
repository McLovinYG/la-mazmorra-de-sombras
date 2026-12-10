-- ============================================================================
-- PROYECTO INTEGRADOR: "LA MAZMORRA DE SOMBRAS"
-- Autor: Yohaan Chavez Astochado | 1º DAM (CCC Madrid, Curso 2026-2027)
-- Arquitectura: Motor RPG Autoritativo en MySQL 8.0+ (InnoDB, utf8mb4_unicode_ci)
--               integrado con cliente 2D Top-Down en Unity Engine (C#).
-- Decisiones técnicas clave:
--   1. SET FOREIGN_KEY_CHECKS = 0/1 durante DDL para despliegue idempotente.
--   2. Bloqueo pesimista SELECT ... FOR UPDATE + START TRANSACTION / ROLLBACK
--      en operaciones críticas (combate, movimiento, compras, Cloud Save).
--   3. Trigger tg_muerte_jugador como BEFORE UPDATE modificando NEW.* para
--      evitar el Error 1442 (Mutating Table) de MySQL.
--   4. Event Scheduler evt_regeneracion_pasiva cada 30s para zonas seguras.
-- ============================================================================

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 0;

DROP DATABASE IF EXISTS mazmorra_sombras_db;
CREATE DATABASE mazmorra_sombras_db
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;

USE mazmorra_sombras_db;

-- ============================================================================
-- 1. ESQUEMA RELACIONAL (13 TABLAS)
-- ============================================================================

-- 1. catalogo_objetos
CREATE TABLE catalogo_objetos (
    id_objeto INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(100) NOT NULL,
    tipo ENUM('ARMA', 'ARMADURA', 'POCION', 'LLAVE') NOT NULL,
    efecto_valor INT NOT NULL DEFAULT 0,
    descripcion TEXT NOT NULL,
    INDEX idx_catalogo_tipo (tipo)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 2. mapa_salas
CREATE TABLE mapa_salas (
    id_sala INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(100) NOT NULL,
    descripcion TEXT NOT NULL,
    sala_norte_id INT NULL,
    sala_sur_id INT NULL,
    sala_este_id INT NULL,
    sala_oeste_id INT NULL,
    es_zona_segura BOOLEAN NOT NULL DEFAULT FALSE,
    esta_bloqueada BOOLEAN NOT NULL DEFAULT FALSE,
    clave_requerida_id INT NULL,
    CONSTRAINT fk_sala_norte FOREIGN KEY (sala_norte_id) REFERENCES mapa_salas(id_sala) ON DELETE SET NULL,
    CONSTRAINT fk_sala_sur FOREIGN KEY (sala_sur_id) REFERENCES mapa_salas(id_sala) ON DELETE SET NULL,
    CONSTRAINT fk_sala_este FOREIGN KEY (sala_este_id) REFERENCES mapa_salas(id_sala) ON DELETE SET NULL,
    CONSTRAINT fk_sala_oeste FOREIGN KEY (sala_oeste_id) REFERENCES mapa_salas(id_sala) ON DELETE SET NULL,
    CONSTRAINT fk_sala_clave FOREIGN KEY (clave_requerida_id) REFERENCES catalogo_objetos(id_objeto) ON DELETE SET NULL,
    INDEX idx_mapa_zona_segura (es_zona_segura)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 3. jugadores_rpg
CREATE TABLE jugadores_rpg (
    id_jugador INT AUTO_INCREMENT PRIMARY KEY,
    nickname VARCHAR(50) NOT NULL UNIQUE,
    clase ENUM('GUERRERO', 'MAGO', 'PICARO') NOT NULL DEFAULT 'GUERRERO',
    sala_actual_id INT NOT NULL DEFAULT 1,
    nivel INT NOT NULL DEFAULT 1,
    puntos_vida INT NOT NULL DEFAULT 100,
    puntos_vida_max INT NOT NULL DEFAULT 100,
    puntos_mana INT NOT NULL DEFAULT 30,
    puntos_mana_max INT NOT NULL DEFAULT 30,
    fuerza INT NOT NULL DEFAULT 15,
    inteligencia INT NOT NULL DEFAULT 10,
    agilidad INT NOT NULL DEFAULT 10,
    oro INT NOT NULL DEFAULT 50,
    experiencia INT NOT NULL DEFAULT 0,
    estado ENUM('VIVO', 'MUERTO', 'COMBATE') NOT NULL DEFAULT 'VIVO',
    fecha_creacion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_jugador_sala FOREIGN KEY (sala_actual_id) REFERENCES mapa_salas(id_sala),
    INDEX idx_jugador_sala (sala_actual_id),
    INDEX idx_jugador_estado (estado)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 4. inventario_jugador
CREATE TABLE inventario_jugador (
    id_inventario INT AUTO_INCREMENT PRIMARY KEY,
    id_jugador INT NOT NULL,
    id_objeto INT NOT NULL,
    cantidad INT NOT NULL DEFAULT 1,
    equipado BOOLEAN NOT NULL DEFAULT FALSE,
    CONSTRAINT fk_inv_jugador FOREIGN KEY (id_jugador) REFERENCES jugadores_rpg(id_jugador) ON DELETE CASCADE,
    CONSTRAINT fk_inv_objeto FOREIGN KEY (id_objeto) REFERENCES catalogo_objetos(id_objeto) ON DELETE RESTRICT,
    UNIQUE KEY uk_jugador_objeto (id_jugador, id_objeto)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 5. enemigos
CREATE TABLE enemigos (
    id_enemigo INT AUTO_INCREMENT PRIMARY KEY,
    nombre VARCHAR(100) NOT NULL,
    sala_id INT NOT NULL,
    puntos_vida INT NOT NULL,
    puntos_vida_max INT NOT NULL,
    fuerza_ataque INT NOT NULL,
    exp_recompensa INT NOT NULL DEFAULT 30,
    oro_recompensa INT NOT NULL DEFAULT 20,
    id_item_drop INT NULL,
    CONSTRAINT fk_enemigo_sala FOREIGN KEY (sala_id) REFERENCES mapa_salas(id_sala) ON DELETE CASCADE,
    CONSTRAINT fk_enemigo_drop FOREIGN KEY (id_item_drop) REFERENCES catalogo_objetos(id_objeto) ON DELETE SET NULL,
    INDEX idx_enemigo_sala (sala_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 6. misiones
CREATE TABLE misiones (
    id_mision INT AUTO_INCREMENT PRIMARY KEY,
    titulo VARCHAR(120) NOT NULL,
    descripcion TEXT NOT NULL,
    objetivo_enemigo_nombre VARCHAR(100) NOT NULL,
    cantidad_requerida INT NOT NULL DEFAULT 1,
    recompensa_exp INT NOT NULL DEFAULT 50,
    recompensa_oro INT NOT NULL DEFAULT 50,
    recompensa_item_id INT NULL,
    CONSTRAINT fk_mision_item FOREIGN KEY (recompensa_item_id) REFERENCES catalogo_objetos(id_objeto) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 7. misiones_jugador
CREATE TABLE misiones_jugador (
    id_jugador INT NOT NULL,
    id_mision INT NOT NULL,
    progreso_actual INT NOT NULL DEFAULT 0,
    completada BOOLEAN NOT NULL DEFAULT FALSE,
    entregada BOOLEAN NOT NULL DEFAULT FALSE,
    PRIMARY KEY (id_jugador, id_mision),
    CONSTRAINT fk_mj_jugador FOREIGN KEY (id_jugador) REFERENCES jugadores_rpg(id_jugador) ON DELETE CASCADE,
    CONSTRAINT fk_mj_mision FOREIGN KEY (id_mision) REFERENCES misiones(id_mision) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 8. log_aventura
CREATE TABLE log_aventura (
    id_log BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_jugador INT NOT NULL,
    tipo_evento VARCHAR(50) NOT NULL,
    mensaje TEXT NOT NULL,
    fecha_evento TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_log_jugador FOREIGN KEY (id_jugador) REFERENCES jugadores_rpg(id_jugador) ON DELETE CASCADE,
    INDEX idx_log_jugador_fecha (id_jugador, fecha_evento)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 9. personajes_unity
CREATE TABLE personajes_unity (
    id_personaje INT AUTO_INCREMENT PRIMARY KEY,
    id_jugador INT NOT NULL,
    nombre_personaje VARCHAR(80) NOT NULL,
    nivel INT NOT NULL DEFAULT 1,
    posicion_x FLOAT NOT NULL DEFAULT 0.0,
    posicion_y FLOAT NOT NULL DEFAULT 0.0,
    posicion_z FLOAT NOT NULL DEFAULT 0.0,
    escena_actual VARCHAR(100) NOT NULL DEFAULT 'MazmorraSombras',
    ultima_conexion DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT fk_unity_jugador FOREIGN KEY (id_jugador) REFERENCES jugadores_rpg(id_jugador) ON DELETE CASCADE,
    INDEX idx_unity_jugador (id_jugador)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 10. guardado_nube_json
CREATE TABLE guardado_nube_json (
    id_personaje INT PRIMARY KEY,
    datos_misiones JSON NOT NULL,
    arbol_habilidades JSON NOT NULL,
    atributos_equipados JSON NOT NULL,
    CONSTRAINT fk_cloud_personaje FOREIGN KEY (id_personaje) REFERENCES personajes_unity(id_personaje) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 11. tabla_clasificacion
CREATE TABLE tabla_clasificacion (
    id_registro INT AUTO_INCREMENT PRIMARY KEY,
    id_personaje INT NOT NULL,
    puntuacion_maxima INT NOT NULL DEFAULT 0,
    tiempo_record_segundos INT NOT NULL DEFAULT 0,
    fecha_alcanzado DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_rank_personaje FOREIGN KEY (id_personaje) REFERENCES personajes_unity(id_personaje) ON DELETE CASCADE,
    INDEX idx_leaderboard_score (puntuacion_maxima DESC, tiempo_record_segundos ASC)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 12. sistema_loot
CREATE TABLE sistema_loot (
    id_loot INT AUTO_INCREMENT PRIMARY KEY,
    nombre_item VARCHAR(100) NOT NULL,
    tipo_item ENUM('ARMA', 'ARMADURA', 'MONEDA', 'POCION') NOT NULL,
    drop_rate_pct DECIMAL(5,2) NOT NULL,
    valor_oro INT NOT NULL DEFAULT 0,
    CONSTRAINT chk_drop_rate CHECK (drop_rate_pct >= 0.01 AND drop_rate_pct <= 100.00),
    INDEX idx_loot_drop_rate (drop_rate_pct)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 13. logs_anticheat
CREATE TABLE logs_anticheat (
    id_log BIGINT AUTO_INCREMENT PRIMARY KEY,
    id_personaje INT NOT NULL,
    distancia_detectada FLOAT NOT NULL,
    vel_calculada FLOAT NOT NULL,
    ip_origen VARCHAR(45) NOT NULL,
    fecha_evento DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT fk_anticheat_personaje FOREIGN KEY (id_personaje) REFERENCES personajes_unity(id_personaje) ON DELETE CASCADE,
    INDEX idx_anticheat_personaje_fecha (id_personaje, fecha_evento)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

SET FOREIGN_KEY_CHECKS = 1;

-- ============================================================================
-- 2. DATOS SEMILLA (DML)
-- ============================================================================

INSERT INTO catalogo_objetos (id_objeto, nombre, tipo, efecto_valor, descripcion) VALUES
(1, 'Poción de Salud Menor', 'POCION', 30, 'Restaura 30 puntos de vida.'),
(2, 'Espada de Acero Sombrío', 'ARMA', 12, 'Aumenta el poder de ataque físico.'),
(3, 'Escudo de Hierro Rúnico', 'ARMADURA', 15, 'Reduce el impacto de los golpes enemigos.'),
(4, 'Llave Real de Oro', 'LLAVE', 0, 'Llave legendaria que abre la Tesorería Real (Sala 6).'),
(5, 'Elixir de Maná Arcano', 'POCION', 40, 'Restaura 40 puntos de maná.'),
(6, 'Daga de la Penumbra', 'ARMA', 15, 'Hoja ligera con gran precisión crítica.');

-- 8 Salas Interconectadas (Mapa 2D Top-Down Expandido)
INSERT INTO mapa_salas (id_sala, nombre, descripcion, es_zona_segura, esta_bloqueada, clave_requerida_id) VALUES
(1, 'Vestíbulo de la Antorcha', 'Antorchas eternas iluminan una alfombra carmesí, el Altar de Curación y el puesto del Mercader Errante. Aquí recuperas +5 HP/MP cada 30s.', TRUE, FALSE, NULL),
(2, 'Corredor de los Susurros', 'Un pasillo húmedo de piedra gris bordeado por rejas oxidadas. Dos Esqueletos Vigilantes patrullan entre la penumbra.', FALSE, FALSE, NULL),
(3, 'Armería Olvidada', 'El olor a hierro y ceniza llena la sala. Un Orco Guardián protege un cofre de equipo junto a viejos yunques y bastidores.', FALSE, FALSE, NULL),
(4, 'Cámara de Alquimia', 'Mesas de piedra cubiertas de frascos luminosos desprenden vapores arcanos mientras un Espectro Sombrío flota en el aire.', FALSE, FALSE, NULL),
(5, 'Antecámara Real', 'Estatuas oscuras flanquean una alfombra púrpura hacia la gran puerta dorada sellada, custodiada por el Caballero Maldito.', FALSE, FALSE, NULL),
(6, 'Tesorería Real', 'Mármol negro con vetas de oro pulido refleja un brillo eterno sobre montañas de monedas y el legendario Cofre del Tesoro Real.', TRUE, TRUE, 4),
(7, 'Catacumbas del Este', 'Criptas profundas conectadas desde la Armería donde acechan no-muertos adicionales ideales para entrenar y conseguir oro.', FALSE, FALSE, NULL),
(8, 'Santuario Oculto', 'Una cámara secreta tras la Alquimia repleta de reliquias antiguas y cofres de botín procedural.', TRUE, FALSE, NULL);

-- Conexiones del grafo (8 salas):
-- Sala 1: Norte -> 2
-- Sala 2: Sur -> 1, Este -> 3, Oeste -> 4
-- Sala 3: Oeste -> 2, Este -> 7
-- Sala 4: Este -> 2, Norte -> 5, Oeste -> 8
-- Sala 5: Sur -> 4, Norte -> 6
-- Sala 6: Sur -> 5
-- Sala 7: Oeste -> 3
-- Sala 8: Este -> 4
UPDATE mapa_salas SET sala_norte_id = 2 WHERE id_sala = 1;
UPDATE mapa_salas SET sala_sur_id = 1, sala_este_id = 3, sala_oeste_id = 4 WHERE id_sala = 2;
UPDATE mapa_salas SET sala_oeste_id = 2, sala_este_id = 7 WHERE id_sala = 3;
UPDATE mapa_salas SET sala_este_id = 2, sala_norte_id = 5, sala_oeste_id = 8 WHERE id_sala = 4;
UPDATE mapa_salas SET sala_sur_id = 4, sala_norte_id = 6 WHERE id_sala = 5;
UPDATE mapa_salas SET sala_sur_id = 5 WHERE id_sala = 6;
UPDATE mapa_salas SET sala_oeste_id = 3 WHERE id_sala = 7;
UPDATE mapa_salas SET sala_este_id = 4 WHERE id_sala = 8;

-- Enemigos (7 enemigos distribuidos en Salas 2, 3, 4, 5 y 7)
INSERT INTO enemigos (id_enemigo, nombre, sala_id, puntos_vida, puntos_vida_max, fuerza_ataque, exp_recompensa, oro_recompensa, id_item_drop) VALUES
(1, 'Esqueleto Vigilante', 2, 45, 45, 9, 45, 25, 1),
(2, 'Orco Guardián', 3, 85, 85, 14, 90, 50, 2),
(3, 'Espectro Sombrío', 4, 70, 70, 15, 85, 45, 5),
(4, 'Caballero Maldito', 5, 120, 120, 18, 180, 110, 4),
(5, 'Esqueleto Centinela', 2, 40, 40, 8, 40, 20, 1),
(6, 'Esqueleto de Catacumba', 7, 60, 60, 11, 75, 40, 3),
(7, 'Bruto de las Sombras', 7, 90, 90, 14, 110, 65, 6);

-- Misiones iniciales (3 misiones: principales + secundaria)
INSERT INTO misiones (titulo, descripcion, objetivo_enemigo_nombre, cantidad_requerida, recompensa_exp, recompensa_oro, recompensa_item_id) VALUES
('Centinela de Hueso', 'Derrota al Esqueleto Vigilante en el Corredor de los Susurros.', 'Esqueleto Vigilante', 1, 60, 40, 1),
('La Llave del Reino', 'Vence al Caballero Maldito en la Antecámara Real para reclamar la Llave Real de Oro.', 'Caballero Maldito', 1, 200, 150, 4),
('Purga de las Catacumbas', 'Derrota al Bruto de las Sombras en las Catacumbas del Este (Sala 7).', 'Bruto de las Sombras', 1, 140, 100, 6);

-- Sistema de Loot Procedural
INSERT INTO sistema_loot (nombre_item, tipo_item, drop_rate_pct, valor_oro) VALUES
('Espada Legendaria de Sombras', 'ARMA', 5.00, 500),
('Armadura de Placas Dracónicas', 'ARMADURA', 15.00, 300),
('Poción de Salud Magna', 'POCION', 45.00, 75),
('Bolsa de Monedas Antiguas', 'MONEDA', 100.00, 50);

-- ============================================================================
-- 3. TRIGGER: tg_muerte_jugador (BEFORE UPDATE para evitar Error 1442)
-- ============================================================================
DELIMITER //

CREATE TRIGGER tg_muerte_jugador
BEFORE UPDATE ON jugadores_rpg
FOR EACH ROW
BEGIN
    DECLARE v_oro_perdido INT DEFAULT 0;

    IF NEW.puntos_vida <= 0 AND OLD.puntos_vida > 0 THEN
        SET v_oro_perdido = NEW.oro - FLOOR(NEW.oro * 0.80);

        SET NEW.sala_actual_id = 1;
        SET NEW.puntos_vida = NEW.puntos_vida_max;
        SET NEW.puntos_mana = NEW.puntos_mana_max;
        SET NEW.oro = FLOOR(NEW.oro * 0.80);
        SET NEW.estado = 'VIVO';

        INSERT INTO log_aventura (id_jugador, tipo_evento, mensaje)
        VALUES (
            NEW.id_jugador,
            'MUERTE_RESPAWN',
            CONCAT(
                'El héroe ', NEW.nickname,
                ' cayó en combate. Respawn automático en Vestíbulo de la Antorcha (Sala 1) con 100% HP. Penalización: -',
                v_oro_perdido, ' oro (20%).'
            )
        );
    END IF;
END //

DELIMITER ;

-- ============================================================================
-- 4. STORED PROCEDURES (TRANSACCIONES ACID)
-- ============================================================================
DELIMITER //

-- 1. sp_crear_jugador
CREATE PROCEDURE sp_crear_jugador(
    IN p_nickname VARCHAR(50),
    IN p_clase VARCHAR(20),
    OUT p_status VARCHAR(100)
)
sp_main: BEGIN
    DECLARE v_existe INT DEFAULT 0;
    DECLARE v_clase_final VARCHAR(20);
    DECLARE v_hp INT DEFAULT 100;
    DECLARE v_mp INT DEFAULT 30;
    DECLARE v_fuerza INT DEFAULT 15;
    DECLARE v_int INT DEFAULT 10;
    DECLARE v_agi INT DEFAULT 10;
    DECLARE v_id_jugador INT;
    DECLARE v_id_personaje INT;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        SET p_status = 'ERROR_SQL_CREAR_JUGADOR';
    END;

    START TRANSACTION;

    SELECT COUNT(*) INTO v_existe
    FROM jugadores_rpg
    WHERE nickname = p_nickname;

    IF v_existe > 0 THEN
        ROLLBACK;
        SET p_status = 'ERROR_NICKNAME_DUPLICADO';
        LEAVE sp_main;
    END IF;

    CASE UPPER(TRIM(COALESCE(p_clase, '')))
        WHEN 'GUERRERO' THEN
            SET v_clase_final = 'GUERRERO';
            SET v_hp = 120; SET v_mp = 30; SET v_fuerza = 20; SET v_int = 10; SET v_agi = 10;
        WHEN 'MAGO' THEN
            SET v_clase_final = 'MAGO';
            SET v_hp = 80; SET v_mp = 100; SET v_fuerza = 8; SET v_int = 25; SET v_agi = 12;
        WHEN 'PICARO' THEN
            SET v_clase_final = 'PICARO';
            SET v_hp = 95; SET v_mp = 50; SET v_fuerza = 14; SET v_int = 12; SET v_agi = 25;
        ELSE
            SET v_clase_final = 'GUERRERO';
            SET v_hp = 100; SET v_mp = 30; SET v_fuerza = 15; SET v_int = 10; SET v_agi = 10;
    END CASE;

    INSERT INTO jugadores_rpg (
        nickname, clase, sala_actual_id, nivel,
        puntos_vida, puntos_vida_max, puntos_mana, puntos_mana_max,
        fuerza, inteligencia, agilidad, oro, experiencia, estado
    ) VALUES (
        p_nickname, v_clase_final, 1, 1,
        v_hp, v_hp, v_mp, v_mp,
        v_fuerza, v_int, v_agi, 50, 0, 'VIVO'
    );

    SET v_id_jugador = LAST_INSERT_ID();

    -- Misiones iniciales
    INSERT INTO misiones_jugador (id_jugador, id_mision, progreso_actual, completada, entregada)
    SELECT v_id_jugador, id_mision, 0, FALSE, FALSE FROM misiones;

    -- Poción inicial en inventario
    INSERT INTO inventario_jugador (id_jugador, id_objeto, cantidad, equipado)
    VALUES (v_id_jugador, 1, 2, FALSE);

    -- Perfil vinculado en personajes_unity
    INSERT INTO personajes_unity (id_jugador, nombre_personaje, nivel, posicion_x, posicion_y, posicion_z, escena_actual)
    VALUES (v_id_jugador, p_nickname, 1, 0.0, 1.0, 0.0, 'MazmorraSombras');

    SET v_id_personaje = LAST_INSERT_ID();

    -- Registro inicial en guardado_nube_json
    INSERT INTO guardado_nube_json (id_personaje, datos_misiones, arbol_habilidades, atributos_equipados)
    VALUES (
        v_id_personaje,
        JSON_OBJECT('activas', JSON_ARRAY('Centinela de Hueso', 'La Llave del Reino')),
        JSON_ARRAY('Ataque_Basico'),
        JSON_OBJECT('clase', v_clase_final, 'sala', 1)
    );

    -- Registro base en Leaderboard
    INSERT INTO tabla_clasificacion (id_personaje, puntuacion_maxima, tiempo_record_segundos)
    VALUES (v_id_personaje, 0, 0);

    INSERT INTO log_aventura (id_jugador, tipo_evento, mensaje)
    VALUES (v_id_jugador, 'CREACION', CONCAT('Nace el héroe ', p_nickname, ' (', v_clase_final, ') en el Vestíbulo de la Antorcha.'));

    COMMIT;
    SET p_status = 'SUCCESS';
END //

-- 2. sp_mirar_alrededor
CREATE PROCEDURE sp_mirar_alrededor(
    IN p_id_jugador INT
)
BEGIN
    DECLARE v_sala_id INT;

    SELECT sala_actual_id INTO v_sala_id
    FROM jugadores_rpg
    WHERE id_jugador = p_id_jugador;

    SELECT
        j.id_jugador, j.nickname, j.clase, j.nivel,
        j.puntos_vida, j.puntos_vida_max, j.puntos_mana, j.puntos_mana_max,
        j.oro, j.experiencia, j.estado,
        s.id_sala, s.nombre AS sala_nombre, s.descripcion AS sala_descripcion, s.es_zona_segura,
        CASE WHEN s.sala_norte_id IS NOT NULL THEN 'NORTE' ELSE NULL END AS salida_norte,
        CASE WHEN s.sala_sur_id   IS NOT NULL THEN 'SUR'   ELSE NULL END AS salida_sur,
        CASE WHEN s.sala_este_id  IS NOT NULL THEN 'ESTE'  ELSE NULL END AS salida_este,
        CASE WHEN s.sala_oeste_id IS NOT NULL THEN 'OESTE' ELSE NULL END AS salida_oeste
    FROM jugadores_rpg j
    INNER JOIN mapa_salas s ON j.sala_actual_id = s.id_sala
    WHERE j.id_jugador = p_id_jugador;

    SELECT id_enemigo, nombre, puntos_vida, puntos_vida_max, fuerza_ataque, exp_recompensa, oro_recompensa
    FROM enemigos
    WHERE sala_id = v_sala_id AND puntos_vida > 0;
END //

-- 3. sp_moverse
CREATE PROCEDURE sp_moverse(
    IN p_id_jugador INT,
    IN p_direccion VARCHAR(10),
    OUT p_resultado TEXT
)
sp_main: BEGIN
    DECLARE v_sala_actual INT;
    DECLARE v_nivel INT;
    DECLARE v_sala_destino INT DEFAULT NULL;
    DECLARE v_nombre_destino VARCHAR(100);
    DECLARE v_desc_destino TEXT;
    DECLARE v_bloqueada BOOLEAN DEFAULT FALSE;
    DECLARE v_clave_req INT DEFAULT NULL;
    DECLARE v_tiene_llave INT DEFAULT 0;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        SET p_resultado = 'ERROR: Fallo SQL al mover al jugador.';
    END;

    START TRANSACTION;

    SELECT sala_actual_id, nivel
    INTO v_sala_actual, v_nivel
    FROM jugadores_rpg
    WHERE id_jugador = p_id_jugador
    FOR UPDATE;

    IF v_sala_actual IS NULL THEN
        ROLLBACK;
        SET p_resultado = 'ERROR: Jugador no encontrado.';
        LEAVE sp_main;
    END IF;

    CASE UPPER(TRIM(p_direccion))
        WHEN 'NORTE' THEN SELECT sala_norte_id INTO v_sala_destino FROM mapa_salas WHERE id_sala = v_sala_actual;
        WHEN 'SUR'   THEN SELECT sala_sur_id   INTO v_sala_destino FROM mapa_salas WHERE id_sala = v_sala_actual;
        WHEN 'ESTE'  THEN SELECT sala_este_id  INTO v_sala_destino FROM mapa_salas WHERE id_sala = v_sala_actual;
        WHEN 'OESTE' THEN SELECT sala_oeste_id INTO v_sala_destino FROM mapa_salas WHERE id_sala = v_sala_actual;
        ELSE
            ROLLBACK;
            SET p_resultado = 'Dirección inválida. Usa NORTE, SUR, ESTE u OESTE.';
            LEAVE sp_main;
    END CASE;

    IF v_sala_destino IS NULL THEN
        ROLLBACK;
        SET p_resultado = CONCAT('Un muro de piedra bloquea el paso hacia el ', UPPER(p_direccion), '.');
        LEAVE sp_main;
    END IF;

    SELECT nombre, descripcion, esta_bloqueada, clave_requerida_id
    INTO v_nombre_destino, v_desc_destino, v_bloqueada, v_clave_req
    FROM mapa_salas
    WHERE id_sala = v_sala_destino;

    IF v_sala_destino = 6 OR v_bloqueada = TRUE THEN
        SET v_clave_req = COALESCE(v_clave_req, 4);

        SELECT COUNT(*) INTO v_tiene_llave
        FROM inventario_jugador
        WHERE id_jugador = p_id_jugador
          AND id_objeto = v_clave_req
          AND cantidad > 0;

        IF v_nivel < 3 OR v_tiene_llave = 0 THEN
            ROLLBACK;
            SET p_resultado = CONCAT(
                'ACCESO DENEGADO a "', v_nombre_destino,
                '". Requiere Nivel >= 3 (actual: ', v_nivel,
                ') y la Llave Real de Oro (Item #', v_clave_req, ').'
            );
            LEAVE sp_main;
        END IF;
    END IF;

    UPDATE jugadores_rpg
    SET sala_actual_id = v_sala_destino
    WHERE id_jugador = p_id_jugador;

    INSERT INTO log_aventura (id_jugador, tipo_evento, mensaje)
    VALUES (p_id_jugador, 'MOVIMIENTO', CONCAT('Avanzó hacia el ', UPPER(p_direccion), ' hasta ', v_nombre_destino, '.'));

    COMMIT;
    SET p_resultado = CONCAT('Entraste en [', v_nombre_destino, ']: ', v_desc_destino);
END //

-- 4. sp_atacar
CREATE PROCEDURE sp_atacar(
    IN p_id_jugador INT,
    IN p_id_enemigo INT,
    OUT p_log_combate TEXT
)
sp_main: BEGIN
    DECLARE v_j_sala INT;
    DECLARE v_j_hp INT;
    DECLARE v_j_fuerza INT;
    DECLARE v_j_agi INT;
    DECLARE v_j_exp INT;
    DECLARE v_j_nivel INT;

    DECLARE v_e_nombre VARCHAR(100);
    DECLARE v_e_sala INT;
    DECLARE v_e_hp INT;
    DECLARE v_e_ataque INT;
    DECLARE v_e_exp INT;
    DECLARE v_e_oro INT;
    DECLARE v_e_drop INT;

    DECLARE v_tirada INT;
    DECLARE v_dano INT;
    DECLARE v_critico BOOLEAN DEFAULT FALSE;
    DECLARE v_nuevo_e_hp INT;
    DECLARE v_nuevo_j_hp INT;
    DECLARE v_subio_nivel BOOLEAN DEFAULT FALSE;
    DECLARE v_drop_nombre VARCHAR(100) DEFAULT NULL;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        SET p_log_combate = 'ERROR: Fallo transaccional en combate (ROLLBACK ejecutado).';
    END;

    START TRANSACTION;

    SELECT sala_actual_id, puntos_vida, fuerza, agilidad, experiencia, nivel
    INTO v_j_sala, v_j_hp, v_j_fuerza, v_j_agi, v_j_exp, v_j_nivel
    FROM jugadores_rpg
    WHERE id_jugador = p_id_jugador
    FOR UPDATE;

    IF v_j_sala IS NULL THEN
        ROLLBACK;
        SET p_log_combate = 'ERROR: Jugador no encontrado.';
        LEAVE sp_main;
    END IF;

    SELECT nombre, sala_id, puntos_vida, fuerza_ataque, exp_recompensa, oro_recompensa, id_item_drop
    INTO v_e_nombre, v_e_sala, v_e_hp, v_e_ataque, v_e_exp, v_e_oro, v_e_drop
    FROM enemigos
    WHERE id_enemigo = p_id_enemigo
    FOR UPDATE;

    IF v_e_nombre IS NULL OR v_e_hp <= 0 THEN
        ROLLBACK;
        SET p_log_combate = 'El enemigo ya fue derrotado o no existe.';
        LEAVE sp_main;
    END IF;

    IF v_j_sala <> v_e_sala THEN
        ROLLBACK;
        SET p_log_combate = CONCAT(v_e_nombre, ' no está en tu sala actual.');
        LEAVE sp_main;
    END IF;

    SET v_tirada = FLOOR(1 + RAND() * 100);
    SET v_dano = v_j_fuerza;

    IF v_tirada < v_j_agi THEN
        SET v_dano = v_dano * 2;
        SET v_critico = TRUE;
    END IF;

    SET v_nuevo_e_hp = v_e_hp - v_dano;

    IF v_nuevo_e_hp <= 0 THEN
        SET v_j_exp = v_j_exp + v_e_exp;

        IF v_j_exp >= (v_j_nivel * 100) THEN
            SET v_j_nivel = v_j_nivel + 1;
            SET v_subio_nivel = TRUE;
            UPDATE jugadores_rpg
            SET experiencia = v_j_exp,
                oro = oro + v_e_oro,
                nivel = v_j_nivel,
                puntos_vida_max = puntos_vida_max + 20,
                puntos_vida = puntos_vida_max + 20,
                fuerza = fuerza + 5,
                estado = 'VIVO'
            WHERE id_jugador = p_id_jugador;
        ELSE
            UPDATE jugadores_rpg
            SET experiencia = v_j_exp,
                oro = oro + v_e_oro,
                estado = 'VIVO'
            WHERE id_jugador = p_id_jugador;
        END IF;

        UPDATE personajes_unity
        SET nivel = v_j_nivel
        WHERE id_jugador = p_id_jugador;

        -- Actualizar puntuación en Leaderboard
        UPDATE tabla_clasificacion tc
        INNER JOIN personajes_unity pu ON tc.id_personaje = pu.id_personaje
        SET tc.puntuacion_maxima = tc.puntuacion_maxima + v_e_exp + v_e_oro,
            tc.fecha_alcanzado = CURRENT_TIMESTAMP
        WHERE pu.id_jugador = p_id_jugador;

        IF v_e_drop IS NOT NULL THEN
            INSERT INTO inventario_jugador (id_jugador, id_objeto, cantidad, equipado)
            VALUES (p_id_jugador, v_e_drop, 1, FALSE)
            ON DUPLICATE KEY UPDATE cantidad = cantidad + 1;

            SELECT nombre INTO v_drop_nombre FROM catalogo_objetos WHERE id_objeto = v_e_drop;
        END IF;

        UPDATE misiones_jugador mj
        INNER JOIN misiones m ON mj.id_mision = m.id_mision
        SET mj.progreso_actual = mj.progreso_actual + 1,
            mj.completada = IF(mj.progreso_actual + 1 >= m.cantidad_requerida, TRUE, mj.completada)
        WHERE mj.id_jugador = p_id_jugador
          AND mj.completada = FALSE
          AND m.objetivo_enemigo_nombre = v_e_nombre;

        UPDATE enemigos SET puntos_vida = 0 WHERE id_enemigo = p_id_enemigo;

        SET p_log_combate = CONCAT(
            IF(v_critico, '¡GOLPE CRÍTICO! ', ''),
            'Infligiste ', v_dano, ' de daño y derrotaste a ', v_e_nombre, '. ',
            '+', v_e_exp, ' EXP, +', v_e_oro, ' Oro',
            IF(v_drop_nombre IS NOT NULL, CONCAT(', Botín: ', v_drop_nombre), ''),
            IF(v_subio_nivel, CONCAT('. ¡SUBISTE A NIVEL ', v_j_nivel, '!'), '.')
        );
    ELSE
        UPDATE enemigos SET puntos_vida = v_nuevo_e_hp WHERE id_enemigo = p_id_enemigo;

        SET v_nuevo_j_hp = v_j_hp - v_e_ataque;

        UPDATE jugadores_rpg
        SET puntos_vida = v_nuevo_j_hp,
            estado = IF(v_nuevo_j_hp > 0, 'COMBATE', 'MUERTO')
        WHERE id_jugador = p_id_jugador;

        SET p_log_combate = CONCAT(
            IF(v_critico, '¡GOLPE CRÍTICO! ', ''),
            'Atacaste a ', v_e_nombre, ' (-', v_dano, ' HP; restante: ', v_nuevo_e_hp, '). ',
            v_e_nombre, ' contraataca (-', v_e_ataque, ' HP).',
            IF(v_nuevo_j_hp <= 0, ' ¡HAS CAÍDO! Respawn en Sala 1 (-20% oro).', CONCAT(' Tu HP: ', v_nuevo_j_hp, '.'))
        );
    END IF;

    INSERT INTO log_aventura (id_jugador, tipo_evento, mensaje)
    VALUES (p_id_jugador, 'COMBATE', p_log_combate);

    COMMIT;
END //

-- 5. sp_unity_sincronizar_posicion_cloudsave
CREATE PROCEDURE sp_unity_sincronizar_posicion_cloudsave(
    IN p_id_personaje INT,
    IN p_pos_x FLOAT,
    IN p_pos_y FLOAT,
    IN p_pos_z FLOAT,
    IN p_escena VARCHAR(100),
    IN p_misiones JSON,
    IN p_habilidades JSON,
    IN p_atributos JSON,
    IN p_ip VARCHAR(45),
    OUT p_status VARCHAR(50)
)
sp_main: BEGIN
    DECLARE v_old_x FLOAT;
    DECLARE v_old_y FLOAT;
    DECLARE v_old_z FLOAT;
    DECLARE v_old_escena VARCHAR(100);
    DECLARE v_ultima DATETIME;
    DECLARE v_segundos DOUBLE;
    DECLARE v_dist DOUBLE;
    DECLARE v_vel DOUBLE;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        SET p_status = 'ERROR_SQL_CLOUDSAVE';
    END;

    START TRANSACTION;

    SELECT posicion_x, posicion_y, posicion_z, escena_actual, ultima_conexion
    INTO v_old_x, v_old_y, v_old_z, v_old_escena, v_ultima
    FROM personajes_unity
    WHERE id_personaje = p_id_personaje
    FOR UPDATE;

    IF v_old_escena IS NULL THEN
        ROLLBACK;
        SET p_status = 'ERROR_PERSONAJE_NO_EXISTE';
        LEAVE sp_main;
    END IF;

    IF v_old_escena = p_escena THEN
        SET v_dist = SQRT(POW(p_pos_x - v_old_x, 2) + POW(p_pos_y - v_old_y, 2) + POW(p_pos_z - v_old_z, 2));
        SET v_segundos = GREATEST(TIMESTAMPDIFF(SECOND, v_ultima, NOW()), 1);
        SET v_vel = v_dist / v_segundos;

        IF v_vel > 25.0 THEN
            INSERT INTO logs_anticheat (id_personaje, distancia_detectada, vel_calculada, ip_origen)
            VALUES (p_id_personaje, v_dist, v_vel, COALESCE(p_ip, '127.0.0.1'));

            COMMIT;
            SET p_status = 'BLOCKED_ANTICHEAT_SPEEDHACK';
            LEAVE sp_main;
        END IF;
    END IF;

    UPDATE personajes_unity
    SET posicion_x = p_pos_x,
        posicion_y = p_pos_y,
        posicion_z = p_pos_z,
        escena_actual = p_escena,
        ultima_conexion = CURRENT_TIMESTAMP
    WHERE id_personaje = p_id_personaje;

    INSERT INTO guardado_nube_json (id_personaje, datos_misiones, arbol_habilidades, atributos_equipados)
    VALUES (p_id_personaje, p_misiones, p_habilidades, p_atributos)
    ON DUPLICATE KEY UPDATE
        datos_misiones = VALUES(datos_misiones),
        arbol_habilidades = VALUES(arbol_habilidades),
        atributos_equipados = VALUES(atributos_equipados);

    COMMIT;
    SET p_status = 'SUCCESS';
END //

-- 6. sp_unity_generar_loot_enemigo
CREATE PROCEDURE sp_unity_generar_loot_enemigo(
    IN p_id_personaje INT,
    OUT p_item_obtenido VARCHAR(100)
)
sp_main: BEGIN
    DECLARE v_tirada DECIMAL(5,2);
    DECLARE v_id_jugador INT;
    DECLARE v_nombre_item VARCHAR(100);
    DECLARE v_valor_oro INT DEFAULT 0;

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        SET p_item_obtenido = 'ERROR_LOOT_SQL';
    END;

    START TRANSACTION;

    SELECT id_jugador INTO v_id_jugador
    FROM personajes_unity
    WHERE id_personaje = p_id_personaje
    FOR UPDATE;

    IF v_id_jugador IS NULL THEN
        ROLLBACK;
        SET p_item_obtenido = 'ERROR_PERSONAJE_NO_EXISTE';
        LEAVE sp_main;
    END IF;

    SET v_tirada = ROUND(RAND() * 100, 2);

    SELECT nombre_item, valor_oro
    INTO v_nombre_item, v_valor_oro
    FROM sistema_loot
    WHERE drop_rate_pct >= v_tirada
    ORDER BY drop_rate_pct ASC
    LIMIT 1;

    IF v_nombre_item IS NULL THEN
        SET v_nombre_item = 'Sin botín';
    ELSE
        UPDATE jugadores_rpg SET oro = oro + v_valor_oro WHERE id_jugador = v_id_jugador;
        INSERT INTO log_aventura (id_jugador, tipo_evento, mensaje)
        VALUES (v_id_jugador, 'UNITY_LOOT', CONCAT('Loot procedural (', v_tirada, '%): ', v_nombre_item, ' (+', v_valor_oro, ' oro).'));
    END IF;

    COMMIT;
    SET p_item_obtenido = v_nombre_item;
END //

-- 7. sp_obtener_estado_completo (Refresco unificado para Unity)
CREATE PROCEDURE sp_obtener_estado_completo(
    IN p_id_jugador INT
)
BEGIN
    DECLARE v_sala_id INT;

    SELECT sala_actual_id INTO v_sala_id
    FROM jugadores_rpg
    WHERE id_jugador = p_id_jugador;

    -- ResultSet 1: Stats del jugador y sala actual
    SELECT
        j.id_jugador, j.nickname, j.clase, j.nivel,
        j.puntos_vida, j.puntos_vida_max, j.puntos_mana, j.puntos_mana_max,
        j.fuerza, j.inteligencia, j.agilidad, j.oro, j.experiencia, j.estado,
        s.id_sala, s.nombre AS sala_nombre, s.descripcion AS sala_descripcion,
        pu.id_personaje
    FROM jugadores_rpg j
    INNER JOIN mapa_salas s ON j.sala_actual_id = s.id_sala
    LEFT JOIN personajes_unity pu ON pu.id_jugador = j.id_jugador
    WHERE j.id_jugador = p_id_jugador
    LIMIT 1;

    -- ResultSet 2: Inventario del jugador
    SELECT c.id_objeto, c.nombre, c.tipo, i.cantidad, i.equipado
    FROM inventario_jugador i
    INNER JOIN catalogo_objetos c ON i.id_objeto = c.id_objeto
    WHERE i.id_jugador = p_id_jugador
    ORDER BY (c.id_objeto = 4) DESC, c.tipo, c.nombre;

    -- ResultSet 3: Enemigos vivos en la sala actual
    SELECT id_enemigo, nombre, sala_id, puntos_vida, puntos_vida_max, fuerza_ataque
    FROM enemigos
    WHERE sala_id = v_sala_id AND puntos_vida > 0;

    -- ResultSet 4: Top 5 Leaderboard global
    SELECT pu.nombre_personaje, tc.puntuacion_maxima, tc.tiempo_record_segundos
    FROM tabla_clasificacion tc
    INNER JOIN personajes_unity pu ON tc.id_personaje = pu.id_personaje
    ORDER BY tc.puntuacion_maxima DESC, tc.tiempo_record_segundos ASC
    LIMIT 5;
END //

-- 8. sp_comprar_objeto (Mercader en Sala 1 con transacción ACID)
CREATE PROCEDURE sp_comprar_objeto(
    IN p_id_jugador INT,
    IN p_id_objeto INT,
    IN p_precio INT,
    OUT p_status VARCHAR(100)
)
sp_main: BEGIN
    DECLARE v_oro INT;
    DECLARE v_nombre_obj VARCHAR(100);

    DECLARE EXIT HANDLER FOR SQLEXCEPTION
    BEGIN
        ROLLBACK;
        SET p_status = 'ERROR_SQL_COMPRA';
    END;

    START TRANSACTION;

    SELECT oro INTO v_oro
    FROM jugadores_rpg
    WHERE id_jugador = p_id_jugador
    FOR UPDATE;

    IF v_oro IS NULL THEN
        ROLLBACK;
        SET p_status = 'ERROR_JUGADOR_NO_EXISTE';
        LEAVE sp_main;
    END IF;

    SELECT nombre INTO v_nombre_obj
    FROM catalogo_objetos
    WHERE id_objeto = p_id_objeto;

    IF v_nombre_obj IS NULL THEN
        ROLLBACK;
        SET p_status = 'ERROR_OBJETO_NO_EXISTE';
        LEAVE sp_main;
    END IF;

    IF v_oro < p_precio THEN
        ROLLBACK;
        SET p_status = 'ERROR_ORO_INSUFICIENTE';
        LEAVE sp_main;
    END IF;

    UPDATE jugadores_rpg
    SET oro = oro - p_precio
    WHERE id_jugador = p_id_jugador;

    INSERT INTO inventario_jugador (id_jugador, id_objeto, cantidad, equipado)
    VALUES (p_id_jugador, p_id_objeto, 1, FALSE)
    ON DUPLICATE KEY UPDATE cantidad = cantidad + 1;

    INSERT INTO log_aventura (id_jugador, tipo_evento, mensaje)
    VALUES (p_id_jugador, 'COMPRA_MERCADER', CONCAT('Compró ', v_nombre_obj, ' al Mercader por ', p_precio, ' monedas de oro.'));

    COMMIT;
    SET p_status = 'SUCCESS';
END //

DELIMITER ;

-- ============================================================================
-- 5. EVENT SCHEDULER: evt_regeneracion_pasiva (CADA 30 SEGUNDOS)
-- ============================================================================
SET GLOBAL event_scheduler = ON;
DROP EVENT IF EXISTS evt_regeneracion_pasiva;

DELIMITER //
CREATE EVENT evt_regeneracion_pasiva
ON SCHEDULE EVERY 30 SECOND
DO
BEGIN
    UPDATE jugadores_rpg j
    INNER JOIN mapa_salas s ON j.sala_actual_id = s.id_sala
    SET j.puntos_vida = LEAST(j.puntos_vida + 5, j.puntos_vida_max),
        j.puntos_mana = LEAST(j.puntos_mana + 5, j.puntos_mana_max)
    WHERE j.estado = 'VIVO'
      AND s.es_zona_segura = TRUE
      AND (j.puntos_vida < j.puntos_vida_max OR j.puntos_mana < j.puntos_mana_max);
END //
DELIMITER ;

-- ============================================================================
-- 6. BATERÍA DE PRUEBAS DE VALIDACIÓN
-- ============================================================================
CALL sp_crear_jugador('HeroeSombras', 'GUERRERO', @st1);
SELECT @st1 AS test_creacion;

CALL sp_crear_jugador('HeroeSombras', 'MAGO', @st2);
SELECT @st2 AS test_duplicado;

CALL sp_moverse(1, 'NORTE', @res_mov);
SELECT @res_mov AS test_moverse;

CALL sp_atacar(1, 1, @log_atk);
SELECT @log_atk AS test_atacar;

CALL sp_unity_generar_loot_enemigo(1, @loot);
SELECT @loot AS test_loot;

CALL sp_obtener_estado_completo(1);

-- Restaurar HP de enemigos tras la batería de pruebas para iniciar partidas limpias
UPDATE enemigos SET puntos_vida = puntos_vida_max;
