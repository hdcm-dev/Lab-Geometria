# 003 — C2: la superficie «Configuración de IA»

| Campo | Valor |
| --- | --- |
| Fecha | 2026-12-13 |
| Fase | C2 (tarea 230, fase 1587) |
| Sigue a | [002](002-servicio-c1.md) |
| Base | `Wireframes-Configuracion-De-IA.md` (M1) y `Conocimiento-Paneles-De-Configuracion-De-Servicios.md` (K1) |

## Qué se construyó

| Pieza | Dónde | Prueba |
| --- | --- | --- |
| La superficie `/configuracion-ia`, con los cinco bloques del wireframe §2: la IA del laboratorio (insignia e interruptor), Funciones, Servidor de modelos, Modelo y límites, y Cambios recientes | `Components/Pages/AiConfiguration.razor` | `TheAiConfigurationIsTheThirdDestinationAndTheLaboratoryStartsWithoutAi` |
| Tiene la misma forma que `Panel-De-Cuentas`: render estático, un formulario por bloque con antifalsificación, diálogos que se abren por la dirección, bandas con rol de estado o de alerta, y la insignia siempre con texto | ídem | ídem |
| La clave del servidor se escribe y no vuelve: el campo nace vacío, ningún mensaje la repite, y Cambios recientes dice sólo «Se cargó una clave del servidor» | ídem | `TheServerKeyIsWrittenOnceAndNeverComesBackToTheBrowser` |
| Tercer destino de la barra del administrador, «Configuración de IA», con el icono nuevo `AiSettings`. La ruta entra a la lista de inclusión del guardián de sesión | `WorkShell.razor`, `Icon.razor`, `PanelSessionGateMiddleware.cs` | la primera prueba (orden de la barra) |
| La Web deja de leer `AI:HintsEnabled` y `AI:ConceptsEnabled`: trae qué funciones se ofrecen de `GET /v1/ia/funciones`, una vez por pedido de página. Si el servicio no contesta, no ofrece ninguna | `Services/AiFeatures.cs`; `WorkSubmission`, `WorkView`, `ConceptPanel` y `Status` | `Claves_Web_NingunaDeIa`; las baterías de pistas y de conceptos, a través del arnés |
| Pieza `web` del manifiesto, vacía (versión 3) | `deploy/manifiesto-claves-ia.json` | `Claves_Web_NingunaDeIa` |
| El servicio calcula «Incompleta» (hay servidor y falta el modelo), y la pantalla no la deduce (wireframe §3) | `AiConfigurationEndpoints.ViewAsync` | la segunda prueba |
| «Verificar modelo» va por un cliente propio de 130 s: no entra en los 10 s del cliente común | `DataServiceClient.AiModelCheckClientName` | — (lo mide la V1 contra el servidor real) |

**El arnés de la pieza pública** convierte las llaves `AI:HintsEnabled` y `AI:ConceptsEnabled` de las pruebas en la respuesta de `GET v1/ia/funciones`. Así las baterías de pistas y de conceptos siguen diciendo lo mismo, con la misma llave.

## Los recomendados (decisión 16 de la sesión, regla 9)

El Product Owner pidió valores recomendados. **De dónde salen lo decidió la sesión**; el pedido no lo fija. Se corrigió la atribución en el §1 de `ADR-14016` y en el §1 del wireframe, que daban «salidos de lo medido» como palabra del PO. La decisión es tomarlos de lo medido:

| Dónde | Marca | Dato que se muestra |
| --- | --- | --- |
| Pistas | «Recomendado: Generales del laboratorio» | Medido el 03/11/2026 (expediente 0002, actuaciones 011 y 012): resultaron más útiles que las redactadas por los modelos probados |
| Modelo | «Recomendado por tamaño y tiempo: qwen3.5:4b» | Expediente 0002, actuación 010: 3 GB, 13,3 s la primera vez y p95 de 12,6 s, medido en otro servidor. Para redactar pistas, lo medido no recomienda ningún modelo |
| Mantener el modelo cargado | «Recomendado: Siempre», en servidor propio y con el modelo recomendado | Ocupa 3 GB y evita los 13,3 s de la primera vez |
| Asistente de conceptos | **Sin marca** | Respondió bien en 24 de 24 pruebas (expediente 0004, actuación 002, 11/11/2026) y todavía no tiene lectura docente |

«Usar los recomendados» carga y no guarda. Toca sólo lo que lleva la marca: los valores iniciales no se tocan.

## Apartamientos del wireframe, declarados

| Qué | Por qué | Quién lo cierra |
| --- | --- | --- |
| Falta la variante «servicio externo» (§2.10). Con un servidor fuera de la red del laboratorio, la pantalla no ofrece encender la IA ni la redacción de conceptos con IA, y una línea lo dice | Espera la pregunta 9 al PO (qué puede salir del laboratorio) | La fase que siga cuando el PO conteste |
| «Verificar modelo» es síncrono: el botón queda en curso hasta 2 minutos. No hay «Volver a consultar» (§4.3) | El servicio de la C1 contesta al terminar la precarga | V1, si la medición contra el servidor real lo pide |
| El resultado del modelo da un solo tiempo («contando la carga»), no frío y caliente por función (`M-13`) | La C1 devuelve un tiempo | Ídem |
| La lista de modelos llena el campo sólo en la respuesta de «Verificar conexión»; no queda guardada (§4.3) | La vista de la C1 no la trae | Ídem |
| Falta el aviso de falla del armazón (`M-17` y `M-17b`). La falla se ve en el primer bloque de esta superficie | Hace falta una lectura de la configuración por cada página del administrador, y para `M-17b` un registro de «visto» que la C1 no tiene | V1 |
| El servicio admite hasta 9,5 s y 20 observaciones; la pantalla dice de 1 a 9 y de 1 a 5, como el wireframe | La C1 dejó el tope del servicio más holgado | V1: alinear el servicio al wireframe |
| La línea `M-21` del docente en el asistente de conceptos no se tocó | Fuera de esta superficie | V1 |

## Verificación

Build y pruebas con `correr-con-turno.sh` (perfil prioritario, `-p:SkipVisorBuild=true`). Ver el resultado en la fila de la fase 1587 de `infra.tarea_fase`.
