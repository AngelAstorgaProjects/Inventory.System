# ADR-016: Cambio de estado con valor explícito

* **Estado:** Accepted
* **Fecha:** 2026-12-04
* **Autores:** Equipo del proyecto

## Contexto

Productos, usuarios y otros registros se activan y desactivan en lugar de borrarse. La operación puede repetirse por un doble clic, por el reintento de `apiFetch` después de renovar el token o porque dos administradores actúan a la vez.

## Opciones consideradas

* **Invertir el estado** (`is_active = NOT is_active`): una repetición deja el registro como estaba sin avisar, y la API no conoce el estado final.
* **Recibir el estado deseado** (`is_active = p_is_active`): repetir la llamada no cambia el resultado.

## Decisión

El cambio de estado recibe el valor final. La función SQL se llama `set_<recurso>_is_active(p_id, p_is_active)` y devuelve `FOUND`, para que la API responda `404` si el registro no existe. La ruta es `PATCH /api/<recurso>/{id}/status` con el cuerpo `{ "isActive": <bool> }`, que es obligatorio (`JsonRequired`) para que un cuerpo vacío no desactive el registro.

## Consecuencias

* Repetir la petición no cambia el resultado.
* El frontend debe enviar el estado que quiere, no solo pedir el cambio.
* Si en una base ya se aplicó una función con el nombre anterior, hay que borrarla a mano.
