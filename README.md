# FireGuard IoT

Sistema educativo de monitoreo ambiental y respuesta contra incendios para Arduino UNO R4 WiFi. Incluye reloj ambiental público, panel administrativo, telemetría en tiempo real, simulación de sensores, control manual de bomba e historial técnico.

> Es un prototipo de feria tecnológica. No sustituye sistemas certificados de detección o extinción de incendios.

## Arquitectura

```text
DHT11 / MQ-2 / nivel de agua
            │
       UNO R4 WiFi ── MQTT sobre TLS :8883 ── Traefik ── Mosquitto
            │                                           │
   lógica local y actuadores                       ASP.NET Core
                                                        ├── SignalR ── navegadores
                                                        └── EF Core ── MySQL
```

- El Arduino conserva la lógica automática aunque pierda Internet.
- Los overrides y simulaciones necesitan un mensaje válido cada 10 segundos. Tras 30 segundos sin comunicación vuelven a automático y sensores reales.
- Los visitantes solo acceden a `/`. Los controles requieren una cuenta con el rol `Administrator`.
- La telemetría frecuente usa QoS 0; órdenes y confirmaciones usan QoS 1.
- MySQL conserva intervalos agregados de 10 segundos durante 30 días y eventos/auditoría completos.

## Requisitos

- .NET SDK 8 o superior para desarrollo.
- Docker Engine con Docker Compose para ejecutar la solución completa.
- Arduino IDE 2, core **Arduino UNO R4 Boards** y bibliotecas:
  - DHT sensor library.
  - ArduinoMqttClient.
  - ArduinoJson 7.
- Una red Wi-Fi de 2,4 GHz para el UNO R4.

## Inicio local

1. Copia `.env.example` como `.env`.
2. Sustituye todos los valores `GENERA_UNA_CLAVE...` por claves diferentes. La contraseña administrativa debe tener al menos 12 caracteres, mayúscula, minúscula, número y símbolo.
   `MQTT_BACKEND_PASSWORD` autentica exclusivamente a la aplicación ASP.NET y
   `MQTT_DEVICE_PASSWORD` autentica al Arduino. Deben ser dos secretos aleatorios
   distintos; el segundo debe copiarse también como `MQTT_PASSWORD` en
   `arduino_secrets.h`.

   Puedes generar cada secreto desde Windows PowerShell 5.1 o PowerShell 7
   (ejecuta el bloque dos veces):

```powershell
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
$bytes = New-Object byte[] 32
$rng.GetBytes($bytes)
[Convert]::ToBase64String($bytes)
$rng.Dispose()
```

   Copia solamente el resultado, sin comillas. No reutilices la contraseña del
   Wi-Fi, MySQL ni del administrador.
3. Inicia el entorno:

```powershell
docker compose -f docker-compose.local.yml --env-file .env up --build -d
```

4. Abre `http://localhost:8080`. El candado pequeño del pie abre el acceso administrativo.
5. Para detenerlo:

```powershell
docker compose -f docker-compose.local.yml --env-file .env down
```

El modo local expone MQTT sin TLS únicamente en la red de desarrollo. No se debe abrir el puerto 1883 a Internet. Para una demostración local, cambia `MQTT_USE_TLS` a `0`, `MQTT_HOST` a la IP privada del laptop y `MQTT_PORT` a `1883`.

### Inicialización de MySQL

El contenedor oficial crea la base indicada por `MYSQL_DATABASE` y el usuario de
`MYSQL_USER`. En el primer arranque de un volumen vacío ejecuta después
`deploy/mysql/init/001-fireguard-schema.sql`, que crea las tablas de Identity,
telemetría, eventos, órdenes, configuración y auditoría. La aplicación completa
la inicialización creando el rol, la configuración inicial y la cuenta
administradora.

Los scripts de `/docker-entrypoint-initdb.d` no vuelven a ejecutarse si el volumen
MySQL ya contiene datos. No elimines un volumen existente para aplicar cambios de
esquema; las versiones posteriores deben usar migraciones o una restauración
controlada.

## Preparar el Arduino

1. Copia `firmware/FireGuardIoT/arduino_secrets.example.h` como `arduino_secrets.h`.
2. Completa SSID, contraseña Wi-Fi, dominio, usuario y contraseña MQTT.
3. Para producción deja `MQTT_USE_TLS 1` y puerto 8883.
4. En Arduino IDE selecciona **Arduino UNO R4 WiFi** y carga `FireGuardIoT.ino`.
5. Comprueba en el monitor serial a 115200 baudios que Wi-Fi y MQTT se conecten.

Si el certificado TLS no es reconocido, actualiza primero el firmware del módulo de conectividad con **Tools → Firmware Updater**. El dominio debe presentar un certificado público válido; nunca habilites la aceptación de certificados no confiables.

### Tópicos MQTT

| Tópico | Emisor | QoS | Uso |
|---|---|---:|---|
| `fireguard/{deviceId}/telemetry` | Arduino | 0 | Lecturas y estados cada segundo |
| `fireguard/{deviceId}/commands` | Backend | 1 | Estado deseado y umbrales |
| `fireguard/{deviceId}/ack` | Arduino | 1 | Confirmación o duplicado |

Mosquitto aplica ACL por nombre de usuario. El usuario del Arduino debe coincidir con `deviceId`.

## Despliegue gratuito en Oracle Cloud

### Crear y asegurar la VM

1. Crea una cuenta Oracle Cloud Free Tier y elige solamente recursos marcados **Always Free**.
2. Crea una VM Ubuntu ARM Ampere A1 con recursos dentro de la cuota gratuita y una IP pública reservada.
3. En la lista de seguridad permite TCP 80, 443 y 8883 desde Internet. Limita SSH 22 a tu IP siempre que sea posible.
4. Configura un subdominio gratuito para que apunte a la IP reservada. El mismo nombre se usa para HTTPS y MQTT-TLS.
5. Conéctate por SSH y actualiza el sistema:

```bash
sudo apt update
sudo apt upgrade -y
sudo apt install -y ca-certificates curl git
curl -fsSL https://get.docker.com | sudo sh
sudo usermod -aG docker "$USER"
```

Cierra y vuelve a abrir la sesión SSH después de agregar el grupo Docker. Activa el firewall local:

```bash
sudo ufw allow OpenSSH
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
sudo ufw allow 8883/tcp
sudo ufw enable
```

### Configurar y desplegar

1. Clona el repositorio en la VM.
2. Copia `.env.example` como `.env`, completa el dominio, correo y secretos únicos.
3. Protege el archivo y valida la configuración:

```bash
chmod 600 .env
docker compose --env-file .env config
docker compose --env-file .env up --build -d
docker compose ps
```

4. Espera a que Traefik obtenga el certificado y abre `https://tu-dominio/`.
5. Configura el mismo dominio, puerto 8883 y credencial del dispositivo en el firmware.
6. Descarga el QR desde el botón **QR** del dashboard e imprímelo.

Traefik termina TLS tanto para HTTPS como MQTT. Mosquitto y MySQL permanecen en una red Docker interna sin puertos públicos. No expongas MySQL ni el puerto MQTT interno 1883.

### Actualizar

```bash
git pull --ff-only
docker compose --env-file .env up --build -d
```

### Respaldar y restaurar

El contenedor `db-backup` genera un archivo comprimido diario en `backups/` y conserva siete días. Copia periódicamente esos archivos fuera de la VM.

Restauración manual:

```bash
gunzip -c backups/fireguard-FECHA.sql.gz | docker compose exec -T db mysql -u "$MYSQL_USER" -p"$MYSQL_PASSWORD" "$MYSQL_DATABASE"
```

Las variables del comando deben cargarse desde el entorno de tu terminal sin imprimir el archivo `.env`.

## Seguridad

- Nunca publiques `.env` ni `arduino_secrets.h`.
- Usa claves independientes para MySQL, backend MQTT, dispositivo MQTT y administrador.
- No hay registro público de usuarios; la cuenta inicial se crea desde `Admin__Email` y `Admin__Password`.
- Después del primer despliegue, elimina las variables administrativas del entorno si no necesitas recrear la base de datos.
- El apagado forzado de bomba durante emergencia exige confirmación explícita y queda auditado.
- Los navegadores no conocen credenciales MQTT.
- Revisa periódicamente `docker compose logs` y las actualizaciones de las imágenes.

## Desarrollo y pruebas

```powershell
dotnet build FireGuardIoT.csproj
dotnet test tests/FireGuardIoT.Tests/FireGuardIoT.Tests.csproj
```

Prueba física recomendada:

1. Estado normal y actualización del reloj.
2. Calentamiento del MQ-2.
3. Temperatura real alta y humo real.
4. Depósito bajo.
5. Lectura DHT11 inválida.
6. Bomba automática, forzada encendida y forzada apagada.
7. Simulación de temperatura y humo.
8. Desconexión Wi-Fi durante una simulación: debe volver a automático en 30 segundos.
9. QR desde un teléfono con datos móviles.
10. Sonido web después de pulsar **Activar sonido**.

## Variables principales

| Variable | Descripción |
|---|---|
| `ConnectionStrings__FireGuard` | Conexión MySQL |
| `Mqtt__Host`, `Mqtt__Port`, `Mqtt__UseTls` | Transporte MQTT del backend |
| `Mqtt__Username`, `Mqtt__Password` | Cuenta MQTT del backend |
| `Admin__Email`, `Admin__Password` | Creación de la cuenta inicial |
| `DOMAIN`, `LETSENCRYPT_EMAIL` | Certificados públicos de Traefik |

## Rutas

- `/`: reloj ambiental público.
- `/qr`: QR SVG descargable.
- `/admin/login`: autenticación.
- `/admin`: control y diagnóstico.
- `/admin/history`: historial y eventos.
- `/admin/history.csv`: exportación.
- `/api/public/state`: estado público sanitizado.
- `/hubs/telemetry`: SignalR.
