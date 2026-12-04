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

## Pruebas

Las pruebas de integración necesitan una base PostgreSQL migrada con Flyway cuyo nombre termine en `_test`. Escriben y borran sus propios usuarios. La conexión va en `appsettings.Test.json`, que no se versiona:

```powershell
Copy-Item .\Inventory.System.Tests\appsettings.Test.json.example .\Inventory.System.Tests\appsettings.Test.json
dotnet test .\Inventory.System.Tests
```

La variable de entorno `INVENTORY_TEST_DB`, si existe, tiene prioridad sobre el archivo.

Para crear las tablas y funciones en esa base, agrega `[environments.test]` a `flyway.user.toml` (ver su ejemplo) y ejecuta desde Git Bash: `bash ../Inventory.System.Database/tools/flyway.sh migrate --environment test`.
