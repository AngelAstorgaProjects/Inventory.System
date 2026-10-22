# \[Nombre del proyecto\]

## 1. Descripción

### 1.1 Contexto

El negocio comercializa bebidas y otro tipo de productos y necesita
llevar un control de las existencias disponibles, las entradas de
mercancia y las ventas realizadas.

Actualmente, el control del inventario se realiza mediante registros
manuales en un cuaderno y las operaciones son realizadas por un
encargado.

### 1.2 Problema

El método actual dificulta conocer con precisión las existencias
disponibles y llevar un control confiable de las ventas realizadas. La
falta de un registro confiable provoca discrepancias entre las ventas
realizadas, existencias disponibles y la mercancia entrante.

Esto genera una mayor dependencia de la confianza en los encargados del
establecimiento y dificulta identificar oportunamente errores, pérdidas
o irregularidades en la operación.

### 1.3 Objetivo

Desarrollar un sistema que permita administrar productos, registrar
entradas y salidas de inventario, gestionar usuarios y consultar las
existencias actuales y el historial de movimientos.

### 1.4 Usuarios

- **\[Administrador\]:** Podra ver el historial de movimientos,
  gestionar los usuarios con acceso al sistema, administrar producto,
  registrar entradas y salidas de inventario y consultar las
  existencias actuales.
- **\[Usuario/Rol\]:** Podra registrar entradas y salidas de
  inventario, tambien podra consultar las existencias actuales.

---

## 2. Alcance

### 2.1 Incluido en el alcance

El sistema contemplará:

- Gestión de productos y sus existencias.
- Registro de ventas y productos vendidos.
- Actualización de existencias a partir de las ventas realizadas.
- Registro de entradas y salidas de inventario.
- Consulta del historial de movimientos de inventario.
- Consulta del historial de ventas.
- Gestión de usuarios con diferentes niveles de acceso.
- Identificación del usuario responsable de las operaciones
  realizadas.
- Consulta de información que permita detectar discrepancias entre
  ventas e inventario.
- Generación manual y programada de reportes básicos de ventas e
  inventario.

### 2.2 Fuera de alcance

### 2.3 Funcionalidades futuras

- Escaneo de códigos de barras usando la cámara del móvil desde la PWA.
  Esta funcionalidad se considera futura y deberá validarse en los
  dispositivos y navegadores compatibles.

---

## 3. Requerimientos funcionales

### Autenticación

### RF-001 --- Inicio de sesión

**Descripción:**

El sistema deberá permitir que los usuarios registrados inicien sesión
utilizando sus credenciales.

**Actor:**

Usuario registrado.

**Criterios de aceptación:**

- El usuario deberá poder ingresar sus credenciales para iniciar
  sesión.
- El sistema deberá validar que las credenciales proporcionadas sean
  correctas.
- Si las credenciales son válidas, el sistema deberá permitir al
  usuario acceder a las funcionalidades correspondientes a su nivel de
  acceso.
- Si las credenciales son incorrectas, el sistema deberá rechazar el
  inicio de sesión sin indicar cuál de las credenciales es incorrecta.
- Un usuario no autenticado no deberá poder acceder a funcionalidades
  que requieran autenticación.

---

### RF-002 --- Cierre de sesión

**Descripción:**

El sistema deberá permitir que un usuario autenticado cierre su sesión.

**Actor:**

Usuario registrado.

**Criterios de aceptación:**

- El usuario autenticado deberá poder cerrar su sesión.
- Una vez cerrada la sesión, el usuario no deberá poder acceder a
  funcionalidades que requieran autenticación sin volver a iniciar
  sesión.

---

## Gestión de usuarios

### RF-003 --- Registrar usuario

**Descripción:**

El sistema deberá permitir que el administrador registre nuevos usuarios
y les asigne uno de los roles disponibles.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El administrador deberá proporcionar los datos obligatorios del
  usuario.
- El sistema deberá validar los datos proporcionados.
- El sistema no deberá permitir registrar dos usuarios con el mismo
  identificador definido como único.
- El administrador deberá poder asignar un rol válido al nuevo
  usuario.
- Si los datos son válidos, el usuario deberá quedar registrado.
- El sistema deberá informar si el registro no puede realizarse.

---

### RF-004 --- Consultar usuarios

**Descripción:**

El sistema deberá permitir que el administrador consulte los usuarios
registrados.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El sistema deberá mostrar los usuarios registrados.
- El sistema deberá mostrar el estado y rol de cada usuario.
- El administrador deberá poder consultar la información de un usuario
  específico.

---

### RF-005 --- Editar usuario

**Descripción:**

El sistema deberá permitir que el administrador modifique la información
editable de un usuario existente.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El usuario que se desea modificar deberá existir.
- El sistema deberá validar los nuevos datos antes de guardar los
  cambios.
- El administrador deberá poder modificar el rol del usuario cuando
  corresponda.
- Los cambios deberán guardarse únicamente si los datos son válidos.

---

### RF-006 --- Cambiar estado de usuario

**Descripción:**

El sistema deberá permitir que el administrador active o desactive
usuarios existentes.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El usuario deberá existir.
- El administrador deberá poder activar un usuario desactivado.
- El administrador deberá poder desactivar un usuario activo.
- Un usuario desactivado no deberá poder iniciar sesión ni realizar
  nuevas operaciones.
- Un usuario reactivado deberá poder volver a iniciar sesión de
  acuerdo con sus credenciales y permisos asignados.
- El cambio de estado no deberá eliminar ni modificar las operaciones
  realizadas previamente por el usuario.
- El historial deberá conservar la identificación del usuario
  responsable de las operaciones anteriores.

---

## Gestión de productos

### RF-007 --- Registrar producto

**Descripción:**

El sistema deberá permitir que el administrador registre nuevos
productos.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El administrador deberá proporcionar los datos obligatorios del
  producto.
- El sistema deberá validar los datos proporcionados.
- El sistema deberá validar las reglas de unicidad definidas para los
  productos.
- Si los datos son válidos, el producto deberá quedar registrado.
- El sistema deberá informar si el producto no puede registrarse.

---

### RF-008 --- Editar producto

**Descripción:**

El sistema deberá permitir que el administrador modifique la información
editable de un producto existente.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El producto deberá existir.
- El sistema deberá validar los nuevos datos.
- Los cambios deberán guardarse únicamente si los datos son válidos.
- La modificación de los datos del producto no deberá alterar su
  historial de movimientos.

---

### RF-009 --- Consultar productos

**Descripción:**

El sistema deberá permitir que los usuarios registrados consulten los
productos existentes.

**Actor:**

Usuario registrado.

**Criterios de aceptación:**

- El sistema deberá mostrar los productos disponibles para consulta.
- El usuario deberá poder identificar las existencias actuales de cada
  producto.
- El usuario deberá poder buscar o filtrar productos según los
  criterios definidos por el sistema.

---

### RF-010 --- Consultar detalle de producto

**Descripción:**

El sistema deberá permitir que los usuarios registrados consulten la
información detallada de un producto existente.

**Actor:**

Usuario registrado.

**Criterios de aceptación:**

- El producto deberá existir.
- El sistema deberá mostrar la información registrada del producto.
- El sistema deberá mostrar las existencias actuales del producto.
- Si el producto no existe, el sistema deberá informar al usuario.

---

### RF-011 --- Cambiar estado de producto

**Descripción:**

El sistema deberá permitir que el administrador active o desactive
productos existentes.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El producto deberá existir.
- El administrador deberá poder activar un producto desactivado.
- El administrador deberá poder desactivar un producto activo.
- Un producto desactivado no deberá estar disponible para nuevas
  operaciones que requieran productos activos.
- Un producto reactivado deberá volver a estar disponible para las
  operaciones correspondientes.
- El cambio de estado no deberá eliminar ni modificar las ventas
  relacionadas con el producto.
- El cambio de estado no deberá eliminar ni modificar los movimientos
  de inventario relacionados con el producto.
- El producto deberá continuar disponible para consultas históricas
  independientemente de su estado.

---

## Gestión de inventario

### RF-012 --- Registrar entrada de inventario

**Descripción:**

El sistema deberá permitir que los usuarios autorizados registren
entradas de existencias para productos existentes.

**Actor:**

Usuario autorizado.

**Criterios de aceptación:**

- El producto deberá existir y encontrarse activo.
- La cantidad ingresada deberá ser mayor que cero.
- El sistema deberá aumentar las existencias del producto según la
  cantidad registrada.
- El sistema deberá registrar las existencias anteriores y posteriores
  a la entrada.
- El sistema deberá identificar al usuario responsable de la entrada.
- El sistema deberá registrar la fecha y hora de la operación.
- La entrada deberá quedar registrada en el historial de movimientos
  de inventario.

---

### RF-013 --- Ajustar existencias

**Descripción:**

El sistema deberá permitir que el administrador ajuste las existencias
registradas de un producto cuando exista una diferencia entre la
cantidad registrada y la cantidad real.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El producto deberá existir y encontrarse activo.
- El administrador deberá indicar la cantidad real de existencias.
- El administrador deberá proporcionar el motivo del ajuste.
- El sistema deberá calcular la diferencia entre las existencias
  registradas y las existencias indicadas.
- El sistema deberá registrar las existencias anteriores y posteriores
  al ajuste.
- El sistema deberá identificar al usuario responsable del ajuste.
- El sistema deberá registrar la fecha y hora de la operación.
- El ajuste deberá quedar registrado en el historial de movimientos de
  inventario.
- El ajuste no deberá modificar ni eliminar movimientos históricos
  anteriores.

---

### RF-014 --- Consultar existencias

**Descripción:**

El sistema deberá permitir que los usuarios registrados consulten las
existencias actuales de los productos.

**Actor:**

Usuario registrado.

**Criterios de aceptación:**

- El sistema deberá mostrar las existencias actuales de cada producto.
- El usuario deberá poder consultar las existencias de un producto
  específico.
- La información mostrada deberá corresponder con el estado actual
  registrado en el inventario.

---

### RF-015 --- Consultar historial de movimientos de inventario

**Descripción:**

El sistema deberá permitir que el administrador consulte el historial de
movimientos que hayan modificado las existencias de los productos.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El sistema deberá mostrar los movimientos de inventario registrados.
- Cada movimiento deberá identificar el producto afectado.
- Cada movimiento deberá indicar la cantidad modificada.
- Cada movimiento deberá indicar el tipo de operación que lo originó.
- Cada movimiento deberá identificar al usuario responsable.
- Cada movimiento deberá mostrar la fecha y hora en que ocurrió.
- Cuando el movimiento tenga una operación de origen, el sistema
  deberá permitir identificar dicha operación.
- El administrador deberá poder filtrar los movimientos según los
  criterios definidos por el sistema.

---

### RF-016 --- Consultar detalle de movimiento

**Descripción:**

El sistema deberá permitir que el administrador consulte los detalles de
un movimiento de inventario.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El movimiento deberá existir.
- El sistema deberá mostrar el producto afectado.
- El sistema deberá mostrar las existencias anteriores y posteriores
  al movimiento.
- El sistema deberá mostrar la cantidad modificada.
- El sistema deberá mostrar el tipo y motivo del movimiento.
- El sistema deberá identificar al usuario responsable.
- Cuando corresponda, el sistema deberá permitir consultar la
  operación que originó el movimiento.

---

## Gestión de ventas

### RF-017 --- Registrar venta

**Descripción:**

El sistema deberá permitir que los usuarios autorizados registren ventas
de uno o más productos existentes.

**Actor:**

Usuario autorizado.

**Criterios de aceptación:**

- La venta deberá contener al menos un producto.
- Todos los productos incluidos deberán existir y encontrarse activos.
- Las cantidades vendidas deberán ser mayores que cero.
- El sistema deberá validar que existan suficientes unidades
  disponibles antes de completar la venta.
- El sistema deberá calcular el total de la venta.
- El sistema deberá registrar al usuario responsable de la venta.
- El sistema deberá registrar la fecha y hora de la operación.
- Al completar la venta, el sistema deberá disminuir las existencias
  correspondientes.
- Cada modificación de existencias producida por la venta deberá
  quedar registrada como movimiento de inventario.
- Si la venta no puede completarse, no deberán aplicarse parcialmente
  sus modificaciones de inventario.

---

### RF-018 --- Consultar historial de ventas

**Descripción:**

El sistema deberá permitir que el administrador consulte las ventas
registradas.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El sistema deberá mostrar las ventas registradas.
- Cada venta deberá mostrar información básica como fecha, usuario
  responsable, total y estado.
- El administrador deberá poder filtrar las ventas según los criterios
  definidos por el sistema.
- El administrador deberá poder acceder al detalle de una venta.

---

### RF-019 --- Consultar detalle de venta

**Descripción:**

El sistema deberá permitir que el administrador consulte la información
detallada de una venta.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- La venta deberá existir.
- El sistema deberá mostrar los productos incluidos en la venta.
- El sistema deberá mostrar la cantidad y precio correspondiente a
  cada producto.
- El sistema deberá mostrar el total de la venta.
- El sistema deberá mostrar el usuario responsable.
- El sistema deberá mostrar la fecha y hora de la venta.
- El sistema deberá mostrar el estado de la venta.
- El sistema deberá permitir identificar los movimientos de inventario
  generados por la venta.

---

## Reportes

### RF-020 --- Generar reporte

**Descripción:**

El sistema deberá permitir que el administrador genere reportes de
ventas e inventario.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El administrador deberá poder seleccionar el tipo de reporte.
- El administrador deberá poder definir los parámetros disponibles
  para el reporte.
- El reporte deberá generarse utilizando la información registrada en
  el sistema.
- El sistema deberá identificar el periodo o filtros utilizados para
  generar el reporte.

---

### RF-021 --- Programar reporte

**Descripción:**

El sistema deberá permitir que el administrador programe la generación
automática de reportes.

**Actor:**

Usuario administrador.

**Criterios de aceptación:**

- El administrador deberá poder seleccionar el tipo de reporte.
- El administrador deberá poder establecer la periodicidad de
  generación.
- El sistema deberá generar el reporte automáticamente según la
  programación establecida.
- El administrador deberá poder consultar las programaciones
  existentes.
- El administrador deberá poder modificar o desactivar una
  programación.

---

---

## 4. Requerimientos no funcionales

### Seguridad

#### RNF-001 --- Protección de contraseñas

Las contraseñas de los usuarios no deberán almacenarse en texto plano y
deberán protegerse mediante un mecanismo de hashing diseñado para el
almacenamiento seguro de contraseñas.

---

#### RNF-002 --- Control de acceso

El sistema deberá impedir que los usuarios accedan a funcionalidades
para las cuales no tengan autorización, independientemente de las
restricciones implementadas en la interfaz de usuario.

---

#### RNF-003 --- Protección de comunicaciones

Las comunicaciones entre el cliente y el sistema deberán realizarse
mediante HTTPS en el entorno de producción.

---

### Integridad y consistencia

#### RNF-004 --- Atomicidad de operaciones críticas

Las operaciones que involucren múltiples modificaciones relacionadas
deberán completarse en su totalidad o no producir ningún cambio
persistente.

El registro de una venta y sus correspondientes modificaciones de
inventario deberá considerarse una operación atómica.

---

#### RNF-005 --- Consistencia ante concurrencia

El sistema deberá mantener la consistencia de las existencias cuando
múltiples operaciones intenten modificar simultáneamente el inventario
de un mismo producto.

En ningún caso una operación deberá provocar que las existencias sean
inferiores a las permitidas por las reglas del negocio.

---

### Recuperación

#### RNF-006 --- Respaldo de información

La base de datos deberá contar con un mecanismo de respaldo que permita
recuperar la información ante pérdida o corrupción de datos.

La frecuencia y retención de los respaldos se definirán de acuerdo con
las necesidades operativas del establecimiento.

---

### Rendimiento

#### RNF-007 --- Tiempo de respuesta

Las operaciones habituales del sistema deberán responder dentro de los
tiempos máximos establecidos para la operación normal.

Los valores máximos y las condiciones de carga deberán definirse y
validarse mediante pruebas de rendimiento.

---

### Calidad y mantenibilidad

#### RNF-008 --- Pruebas automatizadas

El sistema deberá contar con pruebas automatizadas para las reglas de
negocio y operaciones críticas.

Como mínimo, deberán contemplarse pruebas para:

- Registro de ventas y cálculo de sus totales.
- Modificación de existencias producida por una venta.
- Validación de existencias disponibles.
- Operaciones concurrentes que modifiquen el inventario.
- Atomicidad entre el registro de una venta y sus modificaciones de
  inventario.
- Control de acceso a funcionalidades restringidas.

Las pruebas deberán poder ejecutarse de forma repetible y sin depender
de modificaciones manuales al entorno.

---

### Seguridad y diagnóstico

#### RNF-009 --- Protección de información sensible

El sistema no deberá exponer contraseñas, credenciales, secretos ni
información técnica sensible mediante respuestas de error o registros de
la aplicación.

---

## 5. Reglas de negocio

### Usuarios

#### RN-001 --- Roles de usuario

Todo usuario deberá tener asignado uno de los roles definidos por el
negocio.

Los roles iniciales serán:

- Administrador.
- Encargado.

---

### Productos e inventario

#### RN-002 --- Identificación única de productos

Cada producto deberá contar con el identificador definido por el negocio
como único.

No podrán existir dos productos activos con el mismo identificador
cuando este deba ser único.

---

#### RN-003 --- Existencias no negativas

Las existencias disponibles de un producto no podrán ser inferiores a
cero.

---

### Ventas

#### RN-004 --- Disponibilidad para venta

La cantidad vendida de un producto no podrá superar sus existencias
disponibles.

---

#### RN-005 --- Precio histórico de venta

El precio aplicado a un producto al momento de realizar una venta deberá
conservarse como parte de dicha venta.

Los cambios posteriores en el precio del producto no deberán modificar
el importe de las ventas realizadas anteriormente.

---

#### RN-006 --- Cálculo del total de venta

El subtotal de cada producto será:

`Subtotal = cantidad × precio unitario`

El total de la venta será la suma de los subtotales de los productos
incluidos.

---

#### RN-007 --- Ventas definitivas

Una vez registrada una venta, esta no podrá ser cancelada ni eliminada.

## 6. Casos de uso

Los siguientes casos de uso documentan los flujos principales o de mayor relevancia del sistema. Las operaciones simples de consulta y mantenimiento se encuentran especificadas mediante sus requerimientos funcionales y criterios de aceptación.

---

### CU-001 — Iniciar sesión

**Actor:**
Usuario registrado.

**Objetivo:**
Acceder al sistema para utilizar las funcionalidades correspondientes a su rol.

**Requisitos relacionados:**

- RF-001 — Inicio de sesión.
- RN-001 — Roles de usuario.

**Precondiciones:**

- El usuario debe estar registrado en el sistema.
- El usuario debe encontrarse activo.

**Flujo principal:**

1. El usuario ingresa su usuario y contraseña.
2. El sistema valida las credenciales ingresadas.
3. El sistema verifica que el usuario se encuentre activo.
4. El sistema inicia la sesión.
5. El sistema permite al usuario acceder a las funcionalidades correspondientes a su rol.

**Flujos alternativos:**

**A1 — Credenciales incorrectas**

1. En el paso 2, las credenciales ingresadas no son válidas.
2. El sistema rechaza el inicio de sesión.
3. El sistema informa que las credenciales son incorrectas sin especificar cuál de ellas es inválida.
4. El usuario permanece sin autenticar.

**A2 — Usuario desactivado**

1. En el paso 3, el usuario se encuentra desactivado.
2. El sistema rechaza el inicio de sesión.
3. El usuario permanece sin autenticar.

**Postcondiciones:**

- El usuario queda autenticado.
- El usuario puede acceder a las funcionalidades permitidas por su rol.

---

### CU-002 — Registrar entrada de inventario

**Actor:**
Usuario autorizado.

**Objetivo:**
Registrar la entrada de nuevas existencias de un producto.

**Requisitos relacionados:**

- RF-012 — Registrar entrada de inventario.
- RN-003 — Existencias no negativas.

**Precondiciones:**

- El usuario debe estar autenticado.
- El usuario debe contar con autorización para registrar entradas.
- El producto debe existir y encontrarse activo.

**Flujo principal:**

1. El usuario inicia el registro de una entrada de inventario.
2. El usuario selecciona el producto.
3. El sistema muestra la información y las existencias actuales del producto.
4. El usuario indica la cantidad de unidades recibidas.
5. El usuario confirma la entrada.
6. El sistema valida los datos proporcionados.
7. El sistema aumenta las existencias del producto.
8. El sistema registra las existencias anteriores y posteriores.
9. El sistema registra el movimiento de inventario con el usuario responsable y la fecha y hora de la operación.
10. El sistema informa que la entrada fue registrada correctamente.

**Flujos alternativos:**

**A1 — Cantidad inválida**

1. En el paso 6, la cantidad indicada es menor o igual a cero.
2. El sistema informa que la cantidad no es válida.
3. La entrada no se registra.

**A2 — Producto no disponible**

1. El producto seleccionado no existe o se encuentra desactivado.
2. El sistema impide registrar la entrada.
3. La entrada no modifica las existencias.

**Postcondiciones:**

- Las existencias del producto quedan incrementadas.
- La entrada queda registrada en el historial de movimientos.
- El movimiento queda asociado al usuario responsable.

---

### CU-003 — Ajustar existencias

**Actor:**
Administrador.

**Objetivo:**
Corregir las existencias registradas cuando exista una diferencia con las existencias reales.

**Requisitos relacionados:**

- RF-013 — Ajustar existencias.
- RN-003 — Existencias no negativas.

**Precondiciones:**

- El administrador debe estar autenticado.
- El producto debe existir y encontrarse activo.

**Flujo principal:**

1. El administrador selecciona el producto que desea ajustar.
2. El sistema muestra las existencias actualmente registradas.
3. El administrador indica la cantidad real encontrada.
4. El administrador proporciona el motivo del ajuste.
5. El administrador confirma el ajuste.
6. El sistema valida los datos proporcionados.
7. El sistema calcula la diferencia entre las existencias registradas y las existencias reales.
8. El sistema actualiza las existencias.
9. El sistema registra las existencias anteriores y posteriores al ajuste.
10. El sistema registra el movimiento, motivo, usuario responsable y fecha y hora.
11. El sistema informa que el ajuste fue realizado correctamente.

**Flujos alternativos:**

**A1 — Cantidad no permitida**

1. En el paso 6, la cantidad indicada incumple las reglas de inventario.
2. El sistema rechaza el ajuste.
3. Las existencias permanecen sin cambios.

**A2 — Motivo no proporcionado**

1. En el paso 6, no se proporcionó un motivo.
2. El sistema solicita al administrador indicar el motivo.
3. El ajuste no se realiza hasta proporcionar la información requerida.

**Postcondiciones:**

- Las existencias reflejan la cantidad indicada en el ajuste.
- El ajuste queda registrado en el historial.
- Los movimientos históricos anteriores permanecen sin modificaciones.

---

### CU-004 — Registrar venta

**Actor:**
Usuario autorizado.

**Objetivo:**
Registrar la venta de uno o más productos y actualizar las existencias correspondientes.

**Requisitos relacionados:**

- RF-017 — Registrar venta.
- RN-003 — Existencias no negativas.
- RN-004 — Disponibilidad para venta.
- RN-005 — Precio histórico de venta.
- RN-006 — Cálculo del total de venta.
- RN-007 — Ventas definitivas.

**Precondiciones:**

- El usuario debe estar autenticado.
- El usuario debe contar con autorización para registrar ventas.

**Flujo principal:**

1. El usuario inicia el registro de una venta.
2. El usuario selecciona un producto.
3. El sistema muestra la información necesaria del producto.
4. El usuario indica la cantidad que desea vender.
5. El sistema agrega el producto a la venta.
6. El usuario repite el proceso para los demás productos que desea incluir.
7. El sistema calcula los subtotales y el total de la venta.
8. El usuario confirma la venta.
9. El sistema valida que los productos se encuentren activos y que existan suficientes unidades disponibles.
10. El sistema registra la venta y los precios aplicados.
11. El sistema disminuye las existencias correspondientes.
12. El sistema registra los movimientos de inventario generados por la venta.
13. El sistema asocia la venta y los movimientos con el usuario responsable y la fecha y hora.
14. El sistema informa que la venta fue registrada correctamente.

**Flujos alternativos:**

**A1 — Existencias insuficientes**

1. En el paso 9, uno o más productos no cuentan con existencias suficientes.
2. El sistema informa que la venta no puede completarse.
3. La venta no se registra.
4. No se aplican modificaciones parciales al inventario.

**A2 — Producto no disponible**

1. En el paso 9, uno de los productos se encuentra desactivado o ya no está disponible.
2. El sistema informa que el producto no puede venderse.
3. La venta no se completa hasta corregir su contenido.

**A3 — Datos de venta inválidos**

1. El sistema detecta una cantidad inválida u otro dato requerido incorrecto.
2. El sistema informa el problema.
3. La venta no se registra hasta corregir los datos.

**Postcondiciones:**

- La venta queda registrada de forma definitiva.
- Los precios aplicados quedan conservados como parte de la venta.
- Las existencias quedan actualizadas.
- Los movimientos de inventario correspondientes quedan registrados.
- La venta queda asociada al usuario responsable.

---

### CU-005 — Programar reporte

**Actor:**
Administrador.

**Objetivo:**
Configurar la generación automática y periódica de un reporte.

**Requisitos relacionados:**

- RF-021 — Programar reporte.

**Precondiciones:**

- El administrador debe estar autenticado.
- El administrador debe contar con autorización para administrar reportes.

**Flujo principal:**

1. El administrador inicia la creación de una programación de reporte.
2. El administrador selecciona el tipo de reporte.
3. El administrador establece los parámetros disponibles.
4. El administrador establece la periodicidad de generación.
5. El administrador confirma la programación.
6. El sistema valida la configuración proporcionada.
7. El sistema registra la programación.
8. Al cumplirse la periodicidad establecida, el sistema genera automáticamente el reporte correspondiente.

**Flujos alternativos:**

**A1 — Configuración inválida**

1. En el paso 6, el sistema detecta que la configuración no es válida o está incompleta.
2. El sistema informa los datos que deben corregirse.
3. La programación no se registra hasta que la información sea válida.

**A2 — Modificar programación**

1. El administrador selecciona una programación existente.
2. El administrador modifica su configuración.
3. El sistema valida los cambios.
4. El sistema actualiza la programación.

**A3 — Desactivar programación**

1. El administrador selecciona una programación existente.
2. El administrador solicita su desactivación.
3. El sistema desactiva la programación.
4. El sistema deja de generar automáticamente el reporte según dicha programación.

**Postcondiciones:**

- La programación queda registrada y activa.
- El sistema generará el reporte según la configuración establecida mientras la programación permanezca activa.

---

## 7. Modelo de dominio

### 7.1 Entidades principales

#### User

**Responsabilidad:** Representa a un encargado de la tienda, ya sea administrador o trabajador.

**Propiedades principales:**

- Rol
- Nombre
- Está activo

**Reglas:**

- Todo usuario debe tener asignado un rol válido.
- Un usuario desactivado no puede realizar nuevas operaciones en el sistema.

**Comportamientos:**

- Activar.
- Desactivar.
- Cambiar rol.

#### Product

**Responsabilidad:** Representa un producto que la tienda ofrece para su venta y del cual se controlan sus existencias.

**Propiedades principales:**

- Nombre
- Precio por unidad
- Existencias
- Está activo

**Reglas:**

- Las existencias no pueden ser inferiores a cero.
- La cantidad utilizada para incrementar o disminuir existencias debe ser mayor a cero.

**Comportamientos:**

- Incrementar existencias.
- Disminuir existencias.
- Cambiar precio.
- Activar.
- Desactivar.

#### Sale

**Tipo:** Entidad

**Responsabilidad:** Representa una venta realizada en la tienda y agrupa los productos, cantidades y precios aplicados en dicha operación.

**Propiedades principales:**

- Productos vendidos (`SaleItem`).
- Total.
- Usuario responsable.
- Fecha de realización.

**Reglas:**

- Una venta debe contener al menos un producto.
- El total de la venta corresponde a la suma de los subtotales de sus productos.
- El precio aplicado a cada producto debe conservarse como parte de la venta.
- Una vez registrada, una venta no puede ser cancelada ni eliminada.

**Comportamientos:**

- Agregar producto a la venta.
- Calcular total.

#### SaleItem

**Tipo:** Value Object

**Responsabilidad:** Representa un producto incluido en una venta junto con la cantidad vendida y el precio aplicado en ese momento.

**Propiedades principales:**

- Producto.
- Cantidad.
- Precio unitario.
- Subtotal.

**Reglas:**

- La cantidad debe ser mayor a cero.
- El precio unitario corresponde al precio aplicado al momento de realizar la venta.
- El subtotal corresponde a la cantidad multiplicada por el precio unitario.

**Comportamientos:**

- Calcular subtotal.

#### StockMovement

**Tipo:** Entidad

**Responsabilidad:** Representa un cambio ocurrido en las existencias de un producto y conserva la información necesaria para conocer su origen y mantener la trazabilidad del inventario.

**Propiedades principales:**

- Producto.
- Tipo de movimiento.
- Cantidad.
- Existencias anteriores.
- Existencias posteriores.
- Usuario responsable.
- Fecha de realización.
- Motivo, cuando corresponda.

**Reglas:**

- Un movimiento debe representar un cambio válido en las existencias.
- Las existencias posteriores no pueden ser inferiores a cero.
- Un movimiento registrado no debe modificarse ni eliminarse.
- Los movimientos originados por ajustes deben conservar el motivo del ajuste.

**Comportamientos:**

- No se identifican comportamientos que modifiquen el movimiento una vez creado, ya que representa un registro histórico.

---

### 7.2 Relaciones

```mermaid
classDiagram
    class Sale {
        <<Aggregate Root>>
        decimal total
        DateTime date

        AddItem()
        CalculateTotal()
    }

    class SaleItem {
        <<Value Object>>
        int quantity
        decimal unitPrice
        decimal subtotal

        CalculateSubtotal()
    }

    class StockMovement {
        <<Entity>>
        MovementType type
        int previousStock
        int newStock
        string reason
        DateTime date
    }

    class User {
        <<Entity>>
        Role role
        string name
        bool isActive

        Activate()
        Deactivate()
        ChangeRole()
    }

    class Product {
        <<Entity>>
        string name
        decimal unitPrice
        int stock
        bool isActive

        AddStock(quantity)
        DecreaseStock(quantity)
        ChangePrice(price)
        Activate()
        Deactivate()
    }

    User --> Sale : realiza
    Sale *-- SaleItem : contiene
    SaleItem --> Product : corresponde a
    Sale --> StockMovement : genera
    StockMovement --> Product : afecta
    User --> StockMovement : responsable
```

---

## 8. Modelo de datos

### 8.1 Tablas principales

| Tabla               | Descripción                                                                                                                                |
| ------------------- | ------------------------------------------------------------------------------------------------------------------------------------------- |
| `users`           | Almacena los usuarios que pueden acceder al sistema, incluyendo su información, rol y estado.                                              |
| `products`        | Almacena los productos registrados, su precio actual, existencias y estado.                                                                 |
| `sales`           | Almacena las ventas realizadas, incluyendo el folio, total, fecha y usuario responsable.                                                    |
| `sale_items`      | Almacena el detalle de los productos incluidos en cada venta, conservando la cantidad y el precio unitario aplicado al momento de la venta. |
| `stock_movements` | Almacena el historial de cambios en las existencias de los productos, incluyendo entradas, salidas por venta y ajustes de inventario.       |

### 8.2 Diagrama ER

```mermaid
erDiagram
    direction TB

    USERS {
        bigint id PK
        varchar name
        varchar role
        boolean is_active
    }

    PRODUCTS {
        bigint id PK
        varchar name
        decimal unit_price
        int stock
        boolean is_active
    }

    SALES {
        uuid id PK
        varchar folio UK
        bigint user_id FK
        decimal total
        timestamp created_at
    }

    SALE_ITEMS {
        uuid sale_id PK, FK
        bigint product_id PK, FK
        int quantity
        decimal unit_price
        decimal subtotal
    }

    STOCK_MOVEMENTS {
        uuid id PK
        bigint product_id FK
        bigint user_id FK
        uuid sale_id FK
        varchar movement_type
        int previous_stock
        int new_stock
        varchar reason
        timestamp created_at
    }

    USERS ||--o{ SALES : realiza
    USERS ||--o{ STOCK_MOVEMENTS : registra

    PRODUCTS ||--o{ SALE_ITEMS : aparece_en
    PRODUCTS ||--o{ STOCK_MOVEMENTS : tiene

    SALES ||--|{ SALE_ITEMS : contiene
    SALES o|--|{ STOCK_MOVEMENTS : genera
```

### 8.3 Consideraciones

#### Estrategia de eliminación

Las ventas y movimientos de inventario no pueden ser eliminados ni desactivados.

Las entidades no podran ser eliminadas, solo desactivadas para no interferir con su historial.

#### Concurrencia

Las operaciones que modifican las existencias deben evitar que operaciones concurrentes produzcan existencias negativas o inconsistentes.

#### Índices

Los índices serán definidos de acuerdo con el performance de consultas y filtros utilizados por el sistema.

---

## 9. Arquitectura

### 9.1 Arquitectura seleccionada

**Estilo:** Clean Architecture.

**Patrones utilizados:** Repository y Dependency Injection.

### 9.2 Componentes principales

| Componente               | Responsabilidad                                                                                                                                          |
| ------------------------ | -------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **API**            | Exponer endpoints HTTP, recibir solicitudes, validar su formato y devolver respuestas.                                                                   |
| **Application**    | Implementar los casos de uso, coordinar las operaciones del dominio y definir los contratos necesarios para acceder a servicios externos o persistencia. |
| **Domain**         | Contener las entidades, reglas de negocio, comportamientos e invariantes del sistema.                                                                    |
| **Infrastructure** | Implementar el acceso a datos, repositorios y demás integraciones técnicas mediante EF Core y PostgreSQL.                                              |

### 9.3 Dependencias

* Domain no dependerá de las demás capas.
* Application dependerá de Domain.
* Infrastructure dependerá de Application y Domain.
* API dependerá de Application y utilizará Infrastructure para configurar las implementaciones mediante inyección de dependencias.

### 9.4 Decisiones Arquitectonicas

Las decisiones que requieran justificar alternativas y consecuencias se documentarán mediante Architecture Decision Records (ADR).

### 9.5 Diagrama de arquitectura

Los diagramas C4 del sistema se encuentran en [`docs/architecture/`](architecture/). Cada diagrama incluye una leyenda para identificar sus elementos.

#### Contexto del sistema

![Diagrama de contexto del sistema](architecture/SystemContext-dark.svg)

[Abrir diagrama de contexto](architecture/SystemContext-dark.svg) · [Abrir leyenda](architecture/SystemContext-dark-key.svg)

#### Contenedores

![Diagrama de contenedores](architecture/Containers-dark.svg)

[Abrir diagrama de contenedores](architecture/Containers-dark.svg) · [Abrir leyenda](architecture/Containers-dark-key.svg)

#### Componentes del backend

![Diagrama de componentes del backend](architecture/BackendComponents-dark.svg)

[Abrir diagrama de componentes](architecture/BackendComponents-dark.svg) · [Abrir leyenda](architecture/BackendComponents-dark-key.svg)

---

## 10. Stack tecnológico

  Área            Tecnología       Versión

---

  Backend         \[Tecnología\]   \[Versión\]
  Frontend        \[Tecnología\]   \[Versión\]
  Base de datos   \[Tecnología\]   \[Versión\]
  ORM             \[Tecnología\]   \[Versión\]
  Testing         \[Tecnología\]   \[Versión\]

Las decisiones tecnológicas relevantes deberán justificarse mediante
ADRs.

---

## 11. Seguridad

### Autenticación

\[Estrategia utilizada.\]

##### Autorización

\[Estrategia utilizada.\]

### Consideraciones

- Manejo de credenciales
- Manejo de secretos
- Validación de entrada
- Autorización
- CORS
- Rate limiting
- Auditoría

Documentar únicamente las medidas que realmente implemente el proyecto.

---

## 12. Concurrencia y consistencia

### Recursos críticos

\[Datos que pueden recibir modificaciones concurrentes.\]

### Estrategia

\[Optimistic concurrency / locking / operaciones atómicas / etc.\]

### Transacciones

\[Operaciones que deben ejecutarse de manera atómica.\]

---

## 13. Manejo de errores

  Error          Respuesta

---

  Validation     400
  Unauthorized   401
  Forbidden      403
  Not Found      404
  Conflict       409
  Unexpected     500

\[Agregar convenciones adicionales.\]

---

## 14. Testing

### Unit Tests

- \[Qué se probará\]

### Integration Tests

- \[Qué se probará\]

### End-to-End Tests

- \[Qué se probará\]

---

## 15. Infraestructura y deployment

### Ambientes

- Development
- Testing
- Production

### Deployment

\[Descripción o enlace al diagrama de deployment.\]

### Contenedores

\[Docker / Docker Compose / etc.\]

---

## 16. CI/CD

```text
Commit / Pull Request
        ↓
      Build
        ↓
      Tests
        ↓
   Validation
        ↓
     Deploy
```

\[Describir pipeline real.\]

---

## 17. Decisiones arquitectónicas

Las decisiones importantes se encuentran en:

```text
docs/adr/
```

  ADR       Decisión       Estado

---

  ADR-001   \[Decisión\]   Accepted
  ADR-002   \[Decisión\]   Accepted

---

## 18. Roadmap

### MVP

- [ ] \[Funcionalidad\]
- [ ] \[Funcionalidad\]
- [ ] \[Funcionalidad\]

### Posterior al MVP

- [ ] \[Funcionalidad\]
- [ ] \[Funcionalidad\]

---

## 19. Deuda técnica

  ID       Descripción       Prioridad   Estado

---

  TD-001   \[Descripción\]   Media       Pendiente

---

## 20. Referencias

- \[Diagramas\]
- \[Documentación externa\]
- \[Especificaciones\]
- \[ADRs relacionados\]
