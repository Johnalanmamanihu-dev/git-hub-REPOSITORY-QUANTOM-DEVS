CREATE DATABASE IF NOT EXISTS `albergue_db`
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_unicode_ci;

USE `albergue_db`;

SET NAMES utf8mb4;
SET FOREIGN_KEY_CHECKS = 0;

-- ----------------------------
-- Tabla: albergue
-- ----------------------------
DROP TABLE IF EXISTS `albergue`;
CREATE TABLE `albergue` (
  `id_albergue` int NOT NULL AUTO_INCREMENT,
  `nombre` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `direccion` varchar(200) COLLATE utf8mb4_unicode_ci NOT NULL,
  `contacto` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  PRIMARY KEY (`id_albergue`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `albergue` (`id_albergue`, `nombre`, `direccion`, `contacto`) VALUES
(1, 'Refugio Gamaliel', 'Dirección del albergue', '00000000');

-- ----------------------------
-- Tabla: usuario
-- ----------------------------
DROP TABLE IF EXISTS `usuario`;
CREATE TABLE `usuario` (
  `id_usuario` int NOT NULL AUTO_INCREMENT,
  `id_albergue` int NOT NULL,
  `nombre_completo` varchar(120) COLLATE utf8mb4_unicode_ci NOT NULL,
  `correo` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `password_hash` varchar(255) COLLATE utf8mb4_unicode_ci NOT NULL,
  `rol` varchar(30) COLLATE utf8mb4_unicode_ci NOT NULL,
  `activo` tinyint(1) NOT NULL DEFAULT '1',
  PRIMARY KEY (`id_usuario`),
  UNIQUE KEY `uq_usuario_correo` (`correo`),
  KEY `fk_usuario_albergue` (`id_albergue`),
  CONSTRAINT `fk_usuario_albergue` FOREIGN KEY (`id_albergue`) REFERENCES `albergue` (`id_albergue`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `chk_usuario_rol` CHECK ((`rol` in ('Administrador','Encargado','Voluntario')))
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `usuario` (`id_usuario`, `id_albergue`, `nombre_completo`, `correo`, `password_hash`, `rol`, `activo`) VALUES
(1, 1, 'Administrador Principal', 'admin@gamaliel.com', '$2a$11$D8FbtChmNs4l3fByl3A6qemLTWgACwgxk9LX23gnkSx8C0j9FYLA6', 'Administrador', 1),
(2, 1, 'Encargado General', 'encargado@gamaliel.com', '$2a$11$uePjFDJD0LZpYa2oAK9m4uk6uFHjz5zvNNOULZyNTnoSWjX7PiK9O', 'Encargado', 1);

-- ----------------------------
-- Tabla: perro
-- ----------------------------
DROP TABLE IF EXISTS `perro`;
CREATE TABLE `perro` (
  `id_perro` int NOT NULL AUTO_INCREMENT,
  `id_albergue` int NOT NULL,
  `nombre` varchar(80) COLLATE utf8mb4_unicode_ci NOT NULL,
  `tamano` varchar(20) COLLATE utf8mb4_unicode_ci NOT NULL,
  `fecha_ingreso` date NOT NULL,
  `activo` tinyint(1) NOT NULL DEFAULT '1',
  PRIMARY KEY (`id_perro`),
  KEY `fk_perro_albergue` (`id_albergue`),
  CONSTRAINT `fk_perro_albergue` FOREIGN KEY (`id_albergue`) REFERENCES `albergue` (`id_albergue`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `chk_perro_tamano` CHECK ((`tamano` in ('Pequeño','Mediano','Grande')))
) ENGINE=InnoDB AUTO_INCREMENT=10 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `perro` (`id_perro`, `id_albergue`, `nombre`, `tamano`, `fecha_ingreso`, `activo`) VALUES
(1, 1, 'Doki', 'Grande', '2025-07-04', 1),
(2, 1, 'Laya', 'Mediano', '2026-12-04', 1),
(3, 1, 'Piston', 'Grande', '2026-12-04', 1),
(4, 1, 'Kaia', 'Pequeño', '2026-12-04', 1),
(5, 1, 'Angelita', 'Pequeño', '2026-12-04', 1),
(6, 1, 'Nasthenka', 'Grande', '2026-12-04', 1),
(7, 1, 'Curly', 'Pequeño', '2026-12-04', 1),
(8, 1, 'Copito', 'Mediano', '2026-12-04', 1),
(9, 1, 'Luna', 'Mediano', '2026-12-07', 1);

-- ----------------------------
-- Tabla: alimento
-- ----------------------------
DROP TABLE IF EXISTS `alimento`;
CREATE TABLE `alimento` (
  `id_alimento` int NOT NULL AUTO_INCREMENT,
  `id_albergue` int NOT NULL,
  `nombre` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `descripcion` varchar(255) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `stock_kg` decimal(10,2) NOT NULL DEFAULT '0.00',
  `unidad_medida` varchar(20) COLLATE utf8mb4_unicode_ci NOT NULL DEFAULT 'kg',
  PRIMARY KEY (`id_alimento`),
  KEY `fk_alimento_albergue` (`id_albergue`),
  CONSTRAINT `fk_alimento_albergue` FOREIGN KEY (`id_albergue`) REFERENCES `albergue` (`id_albergue`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `chk_alimento_stock` CHECK ((`stock_kg` >= 0))
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `alimento` (`id_alimento`, `id_albergue`, `nombre`, `descripcion`, `stock_kg`, `unidad_medida`) VALUES
(1, 1, 'Croquetas', 'Saco de 50 kg', 92.45, 'kg'),
(2, 1, 'Arrocillo', 'Saco de arroz de 30 kg', 30.00, 'kg');

-- ----------------------------
-- Tabla: consumo_diario
-- ----------------------------
DROP TABLE IF EXISTS `consumo_diario`;
CREATE TABLE `consumo_diario` (
  `id_consumo` int NOT NULL AUTO_INCREMENT,
  `id_perro` int NOT NULL,
  `id_alimento` int NOT NULL,
  `fecha` date NOT NULL,
  `cantidad_total_kg` decimal(8,3) NOT NULL,
  PRIMARY KEY (`id_consumo`),
  UNIQUE KEY `uq_consumo_diario` (`id_perro`,`id_alimento`,`fecha`),
  KEY `fk_consumo_alimento` (`id_alimento`),
  CONSTRAINT `fk_consumo_alimento` FOREIGN KEY (`id_alimento`) REFERENCES `alimento` (`id_alimento`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `fk_consumo_perro` FOREIGN KEY (`id_perro`) REFERENCES `perro` (`id_perro`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `chk_consumo_cantidad` CHECK ((`cantidad_total_kg` > 0))
) ENGINE=InnoDB AUTO_INCREMENT=9 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `consumo_diario` (`id_consumo`, `id_perro`, `id_alimento`, `fecha`, `cantidad_total_kg`) VALUES
(1, 1, 1, '2026-12-04', 0.500),
(2, 2, 1, '2026-12-04', 0.300),
(3, 3, 1, '2026-12-04', 0.500),
(4, 4, 1, '2026-12-04', 0.150),
(5, 5, 1, '2026-12-04', 0.150),
(6, 6, 1, '2026-12-04', 0.500),
(7, 7, 1, '2026-12-04', 0.150),
(8, 8, 1, '2026-12-04', 0.300);

-- ----------------------------
-- Tabla: donante
-- ----------------------------
DROP TABLE IF EXISTS `donante`;
CREATE TABLE `donante` (
  `id_donante` int NOT NULL AUTO_INCREMENT,
  `id_albergue` int NOT NULL,
  `nombre_razon_social` varchar(150) COLLATE utf8mb4_unicode_ci NOT NULL,
  `tipo_donante` varchar(20) COLLATE utf8mb4_unicode_ci NOT NULL,
  `telefono` varchar(30) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  `correo` varchar(100) COLLATE utf8mb4_unicode_ci DEFAULT NULL,
  PRIMARY KEY (`id_donante`),
  KEY `fk_donante_albergue` (`id_albergue`),
  CONSTRAINT `fk_donante_albergue` FOREIGN KEY (`id_albergue`) REFERENCES `albergue` (`id_albergue`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `chk_donante_tipo` CHECK ((`tipo_donante` in ('Persona','Empresa','Institución')))
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `donante` (`id_donante`, `id_albergue`, `nombre_razon_social`, `tipo_donante`, `telefono`, `correo`) VALUES
(1, 1, 'Anónimo', 'Persona', NULL, NULL),
(2, 1, 'Ricardo Soliz', 'Persona', NULL, NULL),
(3, 1, 'Unifranz', 'Institución', NULL, NULL);

-- ----------------------------
-- Tabla: donacion
-- ----------------------------
DROP TABLE IF EXISTS `donacion`;
CREATE TABLE `donacion` (
  `id_donacion` int NOT NULL AUTO_INCREMENT,
  `id_donante` int NOT NULL,
  `id_alimento` int NOT NULL,
  `id_usuario` int NOT NULL,
  `fecha_donacion` date NOT NULL,
  `cantidad_donada_kg` decimal(10,2) NOT NULL,
  PRIMARY KEY (`id_donacion`),
  KEY `fk_donacion_donante` (`id_donante`),
  KEY `fk_donacion_alimento` (`id_alimento`),
  KEY `fk_donacion_usuario` (`id_usuario`),
  CONSTRAINT `fk_donacion_alimento` FOREIGN KEY (`id_alimento`) REFERENCES `alimento` (`id_alimento`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `fk_donacion_donante` FOREIGN KEY (`id_donante`) REFERENCES `donante` (`id_donante`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `fk_donacion_usuario` FOREIGN KEY (`id_usuario`) REFERENCES `usuario` (`id_usuario`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `chk_donacion_cantidad` CHECK ((`cantidad_donada_kg` > 0))
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `donacion` (`id_donacion`, `id_donante`, `id_alimento`, `id_usuario`, `fecha_donacion`, `cantidad_donada_kg`) VALUES
(1, 1, 1, 1, '2026-12-04', 10.00),
(2, 2, 1, 1, '2026-12-04', 5.00),
(3, 3, 1, 1, '2026-12-04', 30.00);

-- ----------------------------
-- Tabla: reporte
-- ----------------------------
DROP TABLE IF EXISTS `reporte`;
CREATE TABLE `reporte` (
  `id_reporte` int NOT NULL AUTO_INCREMENT,
  `id_alimento` int NOT NULL,
  `fecha_generacion` date NOT NULL,
  `dias_autonomia` decimal(8,2) NOT NULL,
  `alerta_stock_bajo` tinyint(1) NOT NULL DEFAULT '0',
  PRIMARY KEY (`id_reporte`),
  KEY `fk_reporte_alimento` (`id_alimento`),
  CONSTRAINT `fk_reporte_alimento` FOREIGN KEY (`id_alimento`) REFERENCES `alimento` (`id_alimento`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `chk_reporte_autonomia` CHECK ((`dias_autonomia` >= 0))
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO `reporte` (`id_reporte`, `id_alimento`, `fecha_generacion`, `dias_autonomia`, `alerta_stock_bajo`) VALUES
(1, 1, '2026-12-04', 36.25, 0);

SET FOREIGN_KEY_CHECKS = 1;