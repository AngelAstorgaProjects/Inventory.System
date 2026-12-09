# Inventory.System.Backend

## Configuración local

`appsettings.json` y `appsettings.Development.json` no se versionan. Créalos a partir de los ejemplos y completa tu contraseña:

```powershell
Copy-Item .\Inventory.System.Api\appsettings.json.example .\Inventory.System.Api\appsettings.json
Copy-Item .\Inventory.System.Api\appsettings.Development.json.example .\Inventory.System.Api\appsettings.Development.json
```

El ejemplo trae una `Jwt:SigningKey` de prueba, válida solo para desarrollo. Fuera de desarrollo la API no inicia sin una clave propia (32 bytes como mínimo), definida con la variable de entorno `Jwt__SigningKey`:

```powershell
$env:Jwt__SigningKey = "<secreto-aleatorio-de-32-bytes-o-mas>"
```

## Acceso a PostgreSQL

Infrastructure usa directamente el paquete `Npgsql`. La cadena de conexión se define en `appsettings.Development.json` o con la variable de entorno `ConnectionStrings__DefaultConnection`, por ejemplo:

```powershell
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=inventory_system;Username=postgres;Password=<tu-contraseña>"
dotnet run --project .\Inventory.System.Api
```

Los repositorios de Infrastructure invocarán funciones PostgreSQL con parámetros Npgsql y mapearán explícitamente sus resultados. Las funciones de escritura deben preservar las operaciones atómicas de cada caso de uso; si un caso requiere más de una llamada, el repositorio coordinará las llamadas dentro de una transacción Npgsql.

## Monitoreo

La API envía registros, métricas y trazas con OpenTelemetry a la dirección de `OTEL_EXPORTER_OTLP_ENDPOINT`. Si está vacía, la API funciona igual y no envía nada. En desarrollo, Grafana recibe los datos en un contenedor:

```powershell
docker run -d --name easysell-monitoring -p 127.0.0.1:3000:3000 -p 127.0.0.1:4317:4317 -v easysell-monitoring:/data grafana/otel-lgtm
```

El tablero está en `monitoring/easysell-dashboard.json`. Para cargarlo, abre `http://localhost:3000`, ve a **Dashboards → New → Import** y sube el archivo. Los cambios hechos en Grafana no llegan al repositorio: hay que exportar el tablero y reemplazar el archivo.

## Pruebas

Las pruebas de integración necesitan una base PostgreSQL migrada con Flyway cuyo nombre termine en `_test`. Escriben y borran sus propios usuarios. La conexión va en `appsettings.Test.json`, que no se versiona:

```powershell
Copy-Item .\Inventory.System.Tests\appsettings.Test.json.example .\Inventory.System.Tests\appsettings.Test.json
dotnet test .\Inventory.System.Tests
```

La variable de entorno `INVENTORY_TEST_DB`, si existe, tiene prioridad sobre el archivo.

Para crear las tablas y funciones en esa base, agrega `[environments.test]` a `flyway.user.toml` (ver su ejemplo) y ejecuta desde Git Bash: `bash ../Inventory.System.Database/tools/flyway.sh migrate --environment test`.

### Prueba de rendimiento

Comprueba los tiempos de RNF-007: 5 usuarios trabajan a la vez durante un minuto contra la API en Release, con 5,000 productos y 50,000 movimientos. Necesita Node.js, las herramientas de PostgreSQL en el PATH y la base de pruebas migrada, de la que solo copia las tablas. Desde Git Bash:

```bash
read -rsp 'Contraseña de PostgreSQL: ' PGPASSWORD && export PGPASSWORD
bash performance/run.sh
```

Crea una base temporal y la borra al terminar. Falla si el 95 % de las peticiones de una operación no cumple su tiempo o si alguna responde con error. Si el puerto 5490 está ocupado, indica otro con `API_PORT`.
