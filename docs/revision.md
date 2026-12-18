# Revisión de código: sistemaPackingv2

- **Fecha:** 2026-12-14
- **Rama:** `modulo-bins-guias`, con el código sin commitear de la integración de Bins y Guías.
- **Alcance:** todos los `.vb` del proyecto, excepto los `*.Designer.vb`, que solo se consultaron para ver cómo se conectan los controles.
- **Sin cambios:** esta revisión no modifica código.

## Fuente del esquema

No existe `docs\esquema.sql`. Como referencia se usó la **estructura** (CREATE TABLE y CREATE VIEW) del volcado `systempacking.sql` de la raíz del repositorio, generado con phpMyAdmin el 14-12-2026. De ese archivo no se leyeron los datos.

Estado de la base según el volcado:

| Script de la entrega | ¿Aplicado en el volcado? |
|---|---|
| `01_script_bd.sql`: `contenedores_composicion`, `movimientos_fruta`, `kilos_movimiento`, columnas de mezcla | **Sí** |
| `02_script_guias.sql`: `contenedores.procesos_id`, `tipos_salidas`, `guias_despacho*`, estado 18 y movimiento 16 | **No** |
| `03_trigger_composicion.sql` (triggers) | No se puede saber: el volcado no incluye triggers |

## Método

- **Inventario por método:** se registró en cada método si escribe, si usa transacción, si llama a Abrir/Cerrar y si tiene `Finally`.
- **Concatenación:** se buscaron consultas SQL construidas con `&`, con interpolación `$"..."` o con `String.Format`.
- **Esquema:** se cruzaron tablas y columnas (con alias, columnas de INSERT y UPDATE, y columnas sin alias en consultas de una sola tabla) contra el volcado. Para las tablas de guías se usó además `02_script_guias.sql`.
- **Eventos:** se revisaron `AddHandler`/`RemoveHandler` frente a las cláusulas `Handles`, los temporizadores y la forma en que se reemplazan las pantallas.
- **Verificación:** cada hallazgo se confirmó leyendo el código. Los falsos positivos de las búsquedas automáticas se descartaron.

**Alcance de cada pantalla.** Se marca como *(inalcanzable)* toda pantalla que no se abre desde `Form1` ni desde otra pantalla alcanzable. Son: `ucDespachoServicio`, que arrastra a `ucCrearOrdenDespachoServicio`; `ucTarjado`, `ucTarjadoPesaje`, `ucConfirmacionPesaje`, `ucNuevoDespacho`, `ucPesajePalletsDespacho`, `ucProcesoEstadoPaletizado`, `ucMostrarProcesoCalibrado` y `ucDespachoValidacion`. Sus fallos existen, pero hoy no afectan al usuario.

---

## Resumen

| # | Gravedad | Categoría | Hallazgo |
|---|---|---|---|
| 1 | 🔴 Crítica | Esquema | `contenedores.procesos_id` y las tablas de guías no existen en la base: ubicar bins (calibrado y reproceso) falla siempre |
| 2 | 🔴 Crítica | Valores fijos | La cadena de conexión con credenciales está en el código y en el historial de git |
| 3 | 🟠 Alta | Transacciones | `Rollback()` después de `Commit()`: errores falsos, excepciones no controladas y reintentos que duplican datos |
| 4 | 🟠 Alta | Transacciones / valores fijos | Registrar un bin de calibrado o reproceso hace dos INSERT sin transacción y puede tomar un `LAST_INSERT_ID()` ajeno |
| 5 | 🟠 Alta | Eventos / navegación | `ucUbicacion` reemplaza a su contenedor: anida pantallas y en reproceso vuelve a la pantalla equivocada |
| 6 | 🟠 Alta | Valores fijos | No hay sesión de usuario: `users_id = 1` en toda la auditoría, guías incluidas |
| 7 | 🟠 Alta | Eventos / consultas | `ucCrearOrdenDespacho`: `ValueMember = "a.personas_id"` lanza una excepción y deja el combo sin su evento |
| 8 | 🟡 Media | Eventos | Las pantallas se reemplazan sin `Dispose`: los temporizadores de báscula de 100 ms se acumulan |
| 9 | 🟡 Media | Valores fijos | Ids de estados, ubicaciones y movimientos repetidos como números mágicos |
| 10 | 🟡 Media | Esquema | Consultas rotas en pantallas inalcanzables (`despachos_contenedores`, columnas inexistentes) |
| 11 | 🟡 Media | Consultas | `JOIN procesos_recepciones` sin filtro de estado: filas duplicadas |
| 12 | 🟢 Baja | SQL por concatenación | 9 consultas concatenan enteros (sin inyección explotable) y 6 filtros `DataTable.Select` concatenan valores, 2 de ellos texto del usuario |
| 13 | 🟢 Baja | Abrir/Cerrar | `Cerrar()` fuera de `Finally` o ausente |
| 14 | 🟢 Baja | Transacciones | Validar y luego escribir sin transacción (cerrar o eliminar una recepción) |
| 15 | 🟢 Baja | Eventos | `RemoveHandler`/`AddHandler` sin `Try/Finally`; `SelectedIndexChanged` en cascada |
| 16 | 🟢 Baja | Conexión | Helpers de `ConexionBD` con comportamiento inconsistente |

Lo que se revisó y **no** presenta problemas está al final, en la sección «Verificado sin hallazgos».

---

## 🔴 Críticos

### 1. El esquema de la base no tiene `contenedores.procesos_id` ni las tablas de guías

**Dónde:**
- `sistemaPackingv2/ucUbicacion.vb:161`: `UPDATE contenedores SET ... procesos_id = @proc`, en `btnGuardar_Click`.
- `sistemaPackingv2/ServicioGuias.vb`: todas las consultas usan `guias_despacho`, `guias_despacho_bins`, `guias_despacho_recepciones` y `tipos_salidas`.

**Problema:**
- El parche de integración (sección 4.2 de `INTEGRACION.md`) agrega `procesos_id` al UPDATE que ubica los bins.
- Esa columna la crea `02_script_guias.sql`, que todavía no está aplicado.
- `ucUbicacion` se usa tanto en **calibrado** (`ucCalibradoPesaje`) como en **reproceso** (`ucReprocesoCalibradoPesaje`).

**Efecto:**
- Hoy **toda ubicación de bins falla** con `Unknown column 'procesos_id'` y la transacción se revierte.
- La pantalla «Guía Despacho» falla al cargar porque no existe `tipos_salidas`.

**Acción:** ejecutar `02_script_guias.sql` **antes** de desplegar este código. Se recomienda también el script 03, porque sin los triggers los bins de servicio no reciben composición. Después de ejecutarlos, el cruce contra el script 02 no encontró columnas inexistentes en `ServicioGuias.vb`, `ServicioMovimientos.vb` ni `RepositorioBins.vb`.

### 2. Cadena de conexión con credenciales en el código fuente

**Dónde:** `sistemaPackingv2/ConexionBD.vb:6-8`. El valor no se reproduce aquí.

**Problema:**
- La cadena está escrita como constante en el código.
- La versión anterior está en el historial de git (commit `619817c` y anteriores).
- La versión nueva, sin commitear, deja la anterior comentada en la línea 6, de modo que ambas quedarían en el siguiente commit.
- Cualquier persona con acceso al repositorio o al ejecutable, que se puede descompilar, obtiene usuario y contraseña de la base.

**Acción:**
- Mover la cadena a `App.config` o a una configuración por usuario, fuera del control de versiones.
- **Rotar la contraseña**, porque la actual ya está expuesta en el historial.
- Usar en la aplicación un usuario de MySQL con permisos mínimos, no `root`.

---

## 🟠 Altos

### 3. `Rollback()` después de `Commit()`

**Patrón:** el bloque `Try` hace `Commit()` y después sigue trabajando: imprime, recarga combos, dispara eventos o muestra mensajes. Si eso falla, el `Catch` llama a `Rollback()` sobre una transacción ya confirmada. MySql.Data responde con `InvalidOperationException` («Transaction has already been committed or is not pending»).

**Efecto:**
- **Mensaje falso:** el usuario ve «Error al guardar. Se cancelaron los cambios», pero los datos sí quedaron guardados. Si reintenta, **duplica** pallets, contenedores o historial.
- **Excepción no controlada:** si el `Rollback` está en el `Catch` exterior, la excepción escapa del manejador del botón y aparece el diálogo de error de WinForms.

**Casos más expuestos** (hacen trabajo que puede fallar después del `Commit`):

| Archivo | Commit | Rollback | Trabajo después del Commit |
|---|---|---|---|
| `ucUbicacion.vb` | 227 | 248 | **Impresión de tickets**, `CargarUbicaciones`, evento, reemplazo de pantalla |
| `ucPallet.vb` | 188 | 219 | **Impresión directa** `printDoc.Print()` (impresora apagada = pallet duplicado al reintentar) |
| `ucUbicacionPalletsDespacho.vb` | 175 | 183 | Recarga y evento `LoteGuardadoExitosamente` |
| `ucResumen.vb` | 310 | 314/317 | `FinalizarProceso(...)` |
| `ucNuevaRecepcion.vb` | 107 | 122 | Acceso a `Form1` y navegación |
| `ucNuevoProceso.vb` | 166 | 177 | Acceso a `Form1` y navegación |
| `ucProcesoEstado.vb` | 121, 225 | 130, 232 | `LimpiarVariablesGlobales`, recarga |
| `ucCaja.vb` | 397 | 425 | 7 sentencias de interfaz |
| `ucProcesoRegistro.vb`, `ucProcesoPaletizado.vb` | 171, 160 | 184, 173 | Actualización de interfaz |
| `ucEditarProceso.vb` | 105, 153 | 113, 160 | Recargas |
| `ucCrearOrden.vb`, `ucCrearOrdenDespacho.vb` | 459, 457 | 469, 467 | `ActualizarGrid` (consulta) |
| `ucOrdenRepesajeActualizar.vb`, `ucOrdenDespachoRepesajeActualizar.vb` | 236, 231 | 243, 237 | `RaiseEvent SolicitarGuardadoFinal` |
| `ucReprocesoEstado.vb`, `ucDashboardDespacho.vb`, `ucProcesoPallet.vb` | varias | — | `MessageBox` y recarga (riesgo bajo) |

En `ServicioGuias.vb` y `ServicioMovimientos.vb` lo único que hay después del `Commit` es un `Return`, así que no hay riesgo.

**Acción:**
- Dentro del `Try` de la transacción dejar solo el trabajo de base de datos.
- Mover impresión, recargas y eventos a después del `End Try`, o protegerlos con su propio `Try`.
- Como alternativa, guardar un indicador `confirmado = True` después del `Commit` y llamar a `Rollback` solo si es `False`.

### 4. Registro de bin en calibrado y reproceso: dos INSERT sin transacción y `LAST_INSERT_ID()` posiblemente ajeno

**Dónde:** `sistemaPackingv2/ucProcesoCalibrado.vb:333` y `sistemaPackingv2/ucReprocesoCalibrado.vb:360`, ambos en `btnRegistrar_Click`.

**Problemas:**
1. **Sin transacción.** Hace `INSERT INTO contenedores ... SELECT ... LIMIT 1` y después `INSERT INTO contenedores_historial` sin transacción. Si el segundo falla, queda un contenedor sin historial.
2. **Id equivocado.** Si el `INSERT ... SELECT` no encuentra filas (el producto o la variedad elegidos no están en las recepciones del proceso), no inserta nada. Aun así, `SELECT LAST_INSERT_ID()` devuelve el **último id insertado en esa sesión**, que puede ser de otra operación porque la conexión es compartida y viene del pool. El chequeo `nuevoIdContenedor > 0` (líneas 382 y 411) no lo detecta, así que se escribe historial e **imprime un ticket con el id de otro contenedor**.
3. **Valores fijos en el SQL:** usuario `1`, ubicación `3` y estado `4` (líneas 356, 373, 384 y 402).

**Acción:**
- Envolver ambos INSERT en una transacción.
- Usar `cmd.LastInsertedId` después de `ExecuteNonQuery` y comprobar antes que las filas afectadas sean `> 0`.

### 5. `ucUbicacion` reemplaza a su contenedor después de guardar

**Dónde:** `sistemaPackingv2/ucUbicacion.vb:238-245`.

```vb
Dim panelPadre As Control = Me.Parent
panelPadre.Controls.Clear()
panelPadre.Controls.Add(New ucCalibradoPesaje())
```

**Problema:** el `Parent` de `ucUbicacion` no es el panel de `Form1`, sino el propio `ucCalibradoPesaje` (o el `ucReprocesoCalibradoPesaje`), según `ucCalibradoPesaje.Designer.vb:82` y `ucReprocesoCalibradoPesaje.vb:49`.

**Efecto:**
- **En calibrado:** cada lote guardado mete un `ucCalibradoPesaje` nuevo *dentro* del anterior. Las instancias se anidan y nunca se liberan, y el `ucPesaje` de cada una conserva su temporizador (ver el hallazgo 8).
- **En reproceso:** después de guardar, la pantalla de reproceso se reemplaza por la de **calibrado**. El operador queda en otro flujo sin haberlo elegido.
- **Evento sin uso:** nadie escucha `LoteGuardadoExitosamente` en `ucCalibradoPesaje` ni en `ucReprocesoCalibradoPesaje`, aunque el evento se dispara antes de este reemplazo.

**Acción:** que `ucUbicacion` solo dispare `LoteGuardadoExitosamente` y que el control dueño (calibrado o reproceso) decida cómo reiniciarse. Por ejemplo, con `GestionarPasos(...Busqueda)` o con `Form1.NavegarA(...)`, que ya existe y hace `Dispose`.

### 6. No hay sesión de usuario: `users_id = 1` en todo el sistema

La aplicación no tiene inicio de sesión. Toda la auditoría (`users_id`, `users_id_registro`) queda con el usuario 1.

| Dónde | Forma |
|---|---|
| `Modelos.vb:26` | `UsuarioActualId As Integer = 1`. Lo usan `ucBinActivo`, para repesar, traspasar y cambiar ubicación, y `ucGuiaDespacho`, para crear, agregar bins, **emitir y anular guías** |
| `ucUbicacion.vb:155`, `ucUbicacionPallets.vb:113`, `ucUbicacionPalletsDespacho.vb:111`, `ucPallet.vb:133`, `ucCaja.vb:303`, `ucProcesoPallet.vb:89`, `ucDashboardDespacho.vb:93`, `ucNuevoDespacho.vb:86`, `ucOrdenDespachoRepesajeActualizar.vb:170` | `Dim idUsuario As Integer = 1` |
| `ucNuevaRecepcion.vb:96`, `ucNuevoProceso.vb:135`, `ucProcesoCalibrado.vb:356,373`, `ucReprocesoCalibrado.vb:384,402`, `ucOrdenRepesajeActualizar.vb:197,208,218` | Literal `1` dentro del SQL |

**Efecto:** no se puede saber quién emitió o anuló una guía de despacho, quién repesó un bin ni quién registró una merma.

**Acción:**
- Crear una sesión con inicio de sesión. La tabla `users` ya existe.
- Exponer una sola propiedad, por ejemplo `Sesion.UsuarioId`, y reemplazar todas las apariciones anteriores.
- Mientras no exista el inicio de sesión, al menos centralizar todo en `ConfigBins.UsuarioActualId`.

### 7. `ucCrearOrdenDespacho`: `ValueMember` inválido

**Dónde:** `sistemaPackingv2/ucCrearOrdenDespacho.vb:81`, y lo mismo en `ucCrearOrdenDespachoServicio.vb:80` *(inalcanzable)*.

**Problema:**
- `cmbPersona.ValueMember = "a.personas_id"`, pero la columna del `DataTable` se llama `personas_id`, sin el alias. WinForms lanza `ArgumentException` («Cannot bind to the new value member»).
- La línea 77 ya ejecutó `RemoveHandler cmbPersona.SelectedIndexChanged`, y el `AddHandler` de la línea 84 nunca llega a ejecutarse.

**Efecto:**
- La pantalla, que se abre desde `ucDashboardDespacho`, muestra «Error al cargar clientes».
- El combo queda **sin su manejador**: elegir un cliente no carga sus recepciones.

**Problema adicional:** `SELECT DISTINCT a.personas_id, p.nombre, a.recepciones_id` repite el mismo cliente una vez por cada recepción.

---

## 🟡 Medios

### 8. Pantallas reemplazadas sin `Dispose`: temporizadores que se acumulan

**Problema:**
- Los botones del menú de `Form1` (21 casos, por ejemplo en las líneas 213, 240 y 263) hacen `pnlContenedor.Controls.Clear()` y agregan una instancia nueva.
- La pantalla anterior **no se libera**, aunque `Form1.NavegarA`, que sí llama a `Dispose`, existe en la línea 280 y no se usa.
- `ucPesaje` y `ucPesajeBloque` inician un `Timer` de 100 ms en `Load` y solo lo detienen en `VisibleChanged`.
- Un control quitado con `Controls.Clear()` conserva `Visible = True`, así que no recibe `VisibleChanged` y **su temporizador sigue corriendo**.
- Cada vez que se entra a recepción, calibrado o repesaje queda un temporizador más. Se suman las instancias anidadas del hallazgo 5.

**Efecto:**
- **Lo que no ocurre:** el `Tick` solo actualiza etiquetas (`ucPesaje.vb:209`), así que no hay capturas duplicadas de peso.
- **Lo que sí ocurre:** consumo creciente de CPU y memoria. Además, las pantallas que se suscriben a eventos de controles hijos (`AddHandler controlPesajeUnico.ContenedorProcesado`, etc.) siguen vivas mientras no se liberen.

**Acción:** usar `NavegarA` en todos los botones del menú.

### 9. Ids de estados, ubicaciones y movimientos repetidos como números mágicos

**Ejemplos:**
- Ubicación `3` y estado `4` al crear un bin de calibrado (`ucProcesoCalibrado.vb:356`).
- Estado `6` al ubicar (`ucUbicacion.vb:161`).
- Historial con ubicación `4` y estado `5` (`ucUbicacion.vb:165`).
- `CASE WHEN @ubicacionId IN(5,6) THEN 6 WHEN IN(7,8,9) THEN 14 WHEN IN(13) THEN 17` (`ucUbicacionPallets.vb:122-123`, `ucUbicacionPalletsDespacho.vb:120-122`).
- Pallet con ubicación `3` y estado `9` (`ucPallet.vb:122-128`).
- Movimientos `7`, `8` y `2`, con ubicación `10` y estado `13` (`ucOrdenRepesajeActualizar.vb:197-218`).
- `WHERE id = 4` para el tipo de pallet (`ucTarjado.vb:182`).

**Efecto:** basta con agregar una cámara o un estado para que las reglas queden incompletas sin que nada avise. El módulo `ConfigBins` (`Modelos.vb`) ya empezó a centralizar estos valores, pero el resto del sistema no lo usa.

**Acción:** pasarlos a constantes o enums compartidos. Para las cámaras, convendría guardar el estado asociado en `tipos_ubicaciones`.

### 10. Consultas que no coinciden con el esquema (pantallas inalcanzables)

| Archivo | Problema |
|---|---|
| `ucCrearOrdenDespachoServicio.vb:184-187` | La tabla `despachos_contenedores` no existe, y tampoco `estados_despachos_contenedores_id` |
| `ucCrearOrdenDespachoServicio.vb:436-437` | `INSERT INTO despachos_contenedores`: la tabla no existe, y además declara **4 columnas y entrega 3 valores** |
| `ucCrearOrdenDespachoServicio.vb:166` | `despachos.tipos_operaciones_id` no existe |
| `ucConfirmacionPesaje.vb:29` | `vw_recepciones_detalles_resumen.etiqueta` no existe. La vista tiene `numero_pesaje` y `prefijo` |

Si estas pantallas se van a habilitar, falta diseñar el despacho de servicio a nivel de base de datos. Tal vez lo reemplacen las guías de despacho.

### 11. `JOIN procesos_recepciones` sin filtrar por estado

**Dónde:**
- `ucCalibradoValidacion.vb:60-61` y `104-113`.
- `ucUbicacion.vb` (consulta del ticket, alrededor de la línea 298).
- La vista `vw_calibrado_detalles_resumen`.

**Problema:** el `JOIN` no filtra por `pr.estado = 1`.

**Efecto:** si una recepción estuvo en más de un proceso (por ejemplo, se retiró de uno con `ucEditarProceso` y se agregó a otro), las consultas devuelven **una fila por proceso**. Eso produce bins repetidos en la grilla de validación y un `proceso` ambiguo para `CrearComposicionBinNuevo`.

**Acción:** agregar `AND pr.estado = 1`. En `RepositorioBins.CrearComposicionBinNuevo` el filtro ya está.

**Supuesto de `INTEGRACION.md` §4, verificado:** el valor `proceso` que entrega `ucCalibradoValidacion` es el **id** (`p.id AS proceso`, línea 104).

**Observación relacionada:** `ucUbicacion.btnGuardar_Click` (líneas 178-190) calcula el `ciclo` con la recepción del **primer** bin del lote y lo aplica a todos. Si el lote mezcla bins de varias recepciones del proceso, el ciclo de las demás queda mal.

---

## 🟢 Bajos

### 12. SQL por concatenación

**Consultas SQL.** Todas concatenan **enteros ya convertidos** (`Integer.TryParse` o `Convert.ToInt32`), así que **no hay inyección explotable** hoy. Aun así conviene parametrizarlas, para mantener la consistencia y aprovechar el plan de consulta.

| Archivo:línea | Consulta |
|---|---|
| `ucProcesoPallet.vb:145` | `UPDATE procesos_paletizado ... WHERE id = " & idProcesoActual` |
| `ucUbicacion.vb:301` | Consulta del ticket `WHERE a.id = " & idContenedor` |
| `ucOrdenRepesajeActualizar.vb:66` | `WHERE b.id IN (" & inClause & ")`: ids convertidos con `Convert.ToInt32` en la línea 47 |
| `ucTarjado.vb:147, 155, 168, 559-560` *(inalcanzable)* | Combos en cascada y `vw_inventario_bines` |
| `ucTarjadoPesaje.vb:34, 41, 53, 357-358` *(inalcanzable)* | Igual que la fila anterior |

**Filtros `DataTable.Select`.** Concatenan valores, pero **no son SQL**: no hay riesgo de inyección. Sí hay un riesgo funcional en dos de ellos:
- **Con texto del usuario:** `ucValidacionPallet.vb:157` y `ucValidacionPalletDespacho.vb:158` concatenan el texto escaneado entre comillas simples. Un código con `'` lanza `EvaluateException`.
- **Con números:** `ucCalibradoValidacion.vb:126`, `ucReprocesoCalibradoValidacion.vb:108`, `ucOrdenRepesajeValidacion.vb:135` y `ucOrdenDespachoRepesajeValidacion.vb:140`. No presentan riesgo.

### 13. Abrir/Cerrar sin `Finally`

| Archivo:línea | Problema |
|---|---|
| `ucProcesoCalibrado.vb:333`, `ucReprocesoCalibrado.vb:360` | `Cerrar()` dentro del `Try` y repetido en el `Catch`, sin `Finally`. Funciona, pero es frágil |
| `ucTarjado.vb:177` (`CargarComboPalets`) y `ucTarjado.vb:210` (`btnAgregarLote_Click`) *(inalcanzable)* | `Abrir()` **sin ningún** `Cerrar()`. Tampoco libera `MySqlCommand` ni `MySqlDataAdapter` |

En el resto de los métodos con `Abrir()`, el `Cerrar()` está en `Finally`. Las cargas con `MySqlDataAdapter.Fill` sin `Abrir()` también son correctas, porque `Fill` abre y cierra solo.

### 14. Validar y escribir sin transacción

- **Cerrar recepción:** `ucRecepcionEstado.vb:74` y `ucRecepcionEstadoBloque.vb:88` cuentan los detalles y, en otra conexión lógica, hacen el `UPDATE recepciones`.
- **Eliminar recepción:** `ucRecepcionEstado.vb:221` y `ucRecepcionEstadoBloque.vb:193` cuentan los contenedores y después hacen el `DELETE`.

Con varias terminales, otra estación puede escribir entre la validación y la escritura. Riesgo bajo en la operación actual.

Las demás escrituras sin transacción son de **una sola sentencia** y no necesitan transacción: `ucEditarRecepcion`, `ucRecepcionFinal`, `ucDashboardDespacho`, `ucNuevoDespacho`, `ucProcesoPallet:88` y `ucProcesoCalibrado:283`.

### 15. Eventos: `RemoveHandler`/`AddHandler`

- **Patrón:** `ucProcesoEstado`, `ucRecepcionEstado`, `ucRecepcionEstadoBloque`, `ucReprocesoEstado`, `ucCrearOrden`, `ucCrearOrdenDespacho*` y `ucTarjado` hacen `RemoveHandler`, luego asignan el `DataSource` y después `AddHandler` sobre un método que **también** tiene `Handles`.
- **No hay doble disparo:** en VB, `RemoveHandler ... AddressOf` quita también la suscripción del `Handles`, porque los delegados son iguales.
- **Riesgo 1, handler perdido:** si algo lanza una excepción entre el `Remove` y el `Add`, el combo pierde el manejador para siempre. Es lo que pasa en el hallazgo 7. Conviene poner el `AddHandler` en un `Finally`.
- **Riesgo 2, disparo extra:** en `ucCrearOrden.vb:84` el `AddHandler` va **antes** de `SelectedIndex = -1`, así que el manejador se ejecuta una vez al cargar.
- **Cascada en `ucTarjado` y `ucTarjadoPesaje`** *(inalcanzables)*: asignar `DataSource` dispara `SelectedIndexChanged`. Cada combo recarga el siguiente y `MostrarBinesDisponibles()` se ejecuta varias veces por cada selección.

### 16. Helpers de `ConexionBD` inconsistentes

- **`ObtenerDatos`** atrapa los errores con `MsgBox` y devuelve una tabla vacía: el llamador no puede saber que falló.
- **`EjecutarComando`** relanza el error.
- **`EjecutarEscalar`** no abre la conexión: depende de que el llamador ya la haya abierto. Hoy siempre lo hacen (`ucNuevaRecepcion.vb:53`, `ucResumen.vb:30-38`).
- **Conexión compartida:** `ObtenerDatos` y `EjecutarComando` hacen `Cerrar()` en su `Finally`. Si se llamaran con una transacción abierta, la cortarían. Se verificó que hoy ninguna transacción los llama.

---

## Verificado sin hallazgos

- **Transacciones de los módulos nuevos:** `ServicioMovimientos` y `ServicioGuias`. Las previsualizaciones de solo lectura hacen `Rollback` antes de `Cerrar`, y las escrituras van todas dentro de la transacción. Los métodos de `RepositorioBins` reciben la transacción del llamador.
- **Guardado de pallets:** `ucUbicacionPallets` y `ucPallet` tienen `Cerrar()` en `Finally`.
- **Eventos con `Handles`:** ningún método tiene dos `Handles` sobre el mismo evento. En `ucTarjado` el duplicado está comentado.
- **Eventos de los controles nuevos:** `ucBinActivo` y `ucGuiaDespacho` conectan sus eventos una sola vez, al construir la interfaz, y `ucBinActivo` libera su temporizador en `Dispose`.
- **Captura de peso:** `ucPesaje.Timer1_Tick` no dispara eventos de captura.
