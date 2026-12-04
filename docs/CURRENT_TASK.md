# Implementar la gestión de usuarios de punta a punta

## Objetivo y alcance

Implementar la gestión de usuarios de punta a punta ([RF-003](project-documentation.md#rf-003-----registrar-usuario) a [RF-006](project-documentation.md#rf-006-----cambiar-estado-de-usuario) y [RN-001](project-documentation.md#rn-001-----roles-de-usuario)): funciones de PostgreSQL, API y pantalla de usuarios conectada a la API, con pruebas unitarias y de integración.

Se siguen **estrictamente** los patrones que dejó productos, tanto en el código como en los ADR. Si algo no encaja en esos patrones, se discute antes de inventar uno nuevo.

Quedan fuera:

- Eliminar usuarios. Un usuario no se borra: se desactiva, porque sus ventas, movimientos y cierres lo referencian.
- Que cada usuario edite su propio perfil o cambie su contraseña, y la recuperación de contraseña.
- Conectar las demás pantallas a la API; siguen con datos ficticios.
- Eliminar `shared/ui.tsx`; usuarios deja de usarlo.
- Corregir el límite de intentos por IP detrás del proxy de Render (`ForwardedHeaders`). Render solo se usa para pruebas y no es el despliegue final; se revisará cuando se defina dónde se despliega en producción.

## Punto de partida

| Presente en el repositorio | Pendiente |
| --- | --- |
| Tabla `users` con usuario y correo únicos, nombre, apellido, rol (`0` administrador, `1` encargado), estado y hash de contraseña. Autenticación de punta a punta, con `get_user_by_username`, `IHashService` (BCrypt) y la entidad `User` recortada a lo que usa el inicio de sesión. El módulo de productos completo, que es la plantilla: funciones SQL, repositorio, servicio, controlador, contratos, pruebas y vista con `list/`, `form/`, `detail/` y su `config`. | No hay funciones SQL, endpoints ni pruebas de usuarios. La pantalla de usuarios es de la demo (datos en `localStorage`) y usa `shared/ui.tsx`. |

## Patrones que se siguen

| Tema | Referencia |
| --- | --- |
| Paginación, búsqueda, filtros y orden en una función SQL, con enum de orden en la API | [ADR-014](adr/ADR-014-paginacion-busqueda-y-orden-en-la-base.md) |
| Unicidad detectada por `UNIQUE`; el repositorio atrapa solo `23505` y lo traduce a `409` | [ADR-015](adr/ADR-015-unicidad-con-restricciones-de-la-base.md) |
| Activar y desactivar con el valor final, `PATCH /{id}/status` | [ADR-016](adr/ADR-016-cambio-de-estado-con-valor-explicito.md) |
| Entidad que protege sus reglas, comando de Application, contratos con las constantes de la entidad y `JsonRequired` | [ADR-017](adr/ADR-017-entidades-con-invariantes-y-contratos.md) |
| `apiRequest`, `usePaginatedList`, `AppRecordViewer` con tarjetas, `AppFormModal`, `AppDetailModal` y un `config` por vista | [ADR-018](adr/ADR-018-llamadas-a-la-api-y-plantilla-de-listas.md) |
| Pruebas del frontend con el runner de Node, en CI | [ADR-020](adr/ADR-020-pruebas-del-frontend-en-ci.md) |
| Hash de contraseñas con BCrypt | [ADR-009](adr/ADR-009-hash-de-contrasenas-bcrypt.md) |
| Autorización por rol en la API; el frontend solo oculta | [ADR-002](adr/ADR-002-autorizacion-mediante-claims.md) |
| Validación por capas y restricciones en la base | [ADR-003](adr/ADR-003-validacion-por-capas-y-restricciones-bd.md) |

## Decisiones de diseño para esta tarea

- **Capas:** se sigue la secuencia del [plan de implementación](IMPLEMENTATION_PLAN.md): PostgreSQL, backend y frontend.
- **Permisos:** todo el módulo es solo para el administrador: consultar, detalle, registrar, editar y cambiar estado. Un encargado recibe `403` en cualquier endpoint de usuarios, y el menú ya le oculta la opción.
- **Unicidad:** el usuario y el correo son únicos entre todos los usuarios, activos e inactivos. Como la tabla tiene dos restricciones `UNIQUE`, el repositorio distingue cuál falló por `ConstraintName` (`users_username_key` y `users_email_key`, confirmados en la base), como prevé ADR-015, y la API responde `409` con un código distinto para cada una. El formulario muestra el error en el campo que corresponde.
- **Contraseña:** es obligatoria al registrar y se guarda solo como hash. Al editar es opcional: si se deja vacía, se conserva la actual. Nunca se devuelve ni se registra en los logs, ni siquiera su hash.
- **El administrador no puede bloquearse a sí mismo:** no puede desactivarse ni quitarse el rol de administrador. La API lo rechaza con un error de negocio (`409`).
- **Desactivar cierra sesiones:** al desactivar a un usuario se revocan sus sesiones, para que no pueda renovar el token. El token de acceso que ya tenga sigue siendo válido hasta que expire (máximo 15 minutos).
- **Paginación, búsqueda y filtros:** los hace la API. Se busca por usuario, nombre, apellido o correo, y se filtra por rol y por estado.
- **Lecturas:** la lista y el detalle usan modelos de lectura sin la contraseña. El inicio de sesión deja de usar la entidad y lee el modelo `UserCredentials`, de modo que `User` queda, como `Product`, solo con las reglas de registrar y editar ([ADR-017](adr/ADR-017-entidades-con-invariantes-y-contratos.md)).
- **Enums en JSON:** la API envía y recibe los enums por nombre (`"Administrator"`), como ya los espera el frontend ([ADR-021](adr/ADR-021-enums-por-nombre-en-json.md)).
- **Frontend:** la vista de usuarios se construye como productos, con `list/`, `form/`, `detail/`, `config` y su tarjeta para pantallas angostas, usando solo componentes de `shared/ui/`. Si hace falta un componente genérico nuevo (por ejemplo un filtro por rol), va en `shared/ui/` y lo usa usuarios.

## Reglas y convenciones

- Los límites salen de la tabla y se declaran como constantes en la entidad: usuario hasta 50 caracteres, nombre y apellido hasta 100, correo hasta 100 y con formato válido, y contraseña de 8 a 128 caracteres (el inicio de sesión acepta hasta 128).
- El formulario valida lo mismo que la API, y la API lo mismo que la entidad y la base.
- Los modelos y DTOs de la API se representan en `shared/types/` a medida que se usan.
- Usuarios importa cada componente desde su propio archivo, no desde `shared/ui.tsx`.
- Se respetan las convenciones guardadas para el backend: modelos en `Common/Models/<Feature>Models/`, DTOs en `Api/Contracts/`, `CancellationToken` solo en lecturas pesadas, y nunca se registran entidades completas en los logs.

## Criterios de aceptación

- El administrador ve la lista de usuarios con usuario, nombre completo, correo, rol y estado, y puede buscar, filtrar por rol y por estado, ordenar y paginar.
- El administrador consulta el detalle de un usuario; si no existe, se le informa.
- El administrador registra un usuario con datos válidos y un rol, y aparece en la lista.
- No se puede registrar ni editar un usuario con un usuario o correo que ya usa otro; el error aparece en el campo correspondiente.
- El administrador edita los datos y el rol de un usuario, y puede cambiarle la contraseña o dejarla igual.
- El administrador activa y desactiva usuarios. Un usuario desactivado no puede iniciar sesión ni renovar su sesión, y uno reactivado sí. El cambio no modifica ventas, movimientos ni cierres.
- El administrador no puede desactivarse ni quitarse el rol de administrador.
- Un encargado no ve el módulo de usuarios, y la API rechaza con `403` cualquier intento.
- Los errores de validación, conflicto, permisos y servidor se informan sin perder lo escrito en el formulario.
- La pantalla de usuarios funciona en pantallas angostas con tarjetas, como productos.

## Cómo comprobar que está listo

1. Las funciones nuevas se aplican sobre una base vacía y sobre la actual.
2. Hay pruebas unitarias de la entidad, del servicio y de los contratos, y pruebas de integración para registrar, editar (con y sin contraseña), consultar y cambiar estado, incluidos los dos conflictos, el `400`, el `403`, el `404`, la protección del propio administrador y que un usuario desactivado ya no pueda iniciar sesión ni renovar.
3. Hay pruebas del frontend para la lógica pura y las llamadas a la API nuevas.
4. `pnpm lint`, `pnpm test` y `pnpm build` terminan sin errores, y `dotnet test` pasa.
5. Con la API y la base locales, se verifica a mano cada criterio de aceptación con un administrador y con un encargado.
6. Las decisiones nuevas que valgan para otros módulos se registran como ADR.
7. El trabajo se sube a la rama `feature/users`.
