# EXP-0006 — La IA se configura desde el panel del administrador

| Campo | Valor |
|---|---|
| Número | **EXP-0006** |
| Título | Configuración del proveedor y del modelo de IA desde el panel del administrador, sin reiniciar |
| Estado | **en trámite** (actuación 001): ADR-14016 propuesta; falta la firma del PO y la construcción (C1, C2) |
| Apertura | 2026-12-12 |
| Partes | **Product Owner** (pedido del 2026-12-11; firma de la ADR; preguntas abiertas); **mesa M1** (diseño de la superficie); **fase A1** (agente: esta ADR y los ajustes) |
| Objeto | Que la IA deje de configurarse por entorno y se configure sólo desde `/configuracion-ia`, guardada en la base y sin reiniciar |
| Especificación | [`ai-layer/06-Especificacion-Asistente-De-Conceptos.md`](../../../ai-layer/06-Especificacion-Asistente-De-Conceptos.md) (REQ-IA-29 y REQ-IA-31 ajustados) |
| Base | `main` `eaddb1d` |

**Forma.** La de [EXP-0004](../0004-Asistente-De-Conceptos/README.md): carátula, actuaciones foliadas que no se reescriben.
El cambio de ADR sigue la forma de IA.SDD 13.24, por referencia: este repositorio declara una versión normativa anterior.

## Actuaciones

| N.º | Fecha | Qué |
|---|---|---|
| [001](actuaciones/001-resolucion-adr-14016-y-ajustes.md) | 2026-12-12 | ADR-14016 propuesta y ajustes de los documentos que fijaban la IA por entorno |
| [002](actuaciones/002-servicio-c1.md) | 2026-12-13 | C1: servicio del panel (fila en la base, clave cifrada, cliente en caliente, endpoints del administrador, falla con aviso) |
| [003](actuaciones/003-pantalla-c2.md) | 2026-12-13 | C2: la superficie «Configuración de IA», la Web sin `AI:*` y los recomendados de la decisión 16 |
| [004](actuaciones/004-verificacion-v1.md) | 2026-12-17 | V1: refutación (la ubicación se controla también al conectar), el 500 de la cultura, el aviso y la confirmación del servicio externo, y la e2e con my-ai a 1280 y 390 px |

## Lo que sigue

- **Del PO:** la firma de la ADR-14016 (ACT-ARQ) y las preguntas abiertas: si la pregunta del alumno puede salir hacia un servicio externo, si se paga un servicio externo, si alcanza con el aviso dentro del producto, el recomendado de pistas y el `PRODUCT-INTAKE`.
- **C1 (servicio):** la tabla y la migración, el cifrado de la clave, la auditoría, el cliente que se rearma en caliente, los dos adaptadores y `/estado` y `/salud`.
- **C2 (pantalla):** la superficie según `Wireframes-Configuracion-De-IA.md`.
- **V1:** la refutación de seguridad (la clave, a dónde se puede apuntar, el cambio en caliente) y el estado del despliegue antes de actualizar.
