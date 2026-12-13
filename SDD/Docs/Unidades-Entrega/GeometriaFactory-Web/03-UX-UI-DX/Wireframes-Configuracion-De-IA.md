# Wireframes — Configuración de IA

**Unidad de entrega:** GeometriaFactory-Web
**Documento:** Wireframes-Configuracion-De-IA.md
**Versión:** 1.0
**Estado:** Propuesto
**Fecha:** 2026-12-12
**Autor:** UX/UI Designer + Frontend Lead (AG-03), con la mesa de experiencia de uso, flujo y diseño web del 2026-12-12
**Variante:** UX/UI
**Trazabilidad upstream:** pedido del Product Owner del 2026-12-11, cuyos fijados se listan en §1; `../../../Producto/Adrs/ADR-14007-El-Acceso-Al-Modelo-Es-IChatClient-Con-OllamaSharp-En-La-Composicion.md` (su condición de revisión, «PROD exige un proveedor con credencial», es el caso 1 de este documento), `ADR-14012` y `ADR-14015`; `ai-layer/01-Especificacion-V1-Pistas.md` y `ai-layer/06-Especificacion-Asistente-De-Conceptos.md` (**REQ-IA-29** y **REQ-IA-31**, que la decisión de arquitectura pendiente reescribe); `SDD/Expedientes/0002-Capa-De-IA-Pistas-Y-Borrador/actuaciones/` 010, 011 y 012, y `SDD/Expedientes/0004-Asistente-De-Conceptos/actuaciones/` 002, que son **lo medido**; [`Experiencia-De-Uso.md`](Experiencia-De-Uso.md) §2.2, §2.4, §3.2, §4.1, §7 y §8; [`Wireframes-Panel-De-Cuentas.md`](Wireframes-Panel-De-Cuentas.md), [`Wireframes-Credencial-Propia.md`](Wireframes-Credencial-Propia.md) y [`Wireframes-Estado-Degradado-Y-Reconexion.md`](Wireframes-Estado-Degradado-Y-Reconexion.md), que fijan el idioma que esta superficie repite. **Todavía sin caso de uso ni capacidad en el `PRODUCT-INTAKE`**: se eleva, no se corrige (§7.5, fila 1)
**Trazabilidad downstream:** la decisión de arquitectura que reemplaza la configuración de la IA por entorno; los conocimientos de diseño que esta superficie obliga a escribir; `05-Arquitectura-Tecnica`; `06-Backlog-Tecnico`; `08-Calidad-Y-Pruebas`

---

## Tabla de contenido

- [1. Pantalla y propósito](#1-pantalla-y-propósito)
- [2. Layout](#2-layout)
- [3. Componentes principales](#3-componentes-principales)
- [4. Interacciones](#4-interacciones)
- [5. Estados](#5-estados)
- [6. Versión angosta](#6-versión-angosta)
- [7. Notas de implementación](#7-notas-de-implementación)
- [8. Trazabilidad](#8-trazabilidad)
- [9. Control de cambios](#9-control-de-cambios)

---

## 1. Pantalla y propósito

**Nombre canónico de superficie: `Configuracion-De-IA`.**

El administrador decide **qué funciones de la capa de IA ofrece el laboratorio, con qué servidor de modelos y con qué modelo**, comprueba que respondan y **enciende o apaga la IA sin perder lo configurado**. Todo rige desde el pedido siguiente: **ningún cambio de esta superficie pide reiniciar nada**.

**El laboratorio nace sin IA, y eso no es una falla.** «Sin configurar» es un estado válido, de tono neutro y sin banda de atención: las pistas generales y las fichas de conceptos no necesitan ningún modelo, y un despliegue puede no configurar nunca un servidor. Lo que esta superficie no puede hacer es presentar ese estado como una tarea pendiente.

Lo que el Product Owner fijó el 2026-12-11, y que este documento toma como dado:

- El contenedor arranca sin IA y no pide nada. Al desplegar se fijan sólo la base, el administrador y las llaves.
- El servidor, la clave, el modelo y el encendido se configuran **sólo** desde acá, y sin reiniciar.
- Hay dos acciones de comprobación: «Verificar conexión» y «Verificar modelo».
- Hay un interruptor que apaga y enciende **sin perder la configuración**.
- Hay valores recomendados. **Que salgan de lo medido no lo fijó el Product Owner**: lo decidió la sesión (decisión 16, regla 9). Corregido el 2026-12-13.
- Si el modelo falla, la superficie del alumno no se rompe, dice algo amable, y el administrador se entera.
- Tres casos: la organización no provee IA en producción; hay otro servidor local; se pasa de un servidor a otro.

**Tres cosas tienen que verse sin leer la letra chica, y esta superficie las trata como requisito y no como matiz:**

1. **«Verificado» no es «recomendado».** Verificar prueba que el modelo responde y cuánto tarda. No prueba que enseñe bien: en la corrida de `actuaciones/011-informe-corrida-GEO-04-prompt-v2.md:31-37`, un modelo pasó el filtro en 30 de 30 casos **con 19 pistas falsas**. El aviso que lo dice va **siempre** junto al resultado.
2. **Apagar no borra.** Es la contracara de un aviso de pérdida, y por eso comparte lugar con el interruptor y no lleva color de peligro, igual que el aviso de conservación del reseteo ([`Wireframes-Panel-De-Cuentas.md`](Wireframes-Panel-De-Cuentas.md) §3).
3. **La clave del servidor se escribe y no vuelve.** Es el inverso exacto de la contraseña provisoria, que se muestra una vez y no se guarda: ésta se guarda y no se muestra nunca.

### 1.1 Dónde vive, y la alternativa que queda escrita

**Decisión (criterio de la mesa): superficie propia, con ruta `/configuracion-ia`, y un destino propio en la barra lateral del administrador, «Configuración de IA», en el tercer lugar.** «Mi contraseña» sigue siendo el último destino de los dos papeles. El alumno no la ve, ni deshabilitada.

| Opción | A favor | En contra | Resultado |
| --- | --- | --- | --- |
| **Superficie propia con destino en la barra** | Es una ruta con su conjunto propio de estados, que es la definición de superficie ([`Glosario-UX.md`](Glosario-UX.md) §2.1). El aviso de falla necesita **un lugar a donde llevar**. El administrador la encuentra sin recordar una dirección | Obliga a reescribir «tres destinos por papel» ([`Experiencia-De-Uso.md`](Experiencia-De-Uso.md) §2.2, fila de Hick, y §3.2), a sumar la superficie y sus rutas a la línea de base y a la norma, y a medir cuatro destinos en la franja angosta **[SIN MEDIR]** | **Elegida** |
| Destino genérico «Configuración», con la IA como primer bloque | Deja lugar a configuraciones futuras | Promete más de lo que hay: el producto declara que no tiene otra configuración que la persona fije ([`README.md`](README.md) §7). Es una puerta a medio abrir | Descartada |
| Alojada en `Panel-De-Cuentas` o en `Credencial-Propia` | Conserva los tres destinos | Mezcla dos mapas de estados que no se tocan, que es el motivo por el que `CU-10004` se partió en dos superficies ([`Experiencia-De-Uso.md`](Experiencia-De-Uso.md) §3.1). Sin ruta, el aviso de falla no tiene a dónde llevar | Descartada |
| Ampliar la superficie de estado del laboratorio | Ya muestra el motivo de la IA | Es andamiaje sin sesión y fuera de la línea de base (`src/GeometriaFactory.Web/Components/Pages/Status.razor:12-26`): una clave no puede vivir ahí | Descartada |
| Un paso del aprovisionamiento inicial | — | Contradice lo fijado —arranca sin IA y no pide nada— y esa superficie se usa una vez en la vida de la instancia ([`Wireframes-Aprovisionamiento-Inicial.md`](Wireframes-Aprovisionamiento-Inicial.md) §1) | Descartada |

**Por qué cuatro destinos no rompen la regla que decía tres.** La fila de Hick pide que la barra no sea «una lista que obligue a elegir», y la de Miller, en la misma tabla, fija el techo: ninguna agrupación de primer nivel supera cinco elementos ([`Experiencia-De-Uso.md`](Experiencia-De-Uso.md) §2.2). Cuatro destinos para el administrador y tres para el alumno quedan debajo de ese techo, y el administrador es la persona que «conoce el producto entero» (§1.1 del mismo documento). Lo que cambia es el número, no el criterio; la tabla de §3.2 se corrige aguas abajo (§7.5, fila 12).

**Por qué en el tercer lugar.** Los dos papeles terminan su barra en lo propio —«Mi contraseña»— y empiezan por lo del laboratorio. Poner la configuración al final dejaría la barra del administrador terminando distinto que la del alumno sin ganar nada.

**La alternativa, que queda escrita y es barata de tomar:** la misma superficie y la misma ruta, **sin destino en la barra**, alcanzada por un enlace desde el encabezado de `Panel-De-Cuentas` y por el aviso de falla. Conserva los tres destinos y cuesta que la superficie deje de encontrarse sola. Se toma **sólo si** la medición a 390 px muestra que cuatro destinos ocupan más de dos renglones de la franja superior o empujan el encabezado fuera de la primera vista **[SIN MEDIR]**. Pasar de una a otra es quitar una entrada de la lista de destinos: la superficie, su ruta y este documento no cambian.

**Lo que no se toca.** La orientación posterior al aprovisionamiento sigue con sus tres tarjetas ([`Wireframes-Panel-De-Cuentas.md`](Wireframes-Panel-De-Cuentas.md) §2): no suma una de IA, porque el laboratorio recién creado **no pide nada**.

## 2. Layout

Shell de trabajo con la barra lateral del administrador, ahora con cuatro destinos. Cinco bloques apilados de ancho acotado, en este orden: **la IA del laboratorio** (el estado de la IA y el interruptor), **Funciones**, **Servidor de modelos**, **Modelo y límites** y **Cambios recientes**. Cada estado se dibuja en escritorio y a 390 px; desde el segundo se dibujan sólo los bloques que cambian. El caso del servicio externo tiene su dibujo aparte (§2.10).

En todos los dibujos, `dd/mm/aaaa`, `hh:mm` y `{n}` son valores que produce el servicio. **Ningún número de estos dibujos es una medida.** La dirección `modelos.ej.test` es de ejemplo.

### 2.1 Sin IA: el primer ingreso

Escritorio:

```text
+-----------+----------------------------------------------------------------+
| Laborat.  |  Configuración de IA                                           |
|           |  Elegí qué ofrece el laboratorio y con qué servidor de modelos.|
| ·Entrega  |  ------------------------------------------------------------- |
|  de la    |  +--------------------------------------------------------+    |
|  comisión |  | La IA del laboratorio                 [Sin configurar] |    |
| ·Cuentas  |  | La IA no está configurada. El laboratorio funciona     |    |
| ·Configu- |  | completo sin ella: las pistas generales y las fichas   |    |
|  ración   |  | de conceptos no la necesitan.                          |    |
|  de IA    |  | Para encenderla, primero guardá un servidor de modelos |    |
| ·Mi       |  | y un modelo.                                           |    |
|  contra-  |  +--------------------------------------------------------+    |
|  seña     |                                                                |
|           |  +--------------------------------------------------------+    |
|           |  | Funciones                                              |    |
|           |  | Pistas                                                 |    |
|           |  | [ No se ofrecen                                    v ] |    |
|           |  | Recomendado: «Generales del laboratorio». Medido el    |    |
|           |  | dd/mm/aaaa: resultaron más útiles que las redactadas   |    |
|           |  | por los modelos probados.                              |    |
|           |  | Asistente de conceptos                                 |    |
|           |  | [ No se ofrece                                     v ] |    |
|           |  | La redacción con IA respondió bien en las pruebas y    |    |
|           |  | todavía no tiene lectura docente.                      |    |
|           |  | Para que redacte la IA, primero guardá un servidor de  |    |
|           |  | modelos y un modelo.                                   |    |
|           |  |  [ Usar los recomendados ]   [ Guardar las funciones ] |    |
|           |  +--------------------------------------------------------+    |
|           |                                                                |
|           |  +--------------------------------------------------------+    |
|           |  | Servidor de modelos                                    |    |
|           |  | Tipo de servidor: Ollama                               |    |
|           |  | Dirección                                              |    |
|           |  | [____________________________________________________] |    |
|           |  | Con http o https, sin usuario y sin ruta: la ruta la   |    |
|           |  | pone el laboratorio.                                   |    |
|           |  | Clave del servidor (opcional)                Sin clave |    |
|           |  | [____________________________________________________] |    |
|           |  | Se guarda cifrada y no se vuelve a mostrar.            |    |
|           |  |                                [ Guardar el servidor ] |    |
|           |  | ------------------------------------------------------ |    |
|           |  | Conexión: sin verificar                                |    |
|           |  | Para verificar, primero guardá la dirección del        |    |
|           |  | servidor.                                              |    |
|           |  +--------------------------------------------------------+    |
|           |                                                                |
|           |  +--------------------------------------------------------+    |
|           |  | Modelo y límites                                       |    |
|           |  | Para elegir el modelo, primero guardá el servidor.     |    |
|           |  +--------------------------------------------------------+    |
|           |                                                                |
| --------- |  +--------------------------------------------------------+    |
| Docente   |  | Cambios recientes                                      |    |
| [Cerrar]  |  | Todavía no hay cambios.                                |    |
| v1.4.2    |  +--------------------------------------------------------+    |
+-----------+----------------------------------------------------------------+
```

A 390 px:

```text
+------------------------------------------+
| Laborat.                                 |
| ·Entrega de la comisión  ·Cuentas        |
| ·Configuración de IA  ·Mi contraseña     |
| Docente  [Cerrar sesión]  v1.4.2         |
+------------------------------------------+
| Configuración de IA                      |
| Elegí qué ofrece el laboratorio y con    |
| qué servidor de modelos.                 |
| +--------------------------------------+ |
| | La IA del laboratorio                | |
| | [Sin configurar]                     | |
| | La IA no está configurada. El        | |
| | laboratorio funciona completo sin    | |
| | ella: las pistas generales y las     | |
| | fichas de conceptos no la necesitan. | |
| | Para encenderla, primero guardá un   | |
| | servidor de modelos y un modelo.     | |
| +--------------------------------------+ |
| +--------------------------------------+ |
| | Funciones                            | |
| | Pistas                               | |
| | [ No se ofrecen                  v ] | |
| | Recomendado: «Generales del          | |
| | laboratorio». Medido el dd/mm/aaaa:  | |
| | resultaron más útiles que las        | |
| | redactadas por los modelos probados. | |
| | Asistente de conceptos               | |
| | [ No se ofrece                   v ] | |
| | La redacción con IA respondió bien   | |
| | en las pruebas y todavía no tiene    | |
| | lectura docente.                     | |
| | Para que redacte la IA, primero      | |
| | guardá un servidor de modelos y un   | |
| | modelo.                              | |
| | [===== Guardar las funciones ======] | |
| | [      Usar los recomendados       ] | |
| +--------------------------------------+ |
| +--------------------------------------+ |
| | Servidor de modelos                  | |
| | Tipo de servidor: Ollama             | |
| | Dirección                            | |
| | [__________________________________] | |
| | Con http o https, sin usuario y sin  | |
| | ruta: la ruta la pone el             | |
| | laboratorio.                         | |
| | Clave del servidor (opcional)        | |
| | Sin clave                            | |
| | [__________________________________] | |
| | Se guarda cifrada y no se vuelve a   | |
| | mostrar.                             | |
| | [====== Guardar el servidor =======] | |
| | ------------------------------------ | |
| | Conexión: sin verificar              | |
| | Para verificar, primero guardá la    | |
| | dirección del servidor.              | |
| +--------------------------------------+ |
| +--------------------------------------+ |
| | Modelo y límites                     | |
| | Para elegir el modelo, primero       | |
| | guardá el servidor.                  | |
| +--------------------------------------+ |
| +--------------------------------------+ |
| | Cambios recientes                    | |
| | Todavía no hay cambios.              | |
| +--------------------------------------+ |
+------------------------------------------+
```

No se dibuja «Encender la IA»: no hay nada que encender, y una línea dice qué falta. No se dibuja «Verificar conexión» ni «Verificar modelo»: actúan sobre lo guardado, y todavía no hay nada guardado.

### 2.2 Configurando

El servidor ya está guardado; falta el modelo. El campo de la clave **vuelve vacío**, y el de la dirección vuelve con lo guardado. La marca del modelo dice **para qué** vale —tamaño y tiempo— y para qué no: la misma medición que lo eligió por costo lo descartó como redactor de pistas (§7.5, fila 19), y una marca «Recomendado» sin ese alcance contradiría a la de **Funciones**.

Escritorio:

```text
   +----------------------------------------------------------+
   | La IA del laboratorio                       [Incompleta] |
   | Falta elegir el modelo. Cargalo y guardá para poder      |
   | encender la IA.                                          |
   +----------------------------------------------------------+

   +----------------------------------------------------------+
   | Servidor de modelos                                      |
   | [ banda de confirmación  rol=estado ]                    |
   | Servidor guardado. Rige desde el próximo pedido, sin     |
   | reiniciar nada.                                          |
   | Tipo de servidor: Ollama                                 |
   | Dirección                                                |
   | [ http://modelos.ej.test:11434 ________________________] |
   | Dónde corre: servidor propio                             |
   | Clave del servidor (opcional)                  Sin clave |
   | [______________________________________________________] |
   | Se guarda cifrada y no se vuelve a mostrar.              |
   |                                  [ Guardar el servidor ] |
   | -------------------------------------------------------- |
   | Conexión: sin verificar                                  |
   | Verifica el servidor guardado. Si cambiaste algo, guardá |
   | primero.                                                 |
   | [ Verificar conexión ]                                   |
   +----------------------------------------------------------+

   +----------------------------------------------------------+
   | Modelo y límites                                         |
   | Modelo                                                   |
   | [______________________________________________________] |
   | Verificá la conexión para elegirlo de la lista del       |
   | servidor.                                                |
   | Recomendado por tamaño y tiempo: qwen3.5:4b, el más      |
   | chico que pasó las pruebas de forma. Medido el           |
   | dd/mm/aaaa en otro servidor: {n} GB, {n} s la primera    |
   | vez, 95 de cada 100 respuestas en {n} s o menos. Para    |
   | redactar pistas, lo medido no recomienda ningún modelo:  |
   | mirá Funciones.                                          |
   | Tiempo por pedido, en segundos                           |
   | [ 8 ___________________________________________________] |
   | De 1 a 9. Valor inicial: 8.                              |
   | Observaciones por pedido                                 |
   | [ 5 ___________________________________________________] |
   | De 1 a 5. Valor inicial: 5.                              |
   | Mantener el modelo cargado                               |
   | [ Siempre                                            v ] |
   | Recomendado en servidor propio, con el modelo            |
   | recomendado: «Siempre». Medido el dd/mm/aaaa: ocupa {n}  |
   | GB y evita los {n} s de la primera vez.                  |
   |        [ Usar los recomendados ]   [ Guardar el modelo ] |
   | -------------------------------------------------------- |
   | Modelo: sin verificar                                    |
   | Para verificar, primero guardá el modelo.                |
   +----------------------------------------------------------+
```

A 390 px:

```text
   +----------------------------------------+
   | La IA del laboratorio     [Incompleta] |
   | Falta elegir el modelo. Cargalo y      |
   | guardá para poder encender la IA.      |
   +----------------------------------------+

   +----------------------------------------+
   | Servidor de modelos                    |
   | [ banda de confirmación  rol=estado ]  |
   | Servidor guardado. Rige desde el       |
   | próximo pedido, sin reiniciar nada.    |
   | Tipo de servidor: Ollama               |
   | Dirección                              |
   | [ http://modelos.ej.test:11434 ______] |
   | Dónde corre: servidor propio           |
   | Clave del servidor (opcional)          |
   | Sin clave                              |
   | [____________________________________] |
   | Se guarda cifrada y no se vuelve a     |
   | mostrar.                               |
   | [======= Guardar el servidor ========] |
   | -------------------------------------- |
   | Conexión: sin verificar                |
   | Verifica el servidor guardado. Si      |
   | cambiaste algo, guardá primero.        |
   | [======== Verificar conexión ========] |
   +----------------------------------------+

   +----------------------------------------+
   | Modelo y límites                       |
   | Modelo                                 |
   | [____________________________________] |
   | Verificá la conexión para elegirlo de  |
   | la lista del servidor.                 |
   | Recomendado por tamaño y tiempo:       |
   | qwen3.5:4b, el más chico que pasó las  |
   | pruebas de forma. Medido el dd/mm/aaaa |
   | en otro servidor: {n} GB, {n} s la     |
   | primera vez, 95 de cada 100 respuestas |
   | en {n} s o menos. Para redactar        |
   | pistas, lo medido no recomienda ningún |
   | modelo: mirá Funciones.                |
   | Tiempo por pedido, en segundos         |
   | [ 8 _________________________________] |
   | De 1 a 9. Valor inicial: 8.            |
   | Observaciones por pedido               |
   | [ 5 _________________________________] |
   | De 1 a 5. Valor inicial: 5.            |
   | Mantener el modelo cargado             |
   | [ Siempre                          v ] |
   | Recomendado en servidor propio, con el |
   | modelo recomendado: «Siempre». Medido  |
   | el dd/mm/aaaa: ocupa {n} GB y evita    |
   | los {n} s de la primera vez.           |
   | [======== Guardar el modelo =========] |
   | [       Usar los recomendados        ] |
   | -------------------------------------- |
   | Modelo: sin verificar                  |
   | Para verificar, primero guardá el      |
   | modelo.                                |
   +----------------------------------------+
```

### 2.3 Verificando

Las dos verificaciones no esperan igual y **nunca corren a la vez**: por eso se dibujan por separado.

**Verificando la conexión.** Entra en una ida y vuelta. El botón queda inhabilitado con su texto en curso, que es el estado en curso de esta casa. **El renglón de resultado no cambia hasta que vuelve la respuesta**: lo pinta el servicio, no el botón que se apretó (§4.1).

Escritorio:

```text
   +----------------------------------------------------------+
   | Servidor de modelos                                      |
   | ...                                                      |
   |                                  [ Guardar el servidor ] |
   | -------------------------------------------------------- |
   | Conexión: sin verificar                                  |
   | Verifica el servidor guardado. Si cambiaste algo, guardá |
   | primero.                                                 |
   | [ Verificando la conexión… ]  (inhabilitado)             |
   +----------------------------------------------------------+
```

A 390 px:

```text
   +----------------------------------------+
   | Servidor de modelos                    |
   | ...                                    |
   | [======= Guardar el servidor ========] |
   | -------------------------------------- |
   | Conexión: sin verificar                |
   | Verifica el servidor guardado. Si      |
   | cambiaste algo, guardá primero.        |
   | [===== Verificando la conexión… =====] |
   | (inhabilitado)                         |
   +----------------------------------------+
```

**Verificando el modelo.** No entra en una ida y vuelta: queda en curso **en el servicio** y la superficie ofrece volver a consultar. Mientras corre, «Verificar conexión» no se dibuja y una línea dice por qué (`M-11d`).

Escritorio:

```text
   +----------------------------------------------------------+
   | Servidor de modelos                                      |
   | ...                                                      |
   |                                  [ Guardar el servidor ] |
   | -------------------------------------------------------- |
   | Conexión: verificada el dd/mm/aaaa hh:mm                 |
   | Hay una verificación del modelo en curso. Cuando termine |
   | vas a poder verificar la conexión.                       |
   +----------------------------------------------------------+

   +----------------------------------------------------------+
   | Modelo y límites                                         |
   | ...                                                      |
   |        [ Usar los recomendados ]   [ Guardar el modelo ] |
   | -------------------------------------------------------- |
   | Modelo: verificando                                      |
   | Verificando el modelo. Empezó a las hh:mm.               |
   | [ Volver a consultar ]                                   |
   +----------------------------------------------------------+
```

A 390 px:

```text
   +----------------------------------------+
   | Servidor de modelos                    |
   | ...                                    |
   | [======= Guardar el servidor ========] |
   | -------------------------------------- |
   | Conexión: verificada el dd/mm/aaaa     |
   | hh:mm                                  |
   | Hay una verificación del modelo en     |
   | curso. Cuando termine vas a poder      |
   | verificar la conexión.                 |
   +----------------------------------------+

   +----------------------------------------+
   | Modelo y límites                       |
   | ...                                    |
   | [======== Guardar el modelo =========] |
   | [       Usar los recomendados        ] |
   | -------------------------------------- |
   | Modelo: verificando                    |
   | Verificando el modelo. Empezó a las    |
   | hh:mm.                                 |
   | [======== Volver a consultar ========] |
   +----------------------------------------+
```

### 2.4 Verificada

Escritorio:

```text
   +----------------------------------------------------------+
   | Servidor de modelos                                      |
   | ...                                                      |
   |                                  [ Guardar el servidor ] |
   | -------------------------------------------------------- |
   | Conexión: verificada el dd/mm/aaaa hh:mm                 |
   | El servidor respondió en {n} ms y ofrece {n} modelos.    |
   | Verifica el servidor guardado. Si cambiaste algo, guardá |
   | primero.                                                 |
   | [ Verificar conexión ]                                   |
   +----------------------------------------------------------+

   +----------------------------------------------------------+
   | Modelo y límites                                         |
   | Modelo                                                   |
   | [ qwen3.5:4b                                         v ] |
   | La lista es la que devolvió el servidor al verificar la  |
   | conexión.                                                |
   | ...                                                      |
   |        [ Usar los recomendados ]   [ Guardar el modelo ] |
   | -------------------------------------------------------- |
   | Modelo: verificado el dd/mm/aaaa hh:mm                   |
   | El modelo respondió: {n} s la primera vez. Ya cargado,   |
   | {n} s en pistas y {n} s en conceptos. El tiempo por      |
   | pedido es de {n} s.                                      |
   | Verificar prueba que el modelo responde y cuánto tarda.  |
   | No prueba que sus pistas sean correctas: eso lo dice la  |
   | medición.                                                |
   | Verifica el modelo guardado. Si cambiaste algo, guardá   |
   | primero. Puede tardar hasta {n} minutos. Mientras tanto, |
   | un alumno que pida una pista recibe la pista general.    |
   | [ Verificar modelo ]                                     |
   +----------------------------------------------------------+
```

A 390 px:

```text
   +----------------------------------------+
   | Servidor de modelos                    |
   | ...                                    |
   | [======= Guardar el servidor ========] |
   | -------------------------------------- |
   | Conexión: verificada el dd/mm/aaaa     |
   | hh:mm                                  |
   | El servidor respondió en {n} ms y      |
   | ofrece {n} modelos.                    |
   | Verifica el servidor guardado. Si      |
   | cambiaste algo, guardá primero.        |
   | [======== Verificar conexión ========] |
   +----------------------------------------+

   +----------------------------------------+
   | Modelo y límites                       |
   | Modelo                                 |
   | [ qwen3.5:4b                       v ] |
   | La lista es la que devolvió el         |
   | servidor al verificar la conexión.     |
   | ...                                    |
   | [======== Guardar el modelo =========] |
   | [       Usar los recomendados        ] |
   | -------------------------------------- |
   | Modelo: verificado el dd/mm/aaaa hh:mm |
   | El modelo respondió: {n} s la primera  |
   | vez. Ya cargado, {n} s en pistas y {n} |
   | s en conceptos. El tiempo por pedido   |
   | es de {n} s.                           |
   | Verificar prueba que el modelo         |
   | responde y cuánto tarda. No prueba que |
   | sus pistas sean correctas: eso lo dice |
   | la medición.                           |
   | Verifica el modelo guardado. Si        |
   | cambiaste algo, guardá primero. Puede  |
   | tardar hasta {n} minutos. Mientras     |
   | tanto, un alumno que pida una pista    |
   | recibe la pista general.               |
   | [========= Verificar modelo =========] |
   +----------------------------------------+
```

Cuando el modelo responde pero tarda más que el tiempo por pedido, el segundo renglón se reemplaza por la variante que lo dice con su consecuencia (§5.2, `M-13b`), en banda de atención y no de error: la verificación salió bien, y lo que avisa es otra cosa.

### 2.5 Verificación fallida

Lo guardado **no se pierde**: el motivo y la fecha quedan a la vista hasta la verificación siguiente. Los renglones fijos de cada botón (`M-11c`, y `M-11` en el del modelo) van igual que en §2.4; acá se omiten del dibujo.

Escritorio:

```text
   +----------------------------------------------------------+
   | Servidor de modelos                                      |
   | ...                                                      |
   |                                  [ Guardar el servidor ] |
   | -------------------------------------------------------- |
   | [ banda de error  rol=alerta ]                           |
   | El servidor no respondió. Puede estar apagado, o el      |
   | puerto puede ser otro. Revisá que esté en marcha y volvé |
   | a verificar.                                             |
   | Conexión: no respondió el dd/mm/aaaa hh:mm               |
   | [ Verificar conexión ]                                   |
   +----------------------------------------------------------+

   +----------------------------------------------------------+
   | Modelo y límites                                         |
   | ...                                                      |
   |        [ Usar los recomendados ]   [ Guardar el modelo ] |
   | -------------------------------------------------------- |
   | [ banda de error  rol=alerta ]                           |
   | El servidor no tiene ese modelo. Elegí uno de la lista,  |
   | o cargalo en el servidor y volvé a verificar.            |
   | Modelo: no está en el servidor, dd/mm/aaaa hh:mm         |
   | [ Verificar modelo ]                                     |
   +----------------------------------------------------------+
```

A 390 px:

```text
   +----------------------------------------+
   | Servidor de modelos                    |
   | ...                                    |
   | [======= Guardar el servidor ========] |
   | -------------------------------------- |
   | [ banda de error  rol=alerta ]         |
   | El servidor no respondió. Puede estar  |
   | apagado, o el puerto puede ser otro.   |
   | Revisá que esté en marcha y volvé a    |
   | verificar.                             |
   | Conexión: no respondió el dd/mm/aaaa   |
   | hh:mm                                  |
   | [======== Verificar conexión ========] |
   +----------------------------------------+

   +----------------------------------------+
   | Modelo y límites                       |
   | ...                                    |
   | [======== Guardar el modelo =========] |
   | [       Usar los recomendados        ] |
   | -------------------------------------- |
   | [ banda de error  rol=alerta ]         |
   | El servidor no tiene ese modelo. Elegí |
   | uno de la lista, o cargalo en el       |
   | servidor y volvé a verificar.          |
   | Modelo: no está en el servidor,        |
   | dd/mm/aaaa hh:mm                       |
   | [========= Verificar modelo =========] |
   +----------------------------------------+
```

### 2.6 Encendida

Con la IA encendida, el primer bloque dice **antes de apagar** que apagar no borra nada (`M-05c`): es el aviso de conservación de esta casa, en banda informativa y junto al botón, igual que en el reseteo. El bloque del servidor declara **antes del acto** qué pasa si se guarda un servidor distinto, y el del modelo lleva la banda equivalente (`M-10c`). No hay diálogo: el motivo está en §4.5.

El bloque **Funciones**, desde que hay servidor y modelo guardados, pierde la línea «Para que redacte la IA, primero guardá…» y sus dos selectores suman la tercera opción; el resto queda como en §2.1.

Escritorio:

```text
   +----------------------------------------------------------+
   | La IA del laboratorio                        [Encendida] |
   | La IA está encendida. Pistas: redactadas por IA.         |
   | Asistente de conceptos: contesta con las fichas.         |
   | [ banda informativa ]                                    |
   | Apagarla no borra nada: la configuración queda guardada. |
   |                                         [ Apagar la IA ] |
   +----------------------------------------------------------+

   +----------------------------------------------------------+
   | Servidor de modelos                                      |
   | [ banda de atención ]                                    |
   | La IA está encendida. Al guardar, los pedidos siguientes |
   | van al servidor nuevo. Si no responde, los alumnos       |
   | reciben la pista general hasta que lo corrijas.          |
   | Tipo de servidor: Ollama                                 |
   | Dirección                                                |
   | [ http://modelos.ej.test:11434 ________________________] |
   | ...                                                      |
   +----------------------------------------------------------+

   +----------------------------------------------------------+
   | Cambios recientes                                        |
   | dd/mm hh:mm   IA encendida                               |
   | dd/mm hh:mm   Verificación del modelo: respondió         |
   | dd/mm hh:mm   Modelo cambiado                            |
   | dd/mm hh:mm   Verificación de la conexión: respondió     |
   | dd/mm hh:mm   Dirección cambiada                         |
   +----------------------------------------------------------+
```

A 390 px:

```text
   +----------------------------------------+
   | La IA del laboratorio      [Encendida] |
   | La IA está encendida. Pistas:          |
   | redactadas por IA. Asistente de        |
   | conceptos: contesta con las fichas.    |
   | [ banda informativa ]                  |
   | Apagarla no borra nada: la             |
   | configuración queda guardada.          |
   | [=========== Apagar la IA ===========] |
   +----------------------------------------+

   +----------------------------------------+
   | Servidor de modelos                    |
   | [ banda de atención ]                  |
   | La IA está encendida. Al guardar, los  |
   | pedidos siguientes van al servidor     |
   | nuevo. Si no responde, los alumnos     |
   | reciben la pista general hasta que lo  |
   | corrijas.                              |
   | Tipo de servidor: Ollama               |
   | Dirección                              |
   | [ http://modelos.ej.test:11434 ______] |
   | ...                                    |
   +----------------------------------------+

   +----------------------------------------+
   | Cambios recientes                      |
   | dd/mm hh:mm   IA encendida             |
   | dd/mm hh:mm   Verificación del modelo: |
   | respondió                              |
   | dd/mm hh:mm   Modelo cambiado          |
   | dd/mm hh:mm   Verificación de la       |
   | conexión: respondió                    |
   | dd/mm hh:mm   Dirección cambiada       |
   +----------------------------------------+
```

### 2.7 Apagada

Los otros cuatro bloques quedan exactamente como estaban.

Escritorio:

```text
   +----------------------------------------------------------+
   | La IA del laboratorio                          [Apagada] |
   | La IA está apagada. La configuración quedó guardada:     |
   | podés encenderla cuando quieras.                         |
   |                                       [ Encender la IA ] |
   +----------------------------------------------------------+
```

A 390 px:

```text
   +----------------------------------------+
   | La IA del laboratorio        [Apagada] |
   | La IA está apagada. La configuración   |
   | quedó guardada: podés encenderla       |
   | cuando quieras.                        |
   | [========== Encender la IA ==========] |
   +----------------------------------------+
```

### 2.8 Falla en uso, con aviso al administrador

El aviso vive en el **armazón**, arriba del contenido de cualquier superficie del panel del administrador, y lleva a esta superficie. El alumno no lo ve nunca. Va arriba del indicador «El laboratorio está en línea», que ya vive en ese lugar (`src/GeometriaFactory.Web/Components/Layout/WorkShell.razor:113-119`) y sigue diciendo lo suyo: el laboratorio está entero, y lo que falla es la IA.

**Si la falla ya pasó y el administrador no estaba**, el mismo lugar lleva el aviso de falla pasada (`M-17b`), con el mismo enlace y en tono informativo, **hasta que abre esta superficie**. Sin eso, una falla que empezó y terminó sola no la vería nadie, y lo fijado es que el administrador se entere.

Escritorio, sobre `Listado-De-La-Comision`:

```text
+-----------+----------------------------------------------------------------+
| Laborat.  |  [ banda de atención  rol=estado ]                             |
|           |  La IA está encendida y no está respondiendo. Mientras tanto,  |
| ·Entrega  |  los alumnos reciben la pista general y las fichas. Revisá la  |
|  de la    |  configuración de IA.                                          |
|  comisión |  Configuración de IA  <enlace>                                 |
| ·Cuentas  |  El laboratorio está en línea · comprobado a las hh:mm:ss      |
| ·Configu- |                                                                |
|  ración   |  Entrega de la comisión                                        |
|  de IA    |  <subtítulo de la superficie>                                  |
| ·Mi       |  ------------------------------------------------------------- |
|  contra-  |  ... el listado de la comisión, sin cambios ...                |
|  seña     |                                                                |
|           |                                                                |
| --------- |                                                                |
| Docente   |                                                                |
| [Cerrar]  |                                                                |
| v1.4.2    |                                                                |
+-----------+----------------------------------------------------------------+
```

A 390 px:

```text
+------------------------------------------+
| Laborat.                                 |
| ·Entrega de la comisión  ·Cuentas        |
| ·Configuración de IA  ·Mi contraseña     |
| Docente  [Cerrar sesión]  v1.4.2         |
+------------------------------------------+
| [ banda de atención  rol=estado ]        |
| La IA está encendida y no está           |
| respondiendo. Mientras tanto, los        |
| alumnos reciben la pista general y las   |
| fichas. Revisá la configuración de IA.   |
| Configuración de IA  <enlace>            |
| El laboratorio está en línea ·           |
| comprobado a las hh:mm:ss                |
|                                          |
| Entrega de la comisión                   |
| ... el listado, sin cambios ...          |
+------------------------------------------+
```

Y en esta superficie, donde el aviso del armazón no se repite porque el detalle ya está a la vista. Escritorio:

```text
   +----------------------------------------------------------+
   | La IA del laboratorio            [Encendida, con fallas] |
   | [ banda de atención ]                                    |
   | El servidor de modelos no respondió {n} veces desde las  |
   | hh:mm del dd/mm/aaaa. El laboratorio dejó de consultarlo |
   | y vuelve a probar a las hh:mm. Mientras tanto, los       |
   | alumnos reciben la pista general y las fichas. Verificá  |
   | la conexión.                                             |
   | [ banda informativa ]                                    |
   | Apagarla no borra nada: la configuración queda guardada. |
   |                                         [ Apagar la IA ] |
   +----------------------------------------------------------+
```

A 390 px:

```text
   +----------------------------------------+
   | La IA del laboratorio                  |
   | [Encendida, con fallas]                |
   | [ banda de atención ]                  |
   | El servidor de modelos no respondió    |
   | {n} veces desde las hh:mm del          |
   | dd/mm/aaaa. El laboratorio dejó de     |
   | consultarlo y vuelve a probar a las    |
   | hh:mm. Mientras tanto, los alumnos     |
   | reciben la pista general y las fichas. |
   | Verificá la conexión.                  |
   | [ banda informativa ]                  |
   | Apagarla no borra nada: la             |
   | configuración queda guardada.          |
   | [=========== Apagar la IA ===========] |
   +----------------------------------------+
```

### 2.9 Diálogos

Encender sin haber verificado, o con la última verificación fallida, **con confirmación simple**:

```text
   +--------------------------------------------------------+
   | Encender la IA                                         |
   |                                                        |
   | [ banda de atención ]                                  |
   | La conexión no se verificó. Si el servidor no          |
   | responde, cada alumno espera hasta {n} s y recibe la   |
   | pista general.                                         |
   |                                                        |
   |                      [ Cancelar ]   [ Encender la IA ] |
   +--------------------------------------------------------+
```

Encender con un servicio externo, **donde la confirmación enumera qué viaja**:

```text
   +--------------------------------------------------------+
   | Encender la IA                                         |
   |                                                        |
   | [ banda de atención ]                                  |
   | Este servidor está fuera de la red del laboratorio.    |
   | Con las pistas redactadas por IA, por cada advertencia |
   | viajan el tipo de figura, si es área o volumen, el     |
   | valor que declaró el alumno y si es mayor o menor que  |
   | el esperado. No viajan el trabajo, el nombre ni el     |
   | correo de nadie.                                       |
   |                                                        |
   |                      [ Cancelar ]   [ Encender la IA ] |
   +--------------------------------------------------------+
```

Pasar una función a «con IA» **con la IA ya encendida y un servicio externo**, que es el otro camino por el que algo empieza a salir (§4.5). El formulario de **Funciones** no lleva la clave, así que acá sí hay segundo paso:

```text
   +--------------------------------------------------------+
   | Guardar las funciones                                  |
   |                                                        |
   | [ banda de atención ]                                  |
   | Este servidor está fuera de la red del laboratorio.    |
   | Con las pistas redactadas por IA, por cada advertencia |
   | viajan el tipo de figura, si es área o volumen, el     |
   | valor que declaró el alumno y si es mayor o menor que  |
   | el esperado. No viajan el trabajo, el nombre ni el     |
   | correo de nadie.                                       |
   |                                                        |
   |               [ Cancelar ]   [ Guardar las funciones ] |
   +--------------------------------------------------------+
```

Quitar la clave del servidor:

```text
   +--------------------------------------------------------+
   | Quitar la clave del servidor                           |
   |                                                        |
   | La clave guardada se borra. Si el servidor la pide,    |
   | vas a tener que escribirla de nuevo.                   |
   |                                                        |
   | [ banda informativa ]                                  |
   | El resto de la configuración se conserva.              |
   |                                                        |
   |                     [ Cancelar ]   [ Quitar la clave ] |
   +--------------------------------------------------------+
```

A 390 px los cuatro pasan a ocupar el ancho disponible, con la acción primaria arriba.

### 2.10 Con un servicio externo y con clave cargada

Es el caso 1b de §4.7, con la IA apagada. **Se dibuja aunque hoy no se pueda recorrer**: depende de que exista el segundo tipo de servidor (§7.5, fila 4), y quien construya no tiene que inventar cómo se ven el selector de tipo, la clave cargada, «Quitar la clave» ni lo que **Funciones** dice cuando algo puede salir del laboratorio. Los demás bloques quedan como en §2.4; «Mantener el modelo cargado» no se dibuja en un tipo que no lo entiende.

Con **un solo** tipo de servidor, el renglón sigue siendo el texto de §2.1 y no hay selector. Con dos, es este selector, y elegir otro tipo y guardar **es** cambiar de proveedor: las dos verificaciones vuelven a «sin verificar».

Escritorio:

```text
   +----------------------------------------------------------+
   | Funciones                                                |
   | [ banda de atención ]                                    |
   | Este servidor está fuera de la red del laboratorio. Con  |
   | las pistas redactadas por IA, por cada advertencia       |
   | viajan el tipo de figura, si es área o volumen, el valor |
   | que declaró el alumno y si es mayor o menor que el       |
   | esperado. No viajan el trabajo, el nombre ni el correo   |
   | de nadie.                                                |
   | Pistas                                                   |
   | [ Generales del laboratorio                          v ] |
   | Recomendado: «Generales del laboratorio». Medido el      |
   | dd/mm/aaaa: resultaron más útiles que las redactadas por |
   | los modelos probados.                                    |
   | Asistente de conceptos                                   |
   | [ Contesta con las fichas                            v ] |
   | La redacción de conceptos con IA no está disponible con  |
   | un servicio externo: mandaría afuera la pregunta que     |
   | escribe el alumno. El asistente sigue contestando con    |
   | las fichas.                                              |
   |    [ Usar los recomendados ]   [ Guardar las funciones ] |
   +----------------------------------------------------------+

   +----------------------------------------------------------+
   | Servidor de modelos                                      |
   | Tipo de servidor                                         |
   | [ Compatible con OpenAI                              v ] |
   | Recomendado: «Ollama», el único tipo medido. Medido el   |
   | dd/mm/aaaa.                                              |
   | Dirección                                                |
   | [ https://modelos.ej.test _____________________________] |
   | Dónde corre: servicio externo                            |
   | Si cambiás la dirección, la clave del servidor guardada  |
   | se borra: una clave no se manda a un servidor distinto   |
   | del que la recibió.                                      |
   | Clave del servidor           Clave cargada el dd/mm/aaaa |
   | [______________________________________________________] |
   | Se guarda cifrada y no se vuelve a mostrar. Dejala vacía |
   | para conservar la que está cargada.                      |
   | Quitar la clave  <enlace>                                |
   |                                  [ Guardar el servidor ] |
   | -------------------------------------------------------- |
   | Conexión: verificada el dd/mm/aaaa hh:mm                 |
   | El servidor respondió en {n} ms y ofrece {n} modelos.    |
   | Verifica el servidor guardado. Si cambiaste algo, guardá |
   | primero.                                                 |
   | [ Verificar conexión ]                                   |
   +----------------------------------------------------------+
```

A 390 px:

```text
   +----------------------------------------+
   | Funciones                              |
   | [ banda de atención ]                  |
   | Este servidor está fuera de la red del |
   | laboratorio. Con las pistas redactadas |
   | por IA, por cada advertencia viajan el |
   | tipo de figura, si es área o volumen,  |
   | el valor que declaró el alumno y si es |
   | mayor o menor que el esperado. No      |
   | viajan el trabajo, el nombre ni el     |
   | correo de nadie.                       |
   | Pistas                                 |
   | [ Generales del laboratorio        v ] |
   | Recomendado: «Generales del            |
   | laboratorio». Medido el dd/mm/aaaa:    |
   | resultaron más útiles que las          |
   | redactadas por los modelos probados.   |
   | Asistente de conceptos                 |
   | [ Contesta con las fichas          v ] |
   | La redacción de conceptos con IA no    |
   | está disponible con un servicio        |
   | externo: mandaría afuera la pregunta   |
   | que escribe el alumno. El asistente    |
   | sigue contestando con las fichas.      |
   | [====== Guardar las funciones =======] |
   | [       Usar los recomendados        ] |
   +----------------------------------------+

   +----------------------------------------+
   | Servidor de modelos                    |
   | Tipo de servidor                       |
   | [ Compatible con OpenAI            v ] |
   | Recomendado: «Ollama», el único tipo   |
   | medido. Medido el dd/mm/aaaa.          |
   | Dirección                              |
   | [ https://modelos.ej.test ___________] |
   | Dónde corre: servicio externo          |
   | Si cambiás la dirección, la clave del  |
   | servidor guardada se borra: una clave  |
   | no se manda a un servidor distinto del |
   | que la recibió.                        |
   | Clave del servidor                     |
   | Clave cargada el dd/mm/aaaa            |
   | [____________________________________] |
   | Se guarda cifrada y no se vuelve a     |
   | mostrar. Dejala vacía para conservar   |
   | la que está cargada.                   |
   | Quitar la clave  <enlace>              |
   | [======= Guardar el servidor ========] |
   | -------------------------------------- |
   | Conexión: verificada el dd/mm/aaaa     |
   | hh:mm                                  |
   | El servidor respondió en {n} ms y      |
   | ofrece {n} modelos.                    |
   | Verifica el servidor guardado. Si      |
   | cambiaste algo, guardá primero.        |
   | [======== Verificar conexión ========] |
   +----------------------------------------+
```

En el selector de **Pistas** la tercera opción existe; en el de **Asistente de conceptos** no se dibuja, y la línea dice por qué. Si la elección guardada del asistente ya era «Redacta con IA sobre las fichas» cuando el servidor pasó a ser externo, **el servicio la trata como «Contesta con las fichas»** y no sale ningún pedido (§4.4).

## 3. Componentes principales

Los patrones del catálogo se citan como los citan las superficies hermanas; el catálogo no vive en este repositorio y sus números de sección quedan **[SIN VERIFICAR]**.

| Componente | Patrón del catálogo | Propósito | Datos que muestra | Comportamiento |
| --- | --- | --- | --- | --- |
| Encabezado de la superficie | Base §4.3 | Nombrar la superficie | Título y subtítulo de una línea, en imperativo | El título es el encabezado de primer nivel |
| Destino «Configuración de IA» | Shell de trabajo, [`Experiencia-De-Uso.md`](Experiencia-De-Uso.md) §3.2 | Llegar a la superficie | Rótulo e icono | Sólo en la barra del administrador. **El icono no existe en el catálogo cerrado de quince** (`src/GeometriaFactory.Web/Components/Shared/Icon.razor:22-44`): entra primero a la norma |
| Bloque «La IA del laboratorio» | Base §4.4 | Decir en qué estado está la IA y alojar el interruptor | Insignia, una línea por estado y, encendida, qué función la usa | Es el primer bloque porque es a donde lleva el aviso de falla |
| Aviso de conservación | Base §5, informativo, como el del reseteo de `Panel-De-Cuentas` | Decir **antes de apagar** que apagar no borra nada | Texto fijo (`M-05c`) | Junto a «Apagar la IA», siempre que ese botón se dibuje. Informativo y no de atención: descarta una pérdida que la persona podría suponer. No se colapsa |
| Insignia del estado de la IA | Base §4.8 | Declarar el estado de la IA | Uno de cinco valores, **siempre con texto**: «Sin configurar», «Incompleta», «Apagada», «Encendida», «Encendida, con fallas» | El color es refuerzo. La calcula el servicio; la superficie no la deduce |
| Interruptor | Base §4.3, como la acción de situación de `Panel-De-Cuentas` | Encender o apagar | **Un botón con el verbo de la transición que el estado admite**: «Encender la IA» o «Apagar la IA» | No se crea un control de interruptor: el sistema visual no tiene uno, y el botón con verbo más la insignia ya dan los dos canales. Si no hay transición, el botón no se dibuja y una línea dice por qué |
| Selector de función | Base §4.10, como el selector de situación | Elegir cómo se ofrece cada función | Tres opciones por función (§4.5) | La opción «con IA» **no se dibuja** si no hay servidor y modelo guardados, o si el servidor es externo y la función no lo admite; una línea lo explica |
| Medición junto a la función | Primer arranque §4.5, como el requisito declarado | Poner **lo medido** al lado de la decisión | Qué se recomienda, de qué medición sale y con qué fecha | Asociada al selector. La marca «Recomendado» va sólo donde hay medición |
| Selector de tipo de servidor | Base §4.10 | Elegir con qué protocolo se habla con el servidor | Los tipos que el laboratorio sabe hablar, y la marca «Recomendado» en el único medido | **Sólo si hay más de un tipo** (§2.10); con uno solo se lee como texto. Cambiarlo y guardar devuelve las dos verificaciones a «sin verificar» |
| Campo de dirección | Base §4.6 | Escribir a qué servidor se conecta el laboratorio | La dirección guardada, de vuelta | Es el **único** lugar del producto donde se ve. Ningún mensaje la repite |
| Línea «Dónde corre» | Base §4.8, texto | Decir si el servidor es propio o externo | «Servidor propio» o «Servicio externo» | **La calcula el servicio** a partir de a dónde resuelve la dirección; el administrador no la declara, y por eso no puede declararla mal |
| Campo de la clave del servidor | Base §4.6 | Escribir la clave | **Nada**: nace siempre vacío | Sólo escritura. Sin conmutador de visibilidad sobre lo guardado, porque lo guardado no vuelve. A su lado, «Sin clave» o «Clave cargada el dd/mm/aaaa». Con una clave cargada, dejarlo vacío **la conserva**, y el campo lo dice (`M-08d`) |
| Acción de quitar la clave | Base §4.9, terciaria | Borrar la clave guardada | «Quitar la clave» | Sólo si hay una guardada (§2.10). Es un enlace que abre su diálogo por la dirección |
| Aviso de arrastre de la clave | Base §5, informativo | Declarar **antes** que cambiar la dirección borra la clave guardada | Texto fijo, bajo el campo de dirección (`M-08a`) | **Sólo si hay una clave guardada**: sin clave no hay nada que arrastrar. Asociado al campo por descripción accesible |
| Acciones de guardar | Base §4.9 | Guardar un bloque | El verbo exacto: «Guardar las funciones», «Guardar el servidor», «Guardar el modelo» | Un formulario por bloque. Inhabilitada con su texto en curso durante el envío |
| Acción «Verificar conexión» | Base §4.9, secundaria | Probar el servidor **guardado** | Verbo exacto | Formulario propio, separado del de guardar por una línea. No se dibuja sin dirección guardada |
| Acción «Verificar modelo» | Base §4.9, secundaria | Probar el modelo **guardado** | Verbo exacto | Ídem. Antes del acto declara cuánto puede tardar y a quién afecta |
| Acción «Volver a consultar» | Base §4.9, secundaria | Traer el resultado de una verificación del modelo en curso | Verbo que el producto ya usa | Vuelve a pedir la superficie. **No hay sondeo** |
| Renglón de resultado | Base §5 | Dejar a la vista la última verificación | Resultado, fecha y, si salió bien, tiempos | Queda hasta la verificación siguiente o hasta que cambie lo que se verificó |
| Aviso «verificar no es evaluar» | Base §5, informativo | Impedir que «verificado» se lea como «recomendado» | Texto fijo | **Siempre** junto al resultado del modelo. No se colapsa |
| Enlace «Usar los recomendados» | Base §4.9, terciaria | Llenar los campos del bloque con lo recomendado | — | **Carga y no guarda.** Es un enlace que vuelve a pedir la superficie con los recomendados puestos en los campos de **ese** bloque, y una banda informativa lo dice. Nunca pisa en silencio lo guardado; lo escrito sin guardar en ese bloque se reemplaza. Carga **sólo lo que lleva la marca «Recomendado»**: los valores iniciales no se tocan. Si el servidor ya dio su lista y el modelo recomendado no está, no lo carga y lo dice |
| Banda de resultado | Primer arranque §4.4 | Comunicar el resultado de un intento | Texto resuelto desde el motivo cerrado | Confirmación con rol de estado; error con rol de alerta |
| Banda de consecuencia | Base §5, atención | Declarar la consecuencia **antes** de guardar con la IA encendida, y qué viaja a un servicio externo | Texto fijo | En el mismo bloque donde se guarda. Reemplaza al diálogo cuando el formulario lleva la clave (§4.5) |
| Diálogo de encendido | Base §4.4 | Que encender sin verificar, o hacia afuera, no pase sin leer la consecuencia | La consecuencia y dos acciones | Confirmación **simple**. Se abre por la dirección, sin guion |
| Diálogo de funciones hacia un servicio externo | Base §4.4 | Que una función no empiece a mandar pedidos afuera sin que alguien lea qué viaja | Lo que viaja y lo que no (`M-09`), y dos acciones | Sólo con la IA **encendida**, un servicio externo y una función que pasa a «con IA». Confirmación simple. Se abre por la dirección, con la elección en ella: no lleva nada secreto |
| Bloque «Cambios recientes» | Base §4.3 | Dejar constancia de qué se tocó y cuándo. El almacén guarda además la cuenta; la superficie no la muestra, porque hay un solo administrador | Fecha, hora y un hecho de un conjunto cerrado | Sólo lectura. **Nunca** la clave, ni la respuesta del servidor, ni nada de un alumno |
| Aviso de falla en el armazón | Como el indicador por papel del armazón (`src/GeometriaFactory.Web/Components/Layout/WorkShell.razor:95-110`) | Que el administrador se entere | Qué pasa, qué reciben los alumnos y un enlace a esta superficie | Sólo para el administrador. No se cierra a mano: mientras dura la falla, se va cuando la causa desaparece; si la falla ya pasó, queda como aviso de falla pasada (`M-17b`) hasta que el administrador abre esta superficie |
| Sello de versión | [`Representacion-Sello-De-Version.md`](Representacion-Sello-De-Version.md) | Identificar la instancia | Versión legible | En el pie de la barra lateral |

**Lo que esta superficie no dibuja:** ninguna lista de servidores con alta y baja —hay **una** configuración, y una lista sin segundo elemento no es una lista—; ningún control para el razonamiento del modelo, la temperatura, la semilla, el tope de tokens, el prompt, las plantillas, el filtro ni las fichas, que son contrato o condiciones de la medición y no preferencias (`ai-layer/01-Especificacion-V1-Pistas.md:340,375`); ningún botón para **evaluar** un modelo, porque la batería corre fuera con su arnés; ningún selector de tipo de servidor mientras exista un solo tipo —se lee como texto; con dos, es el de §2.10—; ningún campo para base, administrador o llaves, que son del despliegue; y **ningún estimado de cuándo se recupera** un servidor que no responde.

**Lo que esta superficie tampoco vuelve a mostrar:** la clave del servidor, ni entera ni en parte.

## 4. Interacciones

### 4.1 Acciones

| Acción | Disparador | Resultado esperado | Precondición |
| --- | --- | --- | --- |
| Abrir la superficie | Destino «Configuración de IA», o el enlace del aviso de falla | Se pide la configuración y el estado de la IA | Sesión de administrador |
| Guardar las funciones | Acción primaria del bloque | Se guarda cómo se ofrece cada función. Rige desde el pedido siguiente. **Con la IA encendida y un servicio externo, pasar una función a «con IA» abre antes el diálogo que enumera qué viaja** (§2.9) | — |
| Guardar el servidor | Acción primaria del bloque | Se guardan dirección y, si se escribió, clave. Las dos verificaciones vuelven a «sin verificar». **Si cambió el servidor, la clave guardada se borra** | Dirección con forma válida y permitida; clave presente si el servidor es externo |
| Guardar el servidor con la IA encendida | Ídem | Además de lo anterior, el servicio **verifica la conexión en el mismo acto** y muestra el resultado. **Si el servidor guardado es un servicio externo y el anterior no lo era, o era otro, la IA se apaga en el mismo acto** (`M-16e`): volver a encenderla pasa por el diálogo que enumera qué viaja | La banda de consecuencia estuvo a la vista |
| Quitar la clave | Acción terciaria y su diálogo | La clave guardada se borra. Si el servidor es externo, la configuración queda incompleta y **la IA se apaga** | Hay una clave guardada |
| Guardar el modelo | Acción primaria del bloque | Se guardan el modelo y los límites. Si cambió el modelo, su verificación vuelve a «sin verificar»; si cambió sólo un límite, la medición se conserva y la comparación con el tiempo por pedido se recalcula. Con la IA encendida, el bloque lo avisa antes (`M-10c`) y, si el modelo no figura en la lista guardada del servidor, lo dice en el acto, sin salir a la red | Servidor guardado; valores dentro de rango |
| Usar los recomendados | Enlace del bloque | Los campos del bloque que tienen recomendado se llenan con él. **No se guarda nada**, y lo escrito sin guardar en ese bloque se reemplaza | — |
| Verificar conexión | Acción secundaria | §4.3 | Dirección guardada; ninguna verificación en curso |
| Verificar modelo | Acción secundaria | §4.3 | Modelo guardado; ninguna verificación en curso |
| Volver a consultar | Acción secundaria | Se vuelve a pedir la superficie, con el estado que tenga la verificación | Verificación del modelo en curso |
| Encender la IA | Interruptor | §4.4 | Configuración completa |
| Apagar la IA | Interruptor | §4.4 | IA encendida |
| Escribir en un campo | Tecleo | Sin ida y vuelta al servidor | — |
| Pedir la ruta sin ser administrador | Dirección directa | Vuelve a la ruta del papel de quien la pide, sin explicación | — |

**Por qué el estado se pinta con lo que devolvió el servicio.** La insignia, el interruptor que se ofrece y los renglones de resultado salen de la respuesta del servicio, no de lo que el navegador deduce del botón que se apretó. Es la regla de que no hay optimismo de interfaz ([`Experiencia-De-Uso.md`](Experiencia-De-Uso.md) §7).

### 4.2 Primera activación, sin reiniciar

| # | Paso | Estado de la IA después |
| --- | --- | --- |
| 0 | El despliegue fija base, administrador y llaves. El contenedor arranca sin IA y no pide nada | Sin configurar |
| 1 | El administrador abre la superficie. Ve «Sin configurar», sin alarma | Sin configurar |
| 2 | *Opcional, y no necesita servidor.* En **Funciones** elige ofrecer las pistas generales o las fichas, y guarda | Sin configurar. Las funciones ya se ofrecen |
| 3 | En **Servidor de modelos** escribe la dirección y, si corresponde, la clave. «Guardar el servidor» | Incompleta: falta el modelo. Conexión sin verificar |
| 4 | «Verificar conexión» | Conexión verificada. La lista de modelos llena el selector |
| 5 | En **Modelo y límites** elige el modelo. «Guardar el modelo» | Apagada. Modelo sin verificar |
| 6 | «Verificar modelo» | Modelo verificado, con sus tiempos y la comparación contra el tiempo por pedido |
| 7 | En **Funciones** elige cuál redacta con IA, y guarda | Apagada |
| 8 | «Encender la IA» | Encendida. El pedido siguiente de un alumno ya usa el modelo |

Los pasos 4 y 6 **no son obligatorios** (§4.6). El paso 8 dispara la precarga del modelo en segundo plano. Un pedido en curso termina con la configuración con la que empezó.

### 4.3 Los dos botones

| | «Verificar conexión» | «Verificar modelo» |
| --- | --- | --- |
| Sobre qué actúa | Sobre el servidor **guardado**, no sobre lo escrito sin guardar | Sobre el modelo **guardado** |
| Por qué sobre lo guardado | Para verificar lo escrito, la clave tendría que volver al navegador entre un paso y el otro, y eso está vedado (§7, restricciones) | Ídem |
| Qué prueba | Que la dirección está permitida, resuelve, acepta la conexión, contesta como el tipo declarado y acepta la clave. Para eso pide **la lista de modelos** | Que el modelo figura en la lista; que responde a **un pedido fijo del repositorio**, sin nada de ningún alumno, con las mismas opciones que producción; que la respuesta tiene la forma que el laboratorio sabe leer; y cuánto tarda la primera vez y ya cargado, **por función** |
| Qué no hace | No carga ningún modelo, no manda ningún texto, no usa el cupo de los alumnos | **No prueba que el modelo enseñe bien.** Lo dice siempre, junto al resultado |
| Qué responde, si sale bien | «Respondió», en cuánto y cuántos modelos ofrece. La lista queda guardada para el selector | Los tiempos y **la comparación con el tiempo por pedido guardado**. Si ya cargado tarda más, lo dice con su consecuencia |
| Qué responde, si sale mal | Un texto por motivo cerrado (§5.2). **Nunca** el cuerpo ni el texto de error del servidor | Ídem |
| Cuánto tarda | Una ida y vuelta. Tope propuesto de 5 s **[SIN MEDIR]**, por debajo de los 10 s que la pieza pública espera (`src/GeometriaFactory.Web/Integration/DataServiceClient.cs:103`) | No entra en esos 10 s: el frío del modelo más chico medido es de 13,3 s (`ai-layer/01-Especificacion-V1-Pistas.md:353`). Es **asíncrona**. Tope propuesto de 120 s **[SIN MEDIR]** |
| Cómo se ve la espera | El botón inhabilitado con «Verificando la conexión…» | La superficie vuelve en el acto con «Verificando el modelo. Empezó a las hh:mm.» y «Volver a consultar» |
| A quién afecta | A nadie | Ocupa el único cupo de pedidos al modelo (`src/GeometriaFactory.Api/Composition/CompositionRoot.cs:273`): mientras corre, un alumno que pida una pista recibe la general. **Se avisa antes**, en el renglón fijo del botón (`M-11`, §2.4) |
| Cuándo no se ofrece | Sin dirección guardada, o con otra verificación en curso; en el segundo caso una línea lo dice (`M-11d`) | Sin modelo guardado, o con otra verificación en curso |
| Qué la devuelve a «sin verificar» | Guardar otro tipo, otro servidor u otra clave | Lo anterior, o guardar otro modelo |

**Lo escrito sin guardar se pierde al verificar**, porque cada botón es un formulario propio y la superficie se vuelve a dibujar con lo guardado. Por eso la línea bajo cada botón lo dice —«Si cambiaste algo, guardá primero»— y por eso los botones de verificar viven **debajo** del pie de guardar, separados por una línea, y no al lado.

### 4.4 El interruptor

| Estado de la IA | Qué se ofrece | Confirmación | Después |
| --- | --- | --- | --- |
| Sin configurar | Nada. Una línea dice qué falta | — | — |
| Incompleta | Nada. El texto del estado dice qué falta | — | — |
| Apagada, con las dos verificaciones bien y servidor propio | «Encender la IA» | **Ninguna** | Encendida |
| Apagada, sin verificar o con la última verificación fallida | «Encender la IA» | Diálogo simple, con la consecuencia | Encendida |
| Apagada, con servicio externo | «Encender la IA» | Diálogo simple, **que enumera qué viaja**. Si además falta verificar o la verificación falló, el mismo diálogo suma esa consecuencia (`M-16`) | Encendida |
| Encendida, o encendida con fallas | «Apagar la IA», con el aviso de conservación al lado (`M-05c`) | **Ninguna** | Apagada |
| Encendida, y se guarda un servidor que pasa a ser servicio externo | Nada: lo hace el servicio al guardar | — | **Apagada**, con `M-16e` y su asiento. Encender de nuevo es la fila «Apagada, con servicio externo» |

- **Encender y apagar son un acto propio**, separado de guardar: un valor, un efecto.
- **Apagar no pide confirmación**: se deshace con un clic y deja a los alumnos en lo que el laboratorio contesta sin modelo. La confirmación de esta casa es proporcional a la pérdida ([`Wireframes-Panel-De-Cuentas.md`](Wireframes-Panel-De-Cuentas.md) §3), y acá no hay ninguna.
- **Apagar no pierde nada**: ni la dirección, ni la clave, ni el modelo, ni los límites, ni cómo se ofrece cada función, ni los resultados de las verificaciones, ni los cambios recientes.
- **Encender no se bloquea por lo medido.** El administrador es el Product Owner ([`Experiencia-De-Uso.md`](Experiencia-De-Uso.md) §1.1): la superficie le pone la medición al lado de cada función y deja el asiento «IA encendida» como constancia.
- **Si la configuración deja de estar completa, la IA se apaga** y queda asentado. No se vuelve a encender sola al completarla: encender es siempre un acto de una persona.
- **Si el servidor pasa a ser un servicio externo con la IA encendida, la IA se apaga**, por la misma regla: que algo empiece a salir del laboratorio es un encendido, y un encendido lo decide una persona que leyó qué viaja. El formulario del servidor lleva la clave y no admite un segundo paso (§4.5); apagar y pedir el encendido da la misma garantía sin mover la clave. Vale igual si lo que cambia no es lo guardado sino **a dónde resuelve** la dirección: lo comprueba el servicio en cada pedido (§7.5, fila 16).
- **Lo que un servicio externo no admite, no sale, diga lo que diga la elección guardada.** Hoy es la redacción de conceptos con IA (§7.5, fila 17): con un servicio externo el servicio la trata como «Contesta con las fichas». Lo hace cumplir el servicio en cada pedido; que el selector no dibuje la opción es sólo la mitad visible.

Cómo se combinan el interruptor y cada función:

| Cómo se ofrece la función | IA apagada | IA encendida |
| --- | --- | --- |
| «No se ofrecen» / «No se ofrece» | El control de la función no se dibuja para nadie | Ídem |
| «Generales del laboratorio» / «Contesta con las fichas» | El alumno recibe lo que el laboratorio contesta sin modelo | Ídem. **No sale ningún pedido** |
| «Redactadas por IA» / «Redacta con IA sobre las fichas» | Ídem la fila anterior. **La elección se conserva** | El alumno recibe la redacción del modelo y, si falla, lo de la fila anterior |

Los dos verbos del interruptor son de la IA; las funciones no se «encienden»: **se ofrecen** de una manera o de otra. Así ninguna línea dice «apagada» de dos cosas distintas.

### 4.5 Guardar, y por qué casi no hay diálogos

- **Un formulario por bloque**, enviado por petición y no por interactividad de componente, como las operaciones de `Panel-De-Cuentas` y por el mismo motivo: son escrituras del administrador.
- **Lo que guardar rechaza sin salir a la red:** una dirección mal formada o no permitida, un límite fuera de rango, y un servicio externo sin clave. Va junto al campo, y lo escrito se conserva, **salvo la clave**.
- **La consecuencia se declara antes del acto y en el mismo lugar**, como hace esta casa en el aprovisionamiento y en la provisoria. Con la IA encendida, el bloque del servidor lleva una banda de atención fija que dice qué pasa al guardar. Bajo la dirección, una línea fija dice que cambiarla borra la clave guardada.
- **Por qué una banda y no un diálogo al guardar el servidor.** Un diálogo después de escribir obligaría a guardar la clave en algún lado entre el envío y la confirmación, o a devolverla al navegador; las dos cosas están vedadas. La banda previa cumple lo mismo sin mover la clave.
- **Los únicos diálogos** son el de encender —cuando falta verificar, cuando la verificación falló o cuando el servidor es externo—, el de **Funciones** hacia un servicio externo con la IA ya encendida, y el de quitar la clave. Los tres se abren por la dirección, sin guion, y ninguno pide transcribir nada.
- **Ningún camino lleva contenido a un servicio externo sin que alguien haya leído qué viaja.** Los caminos son tres y cada uno tiene su paso: encender con un servicio externo (diálogo de encendido); pasar una función a «con IA» con la IA ya encendida y un servicio externo (diálogo de **Funciones**, que puede existir porque ese formulario no lleva la clave); y guardar un servidor que pasa a ser externo con la IA encendida (la IA se apaga y vuelve al primer camino).

### 4.6 Guardar sin verificar

- **Guardar nunca exige verificar.** Una verificación puede fallar por algo pasajero, y bloquear el guardado obligaría a reescribir la clave.
- Guardado sin verificar: el renglón dice «sin verificar» y el paso siguiente está a la vista.
- Guardado con la verificación fallida: quedan el motivo y la fecha hasta la verificación siguiente.
- Lo que no se puede hacer sin verificar es **encender sin leer la consecuencia** (§4.4).

### 4.7 Los tres casos del Product Owner

| Caso | Camino | Qué cambia respecto de §4.2 | De qué depende |
| --- | --- | --- | --- |
| **1a. La organización no provee IA y no se quiere un servicio externo** | Ninguno | No hay nada que hacer: «Sin configurar» es un estado válido. En **Funciones** se pueden ofrecer las pistas generales y las fichas | De nada |
| **1b. La organización no provee IA y se usa un servicio externo con clave** | §4.2, con el tipo de servidor que corresponda. Dibujado en §2.10 | `https` obligatorio. Clave obligatoria. La línea «Dónde corre» dice «Servicio externo». La redacción de conceptos con IA **no se ofrece** mientras no se decida si la pregunta del alumno puede salir (§7.5, fila 17). El diálogo de encendido enumera qué viaja. **Ningún modelo externo lleva la marca «Recomendado»** hasta que alguien lo mida | De que exista el segundo tipo de servidor; del presupuesto; y de la decisión sobre el contenido de alumnos |
| **2. Otro servidor local** | §4.2, con la dirección del servidor nuevo | Clave optativa. El modelo recomendado se ofrece con una salvedad a la vista: **sus tiempos son del servidor donde se midió**. «Verificar modelo» informa los de éste | De nada |
| **3. Pasar de un servidor a otro** | Editar **Servidor de modelos** y guardar; elegir el modelo; verificar | **Hay una sola configuración.** Con la IA apagada, el cambio no afecta a nadie. Con la IA encendida, la banda lo dice antes, el servicio verifica la conexión al guardar y, si el modelo guardado no está en el servidor nuevo, lo dice en el acto. Cambiar de servidor **borra la clave guardada**: la clave de un servidor no viaja nunca a otro. Volver al anterior es cargarlo de nuevo, con su clave. **Si el servidor nuevo es un servicio externo, la IA queda apagada al guardar** y se enciende con su diálogo: es un clic más, y ningún reinicio. Si el cambio es de **tipo**, es el selector de §2.10 | De nada entre servidores del mismo tipo; del segundo tipo de servidor, si el cambio es de tipo |

**La alternativa del caso 3 que no se tomó:** dos configuraciones, «en uso» y «en preparación», con una acción que las intercambia. Volver sería un clic y no pediría la clave. Cuesta el doble de estados y de pruebas, y este producto tiene un administrador, decenas de alumnos y una respuesta sin modelo que siempre llega: un minuto de cambio no deja a nadie sin respuesta.

### 4.8 La falla en uso

| # | Qué pasa | Qué ve el alumno | Qué ve el administrador |
| --- | --- | --- | --- |
| 1 | Un pedido al modelo no vuelve, vuelve vacío o tarda más que el tiempo por pedido | Lo de siempre: «Pista general del laboratorio», o la ficha. **Ninguna línea dice que falló la IA** | Nada todavía |
| 2 | Se repite una cantidad de veces seguidas **[SIN MEDIR]** | Ídem, y **sin esperar**: el laboratorio deja de consultar al servidor por un plazo **[SIN MEDIR]** | El aviso del armazón, en cualquier superficie de su panel. En esta superficie, «Encendida, con fallas», con qué pasó, desde cuándo, cuántas veces y qué hacer |
| 3 | Pasa el plazo. El laboratorio deja pasar un pedido de prueba | Ídem | Ídem |
| 4a | El pedido de prueba sale bien | Vuelve a recibir la redacción del modelo | El aviso de falla **se va solo**. En esta superficie, una línea dice a qué hora volvió a responder. Queda asentado. **Si el administrador no abrió esta superficie desde que empezó la falla**, el armazón lleva el aviso de falla pasada (`M-17b`) hasta que la abre |
| 4b | Sale mal | Ídem el paso 2 | Ídem el paso 2 |

- **Qué cuenta como falla:** que el servidor no responda, que tarde más que el tiempo por pedido, o que la respuesta venga vacía. **No cuenta** que el cupo esté ocupado —es carga— ni que el filtro rechace una redacción —el modelo contestó—.
- **«Tardó más» lleva texto propio**, porque casi nunca significa que el servidor se cayó: significa que el modelo es lento para ese servidor, y la salida es otra (`M-18b`).
- **Límite declarado: el administrador se entera cuando entra**, también de una falla que ya pasó. El producto no tiene correo ni canal de soporte ([`Experiencia-De-Uso.md`](Experiencia-De-Uso.md) §8.3). Para este producto alcanza, porque el alumno recibe siempre una respuesta.
- **El docente, en el asistente de conceptos,** ve la ficha y una línea que el alumno no ve y que lo trae acá (`M-21`).

## 5. Estados

### 5.1 Estados de la superficie

| Estado | Condición que lo produce | Representación esperada |
| --- | --- | --- |
| **Vacío** | **No aplica** a la superficie: no presenta una colección, salvo «Cambios recientes» | Ese bloque, sin asientos, dice «Todavía no hay cambios.» |
| **Cargando** | La superficie está en camino | **NO APLICA: esta superficie es de render estático**, como `Panel-De-Cuentas` desde el 2026-08-31. El servidor entrega el documento completo o nada. Se declara para que la ausencia sea deliberada |
| **Sin IA** | Nada cargado. Es como nace | §2.1. Insignia neutra, sin banda de atención y sin interruptor |
| **Incompleta** | Hay servidor guardado y falta el modelo, o la clave siendo externo | Insignia neutra y **qué falta**, de un conjunto cerrado (`M-02`) |
| **Con servicio externo** | La dirección guardada resuelve fuera de la red del laboratorio | §2.10. «Dónde corre: servicio externo», clave obligatoria, banda fija en **Funciones** con lo que viaja (`M-09`) y la redacción de conceptos con IA sin ofrecer (`M-09b`) |
| **Con datos escritos y requisito no cumplido** | Guardar rechazó un campo sin salir a la red | Borde de peligro en el campo, el texto junto a él, enunciado igual que el requisito declarado, y lo escrito a la vista, **salvo la clave** |
| **Guardando** | Un bloque se está guardando | Acción inhabilitada con su texto en curso. **Previene el doble envío** |
| **Guardado** | El bloque se guardó | Banda de confirmación en ese bloque, que dice desde cuándo rige (`M-06`) |
| **Recomendados cargados sin guardar** | Se activó «Usar los recomendados» | Los campos del bloque con lo recomendado y una banda informativa: no se guardó nada (`M-06b`) |
| **Verificando la conexión** | La verificación está en curso | §2.3. Botón inhabilitado con su texto |
| **Conexión verificada** | El servidor respondió como se esperaba | §2.4. Renglón con fecha, tiempo y cantidad de modelos |
| **Conexión fallida** | Un motivo cerrado | §2.5. Banda de error con qué pasó, por qué y qué hacer; renglón con el motivo en palabras y la fecha |
| **Verificando el modelo** | La verificación corre en el servicio | §2.3. Renglón con la hora de inicio y «Volver a consultar». La otra verificación no se ofrece |
| **Modelo verificado, dentro del tiempo** | Respondió y ya cargado tarda menos que el tiempo por pedido | §2.4, con el aviso «verificar no es evaluar» |
| **Modelo verificado, fuera del tiempo** | Respondió y ya cargado tarda más | Banda de atención con la consecuencia y las dos salidas (`M-13b`), y el mismo aviso |
| **Modelo fallido** | Un motivo cerrado | §2.5 |
| **Límite de verificaciones** | Demasiadas verificaciones seguidas | Banda de error con cuánto esperar (`M-15k`) |
| **Apagada** | Interruptor apagado y configuración completa | §2.7. Insignia neutra, aviso de conservación y «Encender la IA» |
| **Confirmación de encendido pendiente** | Diálogo de encendido abierto | §2.9. Dos acciones, sin transcripción, con la consecuencia a la vista |
| **Encendida** | Interruptor encendido, completa y sin fallas recientes | §2.6. Insignia de éxito, qué función la usa, el aviso de conservación (`M-05c`) y «Apagar la IA» |
| **Encendida y sin función que la use** | Ídem, y ninguna función está en «con IA» | Una línea lo dice y lleva a **Funciones** (`M-05b`) |
| **Encendida, con fallas** | El laboratorio dejó de consultar al servidor | §2.8. Insignia de atención y el detalle por causa (`M-18a` a `M-18c`) |
| **Recuperada** | El pedido de prueba salió bien | Vuelve a «Encendida», con una línea que dice a qué hora (`M-19`) |
| **Falla pasada, sin ver** | La falla empezó y terminó sin que el administrador abriera esta superficie | En el armazón, el aviso de falla pasada (`M-17b`), informativo y con el mismo enlace. Se va al abrir esta superficie |
| **Apagada por quedar incompleta** | Se quitó algo que la configuración necesita | Insignia «Incompleta» y la línea que lo explica (`M-16d`) |
| **Apagada por pasar a un servicio externo** | Con la IA encendida se guardó un servidor que es servicio externo, o la dirección guardada pasó a resolver afuera | Insignia «Apagada», la línea que lo explica (`M-16e`) y «Encender la IA», que abre el diálogo que enumera qué viaja |
| **Valores de IA en el entorno** | El despliegue todavía trae valores de IA en su configuración | Banda informativa fija arriba del primer bloque (`M-04`). No bloquea nada |
| **Sin llave para cifrar** | Al despliegue le falta la llave con que se cifra la clave | El resto se guarda; la clave no, y el bloque lo dice (`M-08`) |
| **Sin acción disponible** | El estado no admite la acción | **El control no se dibuja**, y una línea lo explica cuando la ausencia puede leerse como falla |
| **Sin sesión** | La ruta se pidió sin sesión | La misma banda informativa con enlace a `Ingreso` que usa `Panel-De-Cuentas`. Ningún campo se dibuja |
| **Indisponible** | El servicio de datos no responde | Aviso de indisponibilidad en lugar de los bloques, con su reintento de verbo propio, como en las superficies hermanas: «Reintentar traer la configuración de IA». **Nunca la configuración vieja.** Si había datos escritos, quedan a la vista, salvo la clave. Ver [`Wireframes-Estado-Degradado-Y-Reconexion.md`](Wireframes-Estado-Degradado-Y-Reconexion.md) |
| **Reconectando** | Se corta el circuito | **NO APLICA: render estático.** No hay circuito que se pueda cortar |

### 5.2 Textos de cada estado

Tres partes en cada uno: qué pasó, por qué y qué hacer ([`DX-Error-Messages.md`](DX-Error-Messages.md) §1, principio 1, y §5 para el tono; [`Experiencia-De-Uso.md`](Experiencia-De-Uso.md) §8.2). **El motivo cerrado decide qué texto se muestra; el motivo no se muestra.** Ninguno repite la dirección, la clave, el nombre del modelo, un código ni el texto que devolvió el servidor.

**El estado de la IA.**

| Id | Cuándo | Texto |
| --- | --- | --- |
| `M-01` | Sin configurar | «La IA no está configurada. El laboratorio funciona completo sin ella: las pistas generales y las fichas de conceptos no la necesitan.» |
| `M-02` | Incompleta | «Falta {elegir el modelo / la clave del servidor}. {Cargalo / Cargala} y guardá para poder encender la IA.» |
| `M-03` | Apagada | «La IA está apagada. La configuración quedó guardada: podés encenderla cuando quieras.» |
| `M-04` | Llegan valores de IA por el entorno | «El despliegue trae valores de IA en su configuración. El laboratorio ya no los lee: la IA se configura acá.» |
| `M-05` | Encendida | «La IA está encendida. Pistas: {cómo se ofrecen}. Asistente de conceptos: {cómo se ofrece}.» |
| `M-05c` | Junto a «Apagar la IA», siempre | «Apagarla no borra nada: la configuración queda guardada.» |
| `M-05b` | Encendida y ninguna función la usa | «La IA está encendida, pero ninguna función la usa. Elegí en Funciones cuál redacta con IA.» |

**Guardar.**

| Id | Cuándo | Texto |
| --- | --- | --- |
| `M-06` | Guardado | «{Funciones guardadas / Servidor guardado / Modelo guardado}. Rige desde el próximo pedido, sin reiniciar nada.» |
| `M-06b` | Recomendados cargados | «Cargamos los valores recomendados en el formulario. Todavía no se guardó nada: revisalos y guardá.» |
| `M-07` | Dirección no permitida | «Esa dirección no se puede usar. El laboratorio no se conecta a direcciones de enlace local ni a sí mismo. Escribí la dirección del servidor de modelos, con http o https.» |
| `M-07b` | Servicio externo sin `https` | «Un servicio externo tiene que usar https. Sin eso, la clave del servidor viajaría a la vista. Revisá la dirección.» |
| `M-07c` | Límite fuera de rango | «El tiempo por pedido va de 1 a 9 segundos.» · «Las observaciones por pedido van de 1 a 5.» Son el requisito declarado, dicho igual |
| `M-08` | Falta la llave del despliegue | «No se puede guardar la clave del servidor. Al laboratorio le falta la llave con la que la cifra, que se fija al desplegar. El resto de la configuración sí se guarda.» |
| `M-08a` | Siempre, bajo la dirección, si hay clave guardada | «Si cambiás la dirección, la clave del servidor guardada se borra: una clave no se manda a un servidor distinto del que la recibió.» |
| `M-08b` | Se guardó otro servidor | «Cambiaste el servidor, así que se borró la clave guardada. Si el servidor nuevo pide clave, escribila y guardá.» |
| `M-08d` | Bajo el campo de la clave, si hay clave guardada | «Se guarda cifrada y no se vuelve a mostrar. Dejala vacía para conservar la que está cargada.» |
| `M-09` | Diálogo de encendido con servicio externo, diálogo de **Funciones** hacia un servicio externo, y banda fija en **Funciones** mientras el servidor sea externo | «Este servidor está fuera de la red del laboratorio. Con las pistas redactadas por IA, por cada advertencia viajan el tipo de figura, si es área o volumen, el valor que declaró el alumno y si es mayor o menor que el esperado. No viajan el trabajo, el nombre ni el correo de nadie.» |
| `M-09b` | Asistente de conceptos, con servicio externo | «La redacción de conceptos con IA no está disponible con un servicio externo: mandaría afuera la pregunta que escribe el alumno. El asistente sigue contestando con las fichas.» |
| `M-10` | Banda fija en **Servidor de modelos**, con la IA encendida | «La IA está encendida. Al guardar, los pedidos siguientes van al servidor nuevo. Si no responde, los alumnos reciben la pista general hasta que lo corrijas.» |
| `M-10c` | Banda fija en **Modelo y límites**, con la IA encendida | «La IA está encendida. Al guardar, los pedidos siguientes usan el modelo nuevo. Si no responde a tiempo, los alumnos reciben la pista general hasta que lo corrijas.» |
| `M-10b` | Diálogo de quitar la clave | «La clave guardada se borra. Si el servidor la pide, vas a tener que escribirla de nuevo.» Y, en banda informativa: «El resto de la configuración se conserva.» Con servicio externo suma: «Sin clave, la IA se apaga hasta que cargues otra.» |

**Verificar.**

| Id | Cuándo | Texto |
| --- | --- | --- |
| `M-11` | Bajo «Verificar modelo», a continuación de `M-11c` | «Puede tardar hasta {n} minutos. Mientras tanto, un alumno que pida una pista recibe la pista general.» |
| `M-11b` | En curso | «Verificando el modelo. Empezó a las {hh:mm}.» |
| `M-11c` | Bajo cada botón de verificar | «Verifica el {servidor / modelo} guardado. Si cambiaste algo, guardá primero.» |
| `M-11d` | En **Servidor de modelos**, mientras se verifica el modelo | «Hay una verificación del modelo en curso. Cuando termine vas a poder verificar la conexión.» |
| `M-12` | Conexión bien | «El servidor respondió en {n} ms y ofrece {n} modelos.» |
| `M-12b` | Sin dirección guardada | «Para verificar, primero guardá la dirección del servidor.» |
| `M-13` | Modelo bien, dentro del tiempo | «El modelo respondió: {n} s la primera vez. Ya cargado, {n} s en pistas y {n} s en conceptos. El tiempo por pedido es de {n} s.» |
| `M-13b` | Modelo bien, fuera del tiempo | «El modelo respondió, pero ya cargado tardó {n} s en {pistas / conceptos} y el tiempo por pedido es de {n} s. Con estos valores, los alumnos van a recibir casi siempre {la pista general / la ficha}. Podés elegir un modelo más chico, usar un servidor más rápido o dejar esa función sin IA en Funciones.» El modelo es uno para las dos funciones: cambiarlo por una cambia la otra, y la tercera salida es la que no la toca |
| `M-14` | **Siempre**, bajo el resultado del modelo | «Verificar prueba que el modelo responde y cuánto tarda. No prueba que sus pistas sean correctas: eso lo dice la medición.» |
| `M-15a` | La dirección no resuelve | «No se encontró el servidor. El nombre de la dirección no lleva a ninguna parte. Revisá cómo está escrita.» |
| `M-15b` | No responde | «El servidor no respondió. Puede estar apagado, o el puerto puede ser otro. Revisá que esté en marcha y volvé a verificar.» |
| `M-15c` | La conexión tardó demasiado | «El servidor no contestó a tiempo. Volvé a verificar; si se repite, revisá el servidor.» |
| `M-15d` | Certificado no válido | «La conexión segura con el servidor no se pudo establecer. Su certificado no es válido para esa dirección. Revisá la dirección o el certificado del servidor.» |
| `M-15e` | El servidor deriva a otra dirección | «El servidor contestó derivando a otra dirección, y el laboratorio no sigue derivaciones. Escribí la dirección final.» |
| `M-15f` | Clave rechazada | «El servidor rechazó la clave. Puede estar vencida o ser de otra cuenta. Cargá la clave del servidor de nuevo y guardá.» |
| `M-15g` | Responde, y no como ese tipo | «El servidor respondió, pero no como un servidor de tipo {tipo}. Revisá el tipo elegido y la dirección.» |
| `M-15h` | El modelo no está | «El servidor no tiene ese modelo. Elegí uno de la lista, o cargalo en el servidor y volvé a verificar.» |
| `M-15i` | Respuesta vacía o con otra forma | «El modelo respondió, pero no con la forma que el laboratorio sabe leer. Con este modelo los alumnos recibirían la pista general. Elegí otro modelo.» |
| `M-15j` | Cupo ocupado | «El modelo está atendiendo otro pedido. Volvé a verificar en un momento.» |
| `M-15k` | Límite de verificaciones | «Ya hiciste varias verificaciones seguidas. Esperá un rato y volvé a verificar.» Sin cifra: el límite está **[SIN MEDIR]** |

**El interruptor.**

| Id | Cuándo | Texto |
| --- | --- | --- |
| `M-16` | Diálogo de encendido, sin verificar o con falla | «{La conexión no se verificó / El modelo no se verificó / La última verificación falló el {fecha}}. Si el servidor no responde, cada alumno espera hasta {n} s y recibe la pista general.» Acciones: «Encender la IA» y «Cancelar» |
| `M-16b` | Se encendió | «IA encendida. Rige desde el próximo pedido.» |
| `M-16c` | Se apagó | «IA apagada. La configuración quedó guardada.» |
| `M-16d` | Se apagó por quedar incompleta | «La IA se apagó porque la configuración quedó incompleta. Completala y encendela de nuevo.» |
| `M-16e` | Se apagó porque el servidor pasó a ser un servicio externo | «La IA se apagó porque el servidor de modelos ahora está fuera de la red del laboratorio. Para que los pedidos salgan hacia él, encendela de nuevo.» |

**La falla en uso, para el administrador.**

| Id | Cuándo | Texto |
| --- | --- | --- |
| `M-17` | Aviso del armazón | «La IA está encendida y no está respondiendo. Mientras tanto, los alumnos reciben la pista general y las fichas. Revisá la configuración de IA.» Con enlace a esta superficie |
| `M-17b` | Aviso del armazón, falla pasada y sin ver | «La IA dejó de responder el {fecha} a las {hh:mm} y volvió a responder a las {hh:mm}. Mientras tanto, los alumnos recibieron la pista general y las fichas.» Con enlace a esta superficie; se va al abrirla |
| `M-18a` | El servidor no responde | «El servidor de modelos no respondió {n} veces desde las {hh:mm} del {fecha}. El laboratorio dejó de consultarlo y vuelve a probar a las {hh:mm}. Mientras tanto, los alumnos reciben la pista general y las fichas. Verificá la conexión.» |
| `M-18b` | Tarda más que el tiempo por pedido | «El modelo tardó más que el tiempo por pedido {n} veces desde las {hh:mm}. Los alumnos reciben la pista general y las fichas. Verificá el modelo para ver cuánto tarda.» |
| `M-18c` | Clave rechazada | «El servidor rechazó la clave desde las {hh:mm} del {fecha}. Los alumnos reciben la pista general y las fichas. Cargá la clave del servidor de nuevo.» |
| `M-19` | Se recuperó | «El servidor de modelos volvió a responder a las {hh:mm}.» |

`M-18a` dice **cuándo vuelve a probar el laboratorio**, que es un hecho propio, y no cuándo se recupera el servidor, que nadie sabe.

**Lo que ven el alumno y el docente fuera de esta superficie.**

| Id | Quién | Cuándo | Texto |
| --- | --- | --- | --- |
| — | Alumno | Pista sin modelo, o con falla | **No cambia:** «Pista general del laboratorio» (`src/GeometriaFactory.Web/Components/Shared/HintsPanel.razor:56`) |
| — | Alumno | El pedido de pistas no vuelve | **No cambia:** «No pudimos traer pistas para esta advertencia. Tu trabajo ya quedó guardado.» (`HintsPanel.razor:45`) |
| `M-20` | Alumno | Conceptos, y la redacción no está o falló | **Ninguna línea**: se muestra la ficha. Reemplaza al texto que hoy nombra una clave de configuración (`src/GeometriaFactory.Application/Concepts/ConceptAnswer.cs:150-151`) |
| `M-21` | Administrador | Ídem | «La redacción con IA no está en uso. Te mostramos la ficha. Podés revisarla en la configuración de IA.» |

Al alumno no se le dice que «falló la IA»: no puede hacer nada con eso, y el rótulo de origen de la pista ya le dice quién la escribió.

## 6. Versión angosta

Punto de quiebre principal en 768 px [ASUNCIÓN].

- **La barra lateral pasa a franja superior**, como en las demás superficies del shell de trabajo. Con cuatro destinos, la franja del administrador ocupa **dos renglones** en el dibujo de §2.1; cuántos ocupa de verdad a 390 px está **[SIN MEDIR]**, y de esa medida depende la alternativa de §1.1.
- **Los cinco bloques toman el ancho disponible** y conservan su orden.
- **La insignia del estado de la IA baja debajo del título** del primer bloque cuando no entra en el mismo renglón, y no se recorta.
- **Los pies de acciones se apilan con la primaria arriba** y a ancho completo. «Usar los recomendados» queda debajo de guardar.
- **Los botones de verificar pasan a ancho completo**, debajo de su renglón de resultado.
- **La dirección y el nombre del modelo se parten sin desplazamiento horizontal.** Son los dos valores largos de la superficie y no tienen espacios donde cortar.
- **«Clave del servidor» y su situación** —«Sin clave» o «Clave cargada el…»— se apilan.
- **El aviso «verificar no es evaluar», el aviso de conservación junto a «Apagar la IA», lo que viaja a un servicio externo, la línea que dice que cambiar la dirección borra la clave y la banda de consecuencia no se colapsan ni se recortan en ningún ancho.**
- **Los asientos de «Cambios recientes»** pasan a dos renglones: fecha y hora arriba, el hecho abajo.
- Los diálogos pasan a ocupar el ancho disponible.
- **El aviso de falla del armazón** va arriba del contenido, debajo de la franja, y su enlace queda en renglón propio.
- Legible sin desplazamiento horizontal a 320 px.

## 7. Notas de implementación

**Accesibilidad.** Encabezado de primer nivel con el nombre de la superficie; cada bloque, un encabezado de segundo nivel. La insignia lleva texto siempre, y el interruptor nombra en su rótulo lo que hace, de modo que el estado va por dos canales. Cada selector de función lleva su etiqueta visible, y la medición que lo acompaña se asocia por descripción accesible, **para que se anuncie antes de elegir**. La línea que dice que cambiar la dirección borra la clave se asocia al campo de dirección por la misma vía. El campo de la clave declara su propósito para que el gestor del navegador no ofrezca guardar ni completar una contraseña de cuenta. Las bandas de error se anuncian como alerta y las de confirmación como estado. El aviso del armazón se anuncia como **estado y no como alerta**: aparece en cada superficie mientras dure la falla, y una alerta repetida en cada carga interrumpe sin agregar nada. Los diálogos toman el foco al abrirse, lo confinan y lo devuelven al control que los abrió; se cierran con la tecla de escape. Tras un rechazo, el foco va al primer campo inválido. Objetivos de toque de al menos 24×24 px.

**Performance percibida.** Guardar y verificar la conexión son acciones puntuales: control inhabilitado con su texto en curso. **Verificar el modelo no promete una duración que la topología no garantiza**: declara un tope antes del acto y, en curso, la hora de inicio; no dibuja una cuenta regresiva ni una barra de avance. No hay esqueleto, porque en render estático no existe el instante que un esqueleto ocupa.

**Internacionalización.** Español rioplatense, segunda persona. Vocabulario que esta superficie acuña y que entra al glosario antes de construirse:

| Se escribe | No se escribe | Por qué |
| --- | --- | --- |
| **servidor de modelos**, **tipo de servidor** | «proveedor», como rótulo | El administrador elige un protocolo y una dirección, no una marca |
| **clave del servidor**, siempre calificada | «clave», a secas | En esta casa «clave» ya nombra la contraseña de una cuenta ([`Wireframes-Credencial-Propia.md`](Wireframes-Credencial-Propia.md) §2, tercer esquema; [`Wireframes-Panel-De-Cuentas.md`](Wireframes-Panel-De-Cuentas.md) §2, orientación posterior) |
| **verificar** | «probar», «validar», «testear» | «Error de validación» es del trabajo del alumno |
| **encender**, **apagar**, sólo para la IA | «habilitar», «activar» | «Habilitar» es de las cuentas |
| **se ofrece** / **no se ofrece**, para una función | «encendida» o «apagada», para una función | Para que «apagada» no se diga de dos cosas |
| **estado de la IA**, siempre calificado | «estado», a secas; «situación» | «Estado» es del trabajo y «situación» es de la cuenta |
| **recomendado**, sólo con medición y fecha; **valor inicial**, para el que trae el laboratorio sin medición | «por defecto», «sugerido» | Un recomendado sin medición es una opinión con marca |
| **servidor propio**, **servicio externo** | «local», «remoto», «en la nube» | Dicen de quién es, que es lo que gobierna la clave y lo que viaja |

**Restricciones de arquitectura.** La superficie es de **render estático**, con un formulario por operación, su testigo contra falsificación y envío por petición; el guion del navegador no sale a la red y **no hay sondeo** (RA-01), y por eso la verificación larga se consulta volviendo a pedir la superficie. **La clave del servidor es de sólo escritura**: ninguna respuesta la trae, ni entera ni en parte; no se escribe en el almacenamiento del navegador, ni en registros, ni en los cambios recientes, ni en ningún mensaje; se guarda cifrada con una llave que no vive en el almacén; y queda **atada al servidor que la recibió**: si cambian el esquema, el nombre o el puerto de la dirección, se borra en el mismo acto. **La dirección y el nombre del modelo se ven sólo en sus campos de esta superficie**, con sesión de administrador: es la única excepción a RA-03 y a `ADR-14015` (`../../../Producto/Adrs/ADR-14015-El-Motivo-De-Habilitacion-De-La-IA-Se-Ve-En-Estado.md:28`), y tiene que quedar escrita en la decisión de arquitectura. **La respuesta del servidor de modelos no se refleja**: al navegador llegan un motivo cerrado, un tiempo, una cantidad y los nombres de modelo, que se pintan como texto y con tope de cantidad y de largo. La pieza pública **acota y no hace cumplir**: quien verifica el papel es el servicio de datos en cada solicitud, y la ruta nueva entra a la lista de inclusión del guardián de sesión (`src/GeometriaFactory.Web/Services/PanelSessionGateMiddleware.cs:17-23`). **Lo que puede salir hacia un servicio externo lo hace cumplir el servicio de datos en cada pedido**, no el selector que deja de dibujar una opción. **A qué direcciones se deja apuntar** es una regla del servicio que esta superficie sólo traduce a `M-07`, `M-07b` y `M-15e`; quién la escribe y qué riesgo queda están en §7.5, fila 22. El estado de la IA y cómo se ofrece cada función **los lee la pieza pública del servicio de datos en cada pedido de página**, no de su propia configuración.

### 7.5 Lo que queda abierto, y quién lo cierra

Dueños: **A1**, la decisión de arquitectura que reemplaza la configuración de la IA por entorno; **C1**, la construcción del servicio; **C2**, la construcción de la superficie; **K1**, los conocimientos de diseño; **V1**, la verificación y la refutación; y el **Product Owner**.

| # | Qué queda abierto | Dueño | Qué rige mientras tanto |
| --- | --- | --- | --- |
| 1 | La capacidad no tiene caso de uso ni fila en el `PRODUCT-INTAKE`, que es un documento humano | Product Owner; A1 lo eleva | Este documento traza al pedido del 2026-12-11 |
| 2 | Qué parte de `ADR-14007` se deroga, y si el entorno deja de configurar la IA del todo o queda como respaldo sólo en desarrollo | A1 | Este documento supone que el entorno deja de leerse (`M-04`) |
| 3 | La excepción a `ADR-14015` y a RA-03: dirección y modelo, visibles sólo en sus campos | A1 | Ningún mensaje ni captura los repite |
| 4 | Si entra un segundo tipo de servidor, el que habla el protocolo compatible con OpenAI | A1 | Con un solo tipo, se lee como texto y no hay selector. El caso 1b no se puede recorrer, **y queda dibujado en §2.10** para que construirlo no pida otra mesa |
| 5 | Con qué llave se cifra la clave del servidor y cómo se deriva | A1 | Recomendación de la mesa: una llave del despliegue, por la misma vía que la de firma, y nunca en el volumen del almacén |
| 6 | Si la dirección de bucle local se admite sólo en desarrollo | A1 | Recomendación de la mesa: sí. `M-07` ya lo dice |
| 7 | Qué dicen la superficie de estado y el punto de salud, que hoy leen el entorno y nombran una clave de configuración (`src/GeometriaFactory.Web/Components/Pages/Status.razor:52-58`) | A1 lo define; C1 lo rehace | Recomendación de la mesa: cuatro palabras sin detalle —«Sin configurar», «Incompleta», «Apagada», «Encendida»—. «Con fallas» y «qué falta» son sólo del administrador |
| 8 | Los nombres nuevos, que entran a la norma **antes** del código (`ADR-14010`): el componente, la ruta, el icono, los formularios y los tipos del servicio | A1 | Propuestos: superficie `Configuracion-De-IA`, componente `AiConfiguration`, ruta `/configuracion-ia`, prefijo de identificadores `ai-` |
| 9 | Que nada sea «del arranque»: la configuración se lee una vez por pedido, la precarga corre al encender, y la pieza pública deja de leer sus propios valores de IA | C1 | — |
| 10 | La verificación del modelo en segundo plano, con su estado y la lista de modelos guardados | C1 | — |
| 11 | Todo lo **[SIN MEDIR]**: el tope de «Verificar conexión» (5 s propuestos) y de «Verificar modelo» (120 s); cuántas fallas seguidas abren el corte y cuánto dura; el límite de verificaciones por minuto; cuántos asientos se guardan y cuántos se muestran; las observaciones por pedido con el tiempo vigente; el piso del tiempo por pedido | C1, con una corrida propia | Ningún número de este documento se da por bueno. Ninguno se traslada de otro producto |
| 12 | La tabla de destinos por papel y la fila de Hick de [`Experiencia-De-Uso.md`](Experiencia-De-Uso.md); la fila «No aplica» del catálogo de configuración en ese documento y en [`README.md`](README.md) §7, cuyo contenido no está en este repositorio **[SIN VERIFICAR]**; el vocabulario de §7 en [`Glosario-UX.md`](Glosario-UX.md); los recuentos de la sección | K1, y A1 para la fila del catálogo | Rige este documento, que declara la diferencia en lugar de callarla |
| 13 | **Esta superficie no tiene maqueta aprobada ni filas en [`Linea-Base-Visual.md`](Linea-Base-Visual.md).** Está sin validar visualmente, que no es lo mismo que prohibida ni que aprobada | C2 la construye; el Product Owner la mira | Se construye desde este documento en su versión vigente, como se hizo con el reseteo de contraseña (`Linea-Base-Visual.md` §6.1), y se suma a la misma iteración 5 de maqueta que ese apartado ya pide |
| 14 | Cuatro destinos en la franja angosta, a 390 px | C2 mide | La alternativa de §1.1 queda lista |
| 15 | El texto para el alumno que hoy nombra una clave de configuración | C1 | `M-20` y `M-21` |
| 16 | La refutación: la clave atada al servidor (cambiar sólo el puerto, sólo el esquema, las mayúsculas del nombre, un nombre que resuelve a otra dirección); que la respuesta del servidor no se refleje en ningún mensaje; el cambio en caliente con un pedido en curso; la verificación ocupando el cupo; el aviso que no se va cuando la causa desaparece; que **ninguno de los tres caminos** hacia un servicio externo (§4.5) se pueda recorrer sin su paso, tampoco armando la solicitud a mano; que una elección guardada «con IA» que el servicio externo no admite no produzca ningún pedido; y un servidor cuya dirección pasa de resolver adentro a resolver afuera con la IA encendida | V1 | Las reglas de §4.4 y §4.5. Las hace cumplir C1 en el servicio |
| 17 | Si la pregunta que el alumno escribe en el asistente de conceptos puede salir a un servicio externo | Product Owner | El valor seguro: con servicio externo, la redacción de conceptos con IA no se ofrece (`M-09b`) |
| 18 | Si alcanza con que el administrador se entere de una falla cuando entra | Product Owner | Aviso dentro del producto. Otra cosa necesita un canal que hoy no existe |
| 19 | Que lo medido **no recomienda ningún modelo para redactar pistas** (`actuaciones/012-informe-corrida-GEO-05-35b-prompt-v2.md:51-53`), de modo que el recomendado de esa función es «Generales del laboratorio» | Product Owner, que lo confirma | Se muestra así. El modelo lleva la marca por tamaño y tiempo, con sus cifras, y no por lo que enseña |
| 20 | Que un despliegue que hoy enciende funciones por el entorno las encuentra sin ofrecer después de actualizar, hasta que el administrador las elija acá | Product Owner; V1 mira el despliegue antes | No se importa nada del entorno: nace «Sin configurar» y `M-04` lo avisa |
| 21 | Si el almacén guarda **un** modelo o uno por función. La superficie muestra uno: ninguno de los tres casos lo necesita distinto, y la única batería de conceptos que nombra su modelo usó el mismo que la de pistas (`SDD/Expedientes/0004-Asistente-De-Conceptos/actuaciones/004-constancia-juicio-con-el-marco.md:20`) | A1 lo decide; C1 lo construye | Un campo. Recomendación de la mesa: que el almacén nazca con el modelo por función y la superficie escriba el mismo en las dos, para que sumar el segundo campo no pida una migración |
| 22 | **A qué direcciones se deja apuntar el laboratorio**: sólo `http` y `https`; `https` si resuelve afuera; sin usuario, consulta ni fragmento; nunca enlace local, sin especificar, multidifusión ni difusión; bucle local según la fila 6; resolver una vez y conectar a lo resuelto, en cada pedido; sin seguir derivaciones; topes de tiempo y de tamaño. Y si una clave del servidor puede viajar por `http` dentro de la red propia | A1 las escribe en la decisión; C1 las construye; V1 las refuta | **Riesgo que queda, declarado:** sin una lista de permitidos fijada al desplegar —que lo fijado excluye—, quien tome una sesión de administrador puede distinguir, con «Verificar conexión», un servidor interno que no responde de uno que responde y no es del tipo. Se acota con el límite de verificaciones, con que la respuesta no se refleja y con el asiento de cada verificación; no se elimina |
| 23 | Contratar y pagar un servicio externo, que cobra por uso | Product Owner | La superficie lo permite y **no se contrata nada**. El caso 1b se prueba contra un servidor de prueba del segundo tipo, no contra uno pago |
| 24 | El dato «hasta cuándo vio el administrador» que necesita el aviso de falla pasada (`M-17b`) | C1 | — |

## 8. Trazabilidad

| Dimensión | Referencia |
| --- | --- |
| Persona objetivo | El docente como administrador |
| CU origen | **Ninguno todavía.** Pedido del Product Owner del 2026-12-11; ver §7.5, fila 1 |
| Reglas de negocio relevantes | `RN-10001` (administrador único y papeles fijos). Las propias de esta capacidad están por escribirse |
| Restricciones transversales | RA-01, RA-02 no aplica, RA-03 con la excepción de §7; `RT-02`, `RT-03` |
| Requisitos de la capa de IA | `REQ-IA-07` (el respaldo llega siempre), `REQ-IA-10` (tope por pedido), **`REQ-IA-29`** y **`REQ-IA-31`**, que se reescriben (`ai-layer/06-Especificacion-Asistente-De-Conceptos.md:154,156`) |
| Decisiones de arquitectura | `ADR-14007`, `ADR-14010`, `ADR-14012`, `ADR-14015`, y la que las ajusta, pendiente |
| Lo medido | `SDD/Expedientes/0002-Capa-De-IA-Pistas-Y-Borrador/actuaciones/010-resolucion-evaluacion-completa-y-modelo-de-produccion.md:63-67`, `011-…:31-45`, `012-…:34-53`; `SDD/Expedientes/0004-Asistente-De-Conceptos/actuaciones/002-constancia-cierre-de-criterios-abiertos.md:33,50`; `src/GeometriaFactory.Infrastructure/AI/AiOptions.cs:37-57` para el tiempo por pedido vigente |
| Marco aplicado | [`Experiencia-De-Uso.md`](Experiencia-De-Uso.md) §2.2, §2.4, §3.2, §4.1, §7, §8 |
| Idioma que repite | [`Wireframes-Panel-De-Cuentas.md`](Wireframes-Panel-De-Cuentas.md) (render estático, un formulario por operación, diálogos por la dirección, confirmación proporcional a la pérdida, aviso de conservación); [`Wireframes-Credencial-Propia.md`](Wireframes-Credencial-Propia.md) (tarjeta de ancho acotado, pie de acciones, requisito declarado); [`Wireframes-Estado-Degradado-Y-Reconexion.md`](Wireframes-Estado-Degradado-Y-Reconexion.md) (qué no muestra ningún aviso) |
| Representaciones que invoca | [`Representacion-Sello-De-Version.md`](Representacion-Sello-De-Version.md) |
| Catálogo de diseño aplicado | `Design-Rules-Web-Generico.md`, `Design-Rules-Primer-Arranque.md` §4.4 y §4.5, `Design-Rules-Blazor-Mudblazor.md`; `Design-Rules-Config-Esquema.md`, que deja de no aplicar y cuyo contenido queda **[SIN VERIFICAR]** |
| Línea de base | **Sin filas todavía**: ni superficie, ni componentes, ni estados, ni rutas. §7.5, fila 13 |
| US a generar en 06 | Por numerar, cuando exista el caso de uso |
| Tests previstos en 08 | Recorrido de punta a punta a 1280 y a 390 px de los tres casos; primera activación sin reiniciar; que la clave no aparece en ninguna respuesta ni en el documento; que cambiar la dirección borra la clave; que apagar conserva todo; que encender sin verificar pasa por el diálogo; que ninguno de los tres caminos hacia un servicio externo se recorre sin su paso, y que guardar un servidor externo con la IA encendida la deja apagada; que el aviso de conservación está a la vista antes de apagar; que una falla que empezó y terminó sola deja su aviso hasta que el administrador abre la superficie; que el aviso del armazón aparece sólo para el administrador y se va solo; que el alumno no recibe ninguna línea nueva cuando el modelo falla; ruta pedida por un alumno con sesión; recorrido por teclado de los cuatro diálogos. **Las capturas no llevan una dirección real** |

## 9. Control de cambios

| Versión | Fecha | Cambios |
| --- | --- | --- |
| 1.0 | 2026-12-12 | Emisión inicial, por la mesa de experiencia de uso, flujo y diseño web. Declara la superficie `Configuracion-De-IA` como **cuarto destino del administrador**, con la alternativa sin destino en la barra escrita y con su condición. Cinco bloques, nueve estados dibujados en escritorio y a 390 px —el noveno es el del servicio externo—, y cuatro diálogos. Decide: render estático con un formulario por bloque; interruptor como **botón con verbo** e insignia, sin control nuevo; **una sola configuración y un solo modelo**, con cada función ofrecida de tres maneras y con vocabulario propio para que «apagada» no nombre dos cosas; verificación de la conexión en una ida y vuelta y del modelo en segundo plano, **las dos sobre lo guardado**; guardar que nunca exige verificar; consecuencia declarada antes del acto en lugar de diálogo cuando el formulario lleva la clave, y **ningún camino hacia un servicio externo sin que alguien lea qué viaja**; clave del servidor de sólo escritura y atada al servidor; aviso de falla en el armazón, sólo para el administrador, que también deja constancia de la falla que ya pasó. Incluye las correcciones de la refutación de la misma mesa. Deja veinticuatro puntos abiertos con su dueño y **ningún número medido**: todo tope va rotulado [SIN MEDIR]. La superficie nace **sin maqueta y sin filas en la línea de base**, y lo declara. |
