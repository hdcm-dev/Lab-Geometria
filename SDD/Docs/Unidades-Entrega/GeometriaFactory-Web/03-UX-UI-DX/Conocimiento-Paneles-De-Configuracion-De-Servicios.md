# Conocimiento — Paneles de configuración de un servicio externo

**Unidad de entrega:** GeometriaFactory-Web
**Documento:** Conocimiento-Paneles-De-Configuracion-De-Servicios.md
**Versión:** 1.0
**Estado:** Propuesto
**Fecha:** 2026-12-12
**Autor:** fase K1 de la tarea 230 (agente), desde la mesa de experiencia de uso del 2026-12-12
**Variante:** UX/UI
**Trazabilidad upstream:** pedido del Product Owner del 2026-12-11 («si faltan conocimientos que se creen para que en futuros diseños se reutilice»); [`Wireframes-Configuracion-De-IA.md`](Wireframes-Configuracion-De-IA.md); [ADR-14016](../../../Producto/Adrs/ADR-14016-La-IA-Se-Configura-Desde-El-Panel-Del-Administrador.md)
**Trazabilidad downstream:** toda superficie futura donde el administrador configure un servicio externo opcional

---

## 1. Para qué sirve

Para que la próxima pantalla de configuración de un servicio externo, como un proveedor de IA, un correo saliente o un
almacenamiento, se escriba como las que ya existen. Las reglas **generales** (las que valen para cualquier producto) están
en el conocimiento `Panel-De-Configuracion-De-Servicio-Externo` de la base de conocimientos de la organización. Este
documento dice **cómo se aplican en Geometría**, con su idioma. La primera aplicación es `Configuracion-De-IA`.

**Fuerza.** Lo que sigue es criterio de la mesa con evidencia del repositorio: ninguna regla tiene todavía una prueba
aislada (R4). Las dos fuentes externas se abrieron el 2026-12-12 y se citan donde se usan.

## 2. Reglas de Geometría

| # | Regla | Cómo se aplica acá | Dónde se ve |
|---|---|---|---|
| G-1 | Superficie propia | Cuando el servicio tiene estados propios y su aviso necesita a dónde llevar, es una superficie con destino en la barra del administrador, con el techo de cinco destinos. Si cuatro destinos no entran en dos renglones a 390 px, va sin destino, alcanzada desde el encabezado y desde el aviso | WF §1–§2 |
| G-2 | Render estático, un formulario por bloque | Como `AccountsPanel`: un formulario por bloque y por operación, con testigo contra falsificación y `data-gf-pending` mientras espera. No el modo interactivo, que arrastra una ventana muerta medida | `AccountsPanel.razor:28-32`, `OwnCredentialChange.razor:129-138` |
| G-3 | Encender y apagar con un botón con verbo más una insignia | No se crea un control de interruptor: en un formulario que se guarda, el interruptor promete un efecto inmediato que no hay («Toggle switches should take immediate effect», Nielsen Norman Group, *Toggle-Switch Guidelines*, 2018). El aviso de que apagar conserva todo va junto al botón, antes del acto | WF, `M-05c` |
| G-4 | El secreto, de sólo escritura | Rótulo calificado («Clave del servidor», nunca «contraseña»). A la vista: «Clave cargada el …» o «Sin clave». Quitarla es una operación propia, con confirmación. Cambiar la dirección la borra, y se avisa antes | WF §2.10 |
| G-5 | Dos verificaciones | «Verificar conexión» responde en la misma ida y vuelta. «Verificar modelo» queda en segundo plano, con el resultado guardado y «Volver a consultar», sin sondeo. Las dos sobre lo guardado | WF §4 |
| G-6 | Recomendado con alcance | La marca dice qué se midió y para qué. Si lo medido descarta los modelos para una función, el recomendado es el piso («Generales del laboratorio») | WF; expediente 0002, actuaciones 010 a 012 |
| G-7 | Capacidad con piso: tres modos | Cada función ofrece «No se ofrece», el piso o «con IA». «Encender» y «apagar» quedan para la IA entera | WF, modos de pistas y conceptos |
| G-8 | Falla con piso y aviso en el armazón | El alumno sigue recibiendo el piso y no ve nada nuevo. El administrador ve un aviso en el armazón de su panel, con enlace, que guarda constancia de una falla pasada hasta que abre la superficie. No hay correo (`Glosario-UX.md:52`) | WF §2.8, `M-17b` |
| G-9 | Confirmar en render estático | La confirmación es una página o un diálogo abierto por la dirección, como en `AccountsPanel`, no un `confirm()` del navegador. Sólo confirman: encender sin verificar o con falla, pasar a un servicio externo y quitar la clave. Guardar con la IA encendida lleva una banda previa | WF §3 |
| G-10 | Datos que salen | Pasar a un servicio fuera de la organización apaga la IA y muestra qué viaja de cada función. Lo que escribe el alumno no sale sin la decisión del PO | WF, diálogo de servicio externo |
| G-11 | A dónde se puede apuntar | Se admiten redes privadas (el servidor propio de la cátedra o de la organización); se rechazan el bucle local y el enlace local; se valida la IP resuelta y no se siguen redirecciones (OWASP, *SSRF Prevention Cheat Sheet*). El mensaje dice qué falta, sin repetir la dirección | ADR-14016, condición 8 |
| G-12 | Versión angosta | A 390 px, cada bloque es una tarjeta a lo ancho. Las acciones van debajo del bloque y en el orden del flujo. El estado y el encendido van primero | WF §6 |
| G-13 | Vocabulario | Los términos nuevos (proveedor, servidor de modelos, modelo, clave del servidor, verificar, encender, apagar) entran al glosario antes que al código | `Glosario-UX.md`; Norma de nomenclatura |
| G-14 | Registro de cambios | Cada cambio deja quién, cuándo, el valor anterior y el nuevo, sin la clave. La superficie muestra el último cambio | ADR-14016, condición 9 |

## 3. Lo que no se hace

- Un interruptor en un formulario que se guarda.
- Mostrar parte de la clave.
- Un «Recomendado» sin medición.
- Pedir reiniciar.
- Un mensaje al alumno con una clave de configuración: el texto de `ConceptAnswer.cs:150-151` se reescribe en C1.
- Copiar el diseño de otro producto.

## 4. Pendiente

- La prueba aislada de cada regla (R4): se hace al construir (C1, C2) y verificar (V1).
- Las filas del vocabulario de G-13 en `Glosario-UX.md`: se escriben en C2, con la superficie.

## 5. Control de cambios

| Versión | Fecha | Cambio |
|---|---|---|
| 1.0 | 2026-12-12 | Primera versión, desde la mesa de experiencia de uso del 2026-12-12 y la ADR-14016 |
