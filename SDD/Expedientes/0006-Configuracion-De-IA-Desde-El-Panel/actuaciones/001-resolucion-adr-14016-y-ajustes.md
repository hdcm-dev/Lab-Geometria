# Actuación 001 — Resolución: ADR-14016 y ajustes de los documentos que fijaban la IA por entorno

| Campo | Valor |
|---|---|
| Fecha | 2026-12-12 |
| Autor | fase A1 de la tarea 230 (agente) |
| Base | `main` `eaddb1d` (con el PR #275 de la mesa M1 ya fusionado) |

## 1. Qué se resolvió

[ADR-14016](../../../Docs/Producto/Adrs/ADR-14016-La-IA-Se-Configura-Desde-El-Panel-Del-Administrador.md), en estado
**Propuesta**:
- la configuración de IA es una fila de la base y se edita sólo desde `/configuracion-ia`, sin reiniciar;
- el entorno deja de configurarla, en todos los entornos, y lo que haya en `AI__*` no se importa al actualizar;
- entran dos adaptadores, Ollama y compatible con OpenAI;
- la clave del servicio se guarda cifrada con una llave del despliegue;
- `/estado` muestra el estado de la superficie y `/salud` sólo si la IA está disponible o degradada.

La ADR enmienda las ADR-14007, 14015 y 14012, con la tabla de relación y los motivos heredados de IA.SDD 13.24.

## 2. Ajustes

Los ajustes no reescriben historia. Cada documento lleva una nota fechada que remite a la ADR-14016:

| Documento | Ajuste |
|---|---|
| `ai-layer/06-Especificacion-Asistente-De-Conceptos.md` | REQ-IA-29 pasa al estado de la superficie en `/estado`; REQ-IA-31 pasa a «las `AI__*` se ignoran y se avisan». Nota en la fila de claves de entorno |
| `ai-layer/03-ADR.md` | Nota en la ADR-IA-02: enmendada por la ADR-14016 |
| ADR-14007, ADR-14015 y ADR-14012 | El estado dice «enmendada por ADR-14016» |
| `GeometriaFactory-Web/03-UX-UI-DX/README.md` y `Experiencia-De-Uso.md` | La fila «no hay superficies de configuración» pasa a nombrar `Configuracion-De-IA` |
| `GeometriaFactory-Web/09-Devops/Entornos-Deploy.md` | «Configuración que la persona pueda fijar» deja de ser «Ninguna» |
| `SDD/Docs/Audit/B-02-03-GeometriaFactory-Web-r1.md` | Nota de actualización. La auditoría no se reescribe |

## 3. Decisiones de especialidad

Avisadas al PO por su secretaria, con vencimiento antes de C1 (regla 9):
- el entorno deja de configurar la IA, sin respaldo en desarrollo;
- la clave va cifrada con una llave del despliegue;
- entran dos adaptadores;
- el bucle local queda rechazado.

## 4. Lo que no se hizo

- El `PRODUCT-INTAKE` no se tocó: es del PO y la pregunta sigue abierta.
- No se construyó nada.
