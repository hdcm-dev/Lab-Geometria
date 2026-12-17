# ADR-14016 — La IA se configura desde el panel del administrador, se guarda en la base y cambia sin reiniciar

**Producto:** Fábrica de Geometría
**Documento:** ADR-14016-La-IA-Se-Configura-Desde-El-Panel-Del-Administrador.md
**Versión:** 1.0
**Estado:** **Propuesta**, pendiente de firma del Product Owner (ACT-ARQ)
**Fecha:** 2026-12-12
**Autor:** fase A1 de la tarea 230 (agente), a partir de la mesa M1
**Nivel:** Producto
**Trazabilidad upstream:** pedido del Product Owner del 2026-12-11 · [`Wireframes-Configuracion-De-IA.md`](../../Unidades-Entrega/GeometriaFactory-Web/03-UX-UI-DX/Wireframes-Configuracion-De-IA.md) · [expediente 0006](../../../Expedientes/0006-Configuracion-De-IA-Desde-El-Panel/README.md)
**Forma:** la del ciclo de vida de un ADR de IA.SDD 13.24 (derogación y enmienda con tabla de relación y motivos heredados). Este repositorio declara una versión normativa anterior; la forma se toma por referencia y lo anota el expediente 0006.

---

## 1. ASR que la origina

El pedido del Product Owner del 2026-12-11: «esto implica crear un panel de configuración de modelo […] revise otros abms
para que la formulacion de las nuevas pantallas sean como si la hubiese escrito el mismo desarrollador». Con él fijó:
- el laboratorio arranca sin IA y no pide nada;
- proveedor, clave, modelo y encendido se configuran sólo desde el panel del administrador, y ningún cambio pide reiniciar;
- al desplegar se fijan sólo la base, el administrador y las llaves;
- botones «Verificar conexión» y «Verificar modelo»;
- interruptor sin perder la configuración;
- valores recomendados (proveedor, modelo y parámetros). De dónde salen no lo fijó el Product Owner: lo decidió la sesión
  (decisión 16, regla 9), que los toma de lo medido. Corregido el 2026-12-13: la versión anterior le atribuía «salidos de
  lo medido», que era un agregado del resumen;
- falla amigable con aviso al administrador;
- tres casos: la organización no provee IA (servicio externo con clave), otro servidor local y cambio de proveedor.

La capacidad no tiene caso de uso ni fila en el `PRODUCT-INTAKE`. Ese documento es del Product Owner: se le preguntó si la
suma él o si autoriza proponerla en este expediente, y mientras tanto no se toca.

## 2. Contexto

Hoy la IA se configura por entorno: sección `AI` de `AiOptions` y motivo cerrado en `AiEnablement`. El servicio fija
cliente, opciones, precarga y motivo al arrancar (`CompositionRoot.cs:268-335`), y la Web lee sus propios indicadores en
cuatro lugares. La mesa M1 diseñó la superficie (`/configuracion-ia`, cuarto destino del administrador) y le dejó a esta ADR
el entorno, la clave, los adaptadores, el bucle local, `/salud` y `/estado`.

Motivos heredados:

| ADR | Motivo que sostenía lo que cae | Tratamiento | Dónde queda | Cómo se verifica |
| --- | --- | --- | --- | --- |
| ADR-14007 | «La dirección llega por `AI:Endpoint`, **sin valor por omisión**» | descartado por quien decide | — | Pedido del PO del 2026-12-11: proveedor, clave, modelo y encendido «sólo desde el panel» y sin reiniciar |
| ADR-14007 | «sin clave» (OllamaSharp sin credencial) | ya no aplica | — | Su propia sección 6: «Deja de valer si […] PROD exige un proveedor con credencial»; el caso 1 del PO es un servicio externo con clave |
| ADR-14007 | sin dirección, el puerto queda *degradado* y el arranque no falla | condición | Decisión, condición 1 | Prueba de C1: arranque sin configuración, puerto degradado, sitio arriba |
| ADR-14015 | «una clave con nombre parecido dejó la IA apagada en silencio» | condición | Decisión, condición 6 | Prueba de C1: con una `AI__*` presente, `/estado` lo avisa y la IA no se enciende |
| ADR-14012 | «El modelo elegido ya entra en frío» y la precarga al arrancar | condición | Decisión, condición 4 | Prueba de C1: encender o cambiar de modelo dispara la precarga, sin reiniciar |

## 3. Alternativas

**Dónde vive la configuración.** (a) El entorno, como hoy. (b) **Una tabla de la base, editada sólo desde el panel.** (c)
El entorno como respaldo sólo en desarrollo.

**Adaptadores.** (a) Sólo OllamaSharp. (b) **OllamaSharp y un adaptador compatible con OpenAI**, detrás del mismo
`IChatClient`.

**La clave del servicio.** (a) En claro en la base. (b) **Cifrada con una llave del despliegue.** (c) Fuera de la base, en
un almacén de secretos.

## 4. Decisión

Se toma (b) en los tres ejes, con estas condiciones:

1. **Sin IA al arrancar.** La configuración de IA es una fila de la base. Sin fila, o con la IA apagada, el puerto queda
   *degradado*, el sitio funciona y nada se pide. La migración EF Core nace vacía.
2. **Sólo el panel la cambia, y sin reiniciar.** Servidor, tipo, dirección, clave, modelo, modo de cada función,
   parámetros y encendido se editan sólo en `/configuracion-ia` (la superficie: [`Wireframes-Configuracion-De-IA.md`](../../Unidades-Entrega/GeometriaFactory-Web/03-UX-UI-DX/Wireframes-Configuracion-De-IA.md)).
   El servicio lee la fila vigente y rearma el cliente cuando cambia. Aplica también a la primera activación.
3. **El entorno deja de configurar la IA, en todos los entornos.** No queda respaldo en desarrollo: las pruebas y el
   desarrollo siembran la fila. Al actualizar no se importa lo que esté encendido por `AI__*`: el laboratorio nace «Sin
   configurar», con un aviso fijo para el administrador.
4. **Modelo y precarga.** El modelo lo elige el administrador. La marca «Recomendado» sale de lo medido y lleva su alcance.
   Encender la IA o cambiar de modelo dispara la precarga. Al arrancar con la IA encendida, también.
5. **Adaptadores: Ollama y compatible con OpenAI.** Las versiones fijas las elige C1 según la Norma. Con un servicio
   externo, la redacción de conceptos con IA no se ofrece mientras el PO no autorice que salga la pregunta del alumno. Pasar
   a un servicio externo apaga la IA y pide confirmar.
6. **`/estado` y `/salud`.** `/estado` muestra el estado de la superficie (Sin configurar, Apagada, Encendida, Con fallas),
   sin dirección, modelo ni clave. `/salud`, que es anónimo, informa sólo «disponible» o «degradada», sin motivo detallado.
   Si hay una `AI__*` en el entorno, `/estado` avisa que se ignora, por su nombre y nunca por su valor.
7. **La clave.** Se guarda cifrada (AES-GCM) con una llave que se fija al desplegar, distinta de las de firma; su nombre y
   su rotación los fija C1. La clave nunca vuelve al navegador ni a registros, y se borra si cambia el servidor.
8. **A dónde se puede apuntar.** Se admiten redes privadas, para el caso 2. Se rechazan el enlace local y el bucle local:
   desde el contenedor, el bucle local es el propio contenedor. La conexión va a la dirección ya validada, sin
   redirecciones y sin reflejar la respuesta. El riesgo residual (resolución que cambia entre validar y conectar) lo
   refuta V1.
9. **Auditoría.** Cada cambio de la fila deja quién, cuándo, el valor anterior y el nuevo, sin la clave. Es una pieza nueva
   de C1.

## 5. Consecuencias

- **Lo que cambia:** el administrador configura la IA sin tocar el despliegue; cambiar de proveedor es una operación del
  panel.
- **El costo:** una tabla, una migración, el cifrado de la clave, la auditoría y el cliente que se rearma en caliente
  (C1).
- **Lo que se pierde:** se deja de poder fijar la IA desde el entorno de un despliegue. Un despliegue que hoy la tenga
  encendida queda «Sin configurar» al actualizar, y V1 avisa antes qué hay que volver a elegir.
- **El segundo adaptador** agrega una dependencia y un camino de datos hacia afuera, acotado por las condiciones 5 y 8.

## 6. Deja de valer si

El producto pasa a tener varios administradores con permisos distintos sobre la IA; la organización exige configurar la IA
por despliegue (por ejemplo, desde un orquestador); o el PO decide que el servicio externo no entra.

## 7. En el código

Nada todavía: lo construye C1 (servicio) y C2 (pantalla), y lo verifica V1.

## 8. Referencias

| ADR | Relación | Qué cambia |
| --- | --- | --- |
| ADR-14007 | enmienda | Donde decía «La dirección llega por `AI:Endpoint`, **sin valor por omisión**», rige «La configuración de IA (dirección incluida) es una fila de la base que se edita sólo desde el panel del administrador (ADR-14016)». Donde decía «sin clave», rige «con la clave cifrada del servicio, si el servicio la pide (ADR-14016, condición 7)». `IChatClient` y OllamaSharp siguen vigentes |
| ADR-14015 | enmienda | Donde decía «`/salud` informa `AssistantAi` con un conjunto cerrado —`Habilitada`, `FaltaEndpoint`, `FaltaModelo`, `ApagadaPorParametro`, `ClaveDesconocida`— y la **clave** entre paréntesis; `/estado` lo muestra», rige «`/estado` muestra el estado de la superficie de configuración y avisa las `AI__*` que se ignoran; `/salud` informa sólo disponible o degradada (ADR-14016, condición 6)» |
| ADR-14012 | enmienda | Donde decía «**Modelo:** `qwen3.5:4b`, **sin razonamiento**», rige «el modelo lo elige el administrador; `qwen3.5:4b` sin razonamiento queda como dato medido para la marca de recomendado (ADR-14016, condición 4)». La precarga se dispara al encender o al cambiar de modelo |

`Búsqueda:` `AI:` · `AI__` · `Endpoint` · `entorno` · `/estado` · `/salud` · `precarga` sobre `SDD/Docs/Producto/Adrs/` y
`SDD/Docs/Unidades-Entrega/*/05-Arquitectura-Tecnica/Adrs/` · `Candidatas:` 5 · `Con fila:` 3 · `Sin cambio:`
- ADR-14013: decide que el asistente responde con la ficha, no cómo se configura.
- ADR-10007: la dirección del servicio de datos es otra pieza, que sigue por configuración del despliegue.
