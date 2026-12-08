-- MySQL dump 10.13  Distrib 8.0.46, for Win64 (x86_64)
--
-- Host: localhost    Database: albergue_db
-- ------------------------------------------------------
-- Server version	26.7.0

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;
SET @MYSQLDUMP_TEMP_LOG_BIN = @@SESSION.SQL_LOG_BIN;
SET @@SESSION.SQL_LOG_BIN= 0;

--
-- GTID state at the beginning of the backup 
--

SET @@GLOBAL.GTID_PURGED=/*!80000 '+'*/ '7f6aae9f-a65b-11f1-bd13-74563c2ed71b:1-102';

--
-- Table structure for table `albergue`
--

DROP TABLE IF EXISTS `albergue`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `albergue` (
  `id_albergue` int NOT NULL AUTO_INCREMENT,
  `nombre` varchar(100) COLLATE utf8mb4_unicode_ci NOT NULL,
  `direccion` varchar(200) COLLATE utf8mb4_unicode_ci NOT NULL,
  `contacto` varchar(50) COLLATE utf8mb4_unicode_ci NOT NULL,
  PRIMARY KEY (`id_albergue`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `albergue`
--

LOCK TABLES `albergue` WRITE;
/*!40000 ALTER TABLE `albergue` DISABLE KEYS */;
INSERT INTO `albergue` VALUES (1,'Refugio Gamaliel','Dirección del albergue','00000000');
/*!40000 ALTER TABLE `albergue` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `alimento`
--

DROP TABLE IF EXISTS `alimento`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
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
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `alimento`
--

LOCK TABLES `alimento` WRITE;
/*!40000 ALTER TABLE `alimento` DISABLE KEYS */;
INSERT INTO `alimento` VALUES (1,1,'Croquetas','Saco de 50 kg',92.45,'kg'),(2,1,'Arrocillo','Saco de arroz de 30 kg',30.00,'kg');
/*!40000 ALTER TABLE `alimento` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `consumo_diario`
--

DROP TABLE IF EXISTS `consumo_diario`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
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
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `consumo_diario`
--

LOCK TABLES `consumo_diario` WRITE;
/*!40000 ALTER TABLE `consumo_diario` DISABLE KEYS */;
INSERT INTO `consumo_diario` VALUES (1,1,1,'2026-12-04',0.500),(2,2,1,'2026-12-04',0.300),(3,3,1,'2026-12-04',0.500),(4,4,1,'2026-12-04',0.150),(5,5,1,'2026-12-04',0.150),(6,6,1,'2026-12-04',0.500),(7,7,1,'2026-12-04',0.150),(8,8,1,'2026-12-04',0.300);
/*!40000 ALTER TABLE `consumo_diario` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `donacion`
--

DROP TABLE IF EXISTS `donacion`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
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
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `donacion`
--

LOCK TABLES `donacion` WRITE;
/*!40000 ALTER TABLE `donacion` DISABLE KEYS */;
INSERT INTO `donacion` VALUES (1,1,1,1,'2026-12-04',10.00),(2,2,1,1,'2026-12-04',5.00),(3,3,1,1,'2026-12-04',30.00);
/*!40000 ALTER TABLE `donacion` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `donante`
--

DROP TABLE IF EXISTS `donante`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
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
  CONSTRAINT `chk_donante_tipo` CHECK ((`tipo_donante` in (_utf8mb4'Persona',_utf8mb4'Empresa',_utf8mb4'Institución')))
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `donante`
--

LOCK TABLES `donante` WRITE;
/*!40000 ALTER TABLE `donante` DISABLE KEYS */;
INSERT INTO `donante` VALUES (1,1,'Anónimo','Persona',NULL,NULL),(2,1,'Ricardo Soliz','Persona',NULL,NULL),(3,1,'Unifranz','Institución',NULL,NULL);
/*!40000 ALTER TABLE `donante` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `perro`
--

DROP TABLE IF EXISTS `perro`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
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
  CONSTRAINT `chk_perro_tamano` CHECK ((`tamano` in (_utf8mb4'Pequeño',_utf8mb4'Mediano',_utf8mb4'Grande')))
) ENGINE=InnoDB AUTO_INCREMENT=9 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `perro`
--

LOCK TABLES `perro` WRITE;
/*!40000 ALTER TABLE `perro` DISABLE KEYS */;
INSERT INTO `perro` VALUES (1,1,'Doki','Grande','2025-07-04',1),(2,1,'Laya','Mediano','2026-12-04',1),(3,1,'Piston','Grande','2026-12-04',1),(4,1,'Kaia','Pequeño','2026-12-04',1),(5,1,'Angelita','Pequeño','2026-12-04',1),(6,1,'Nasthenka','Grande','2026-12-04',1),(7,1,'Curly','Pequeño','2026-12-04',1),(8,1,'Copito','Mediano','2026-12-04',1);
/*!40000 ALTER TABLE `perro` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `reporte`
--

DROP TABLE IF EXISTS `reporte`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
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
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `reporte`
--

LOCK TABLES `reporte` WRITE;
/*!40000 ALTER TABLE `reporte` DISABLE KEYS */;
INSERT INTO `reporte` VALUES (1,1,'2026-12-04',36.25,0);
/*!40000 ALTER TABLE `reporte` ENABLE KEYS */;
UNLOCK TABLES;

--
-- Table structure for table `usuario`
--

DROP TABLE IF EXISTS `usuario`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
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
  CONSTRAINT `chk_usuario_rol` CHECK ((`rol` in (_utf8mb4'Administrador',_utf8mb4'Encargado',_utf8mb4'Voluntario')))
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping data for table `usuario`
--

LOCK TABLES `usuario` WRITE;
/*!40000 ALTER TABLE `usuario` DISABLE KEYS */;
INSERT INTO `usuario` VALUES (1,1,'Administrador Principal','admin@gamaliel.com','$2a$11$D8FbtChmNs4l3fByl3A6qemLTWgACwgxk9LX23gnkSx8C0j9FYLA6','Administrador',1),(2,1,'Encargado General','encargado@gamaliel.com','$2a$11$uePjFDJD0LZpYa2oAK9m4uk6uFHjz5zvNNOULZyNTnoSWjX7PiK9O','Encargado',1);
/*!40000 ALTER TABLE `usuario` ENABLE KEYS */;
UNLOCK TABLES;
SET @@SESSION.SQL_LOG_BIN = @MYSQLDUMP_TEMP_LOG_BIN;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-12-04 15:02:23
