# Actuación 002 — C1: el servicio del panel de IA

**Fecha:** 2026-12-13 · **Fase:** C1 de la tarea 230 · **Decisión que cumple:** ADR-14016 (propuesta)

## Qué se construyó

| Condición de ADR-14016 | Dónde | Prueba |
| --- | --- | --- |
| 1. Sin IA al arrancar; la migración nace vacía | `ConfiguracionDeIa` y `CambioDeConfiguracionDeIa` (migración `AiConfiguration`) | `AdministratorLifecycleTests` (séptima migración), `SinFila_SinConfigurar_YSoloElAdministradorLaVe` |
| 2. Sólo el panel la cambia, sin reiniciar, también la primera vez | `AiRuntime` lee la fila y publica una foto inmutable con el cliente armado; los redactores se arman por pedido con esa foto | `PrimeraActivacionYCambioDeModelo_EnCaliente` |
| 3. El entorno deja de configurar la IA | `AddAiLayer` ya no lee `AI`; `IgnoredAiSettings` nombra las `AI__*` | `TheEnvironmentNoLongerConfiguresTheAi` |
| 4. Precarga al encender, al cambiar de modelo y al arrancar encendida | `AiRuntime.ReloadAsync` (sólo Ollama) | — (la mide V1 contra el servidor real) |
| 5. Ollama y compatible con OpenAI; externo apaga y pide confirmar; conceptos con IA no salen afuera | `ModelClientFactory`, `OpenAiCompatibleChatClient` (sin dependencia nueva) | `ServicioExterno_ApagaYPideConfirmar` |
| 6. `/salud` sólo «disponible» o «degradada»; las `AI__*` por su nombre | `HealthEndpoint`, `AiConfigurationView.VariablesIgnoradas` | `Salud_SoloDisponibleODegradada` |
| 7. Clave cifrada con la llave del despliegue | `AiKeyProtector`: AES-GCM, llave derivada con HKDF de `AiSecrets__EncryptionKey` (32 bytes o más); rotación con `AiSecrets__PreviousEncryptionKey` y recifrado al arrancar | `Clave_CifradaSinVolver_YSeBorraAlCambiarDeServidor`, `AiKeyProtectorTests` |
| 8. Redes privadas sí; bucle local, enlace local, usuario y ruta no; sin redirecciones | `ModelServerAddress` al guardar y `ModelClientFactory.GuardedHandler` al conectar (resuelve y conecta a la dirección ya validada) | `Direccion_NoAdmitida` |
| 9. Auditoría sin la clave | `CambioDeConfiguracionDeIa`, diez últimos en la lectura | `PrimeraActivacionYCambioDeModelo_EnCaliente` |

**Falla con aviso.** `FailureReportingChatClient` anota cada falla del modelo y la deja seguir: la pista sale de plantilla y el
panel pasa a «Con fallas» con el tipo, la hora y las veces (`FallaDelModelo_AvisaAlAdministrador`).

**Endpoints** (alta en `Contratos-REST.md` §3, IA-C1 a IA-C8): `GET /v1/ia/funciones` (anónimo, dos booleanos para la Web),
`GET /v1/configuracion-ia`, `PUT …/funciones`, `PUT …/servidor`, `PUT …/modelo`, `PUT …/interruptor`,
`POST …/verificar-conexion` y `POST …/verificar-modelo`, todos del administrador salvo el primero.

## Decisiones de la fase (las de la condición 7)

- **Nombre de la llave:** `AiSecrets__EncryptionKey`; la anterior, `AiSecrets__PreviousEncryptionKey`, sólo mientras se rota.
- **Sin la llave** se puede usar un servidor sin clave; guardar una clave contesta `503` y no la guarda en claro.
- **Códigos de error:** los del conjunto cerrado del contrato (`REQUIRED_FIELD_MISSING`, `CONFIRMATION_MISMATCH`,
  `SERVICE_UNAVAILABLE`, `UNCLASSIFIED_ERROR` con `409` para lo que el estado no permite); no se agregó ninguno.

## Lo que queda para C2 y V1

- **La Web sigue leyendo `AI:HintsEnabled` y `AI:ConceptsEnabled`** de su propia configuración (cuatro lugares). C2 la pasa a
  `GET /v1/ia/funciones` junto con la pantalla, y actualiza `deploy/manifiesto-claves-ia.json` (pieza `web`).
- **`tests/GeometriaFactory.E2ETests/Infraestructura/BancoLocal.cs`** todavía enciende la IA por `AI__*`: V1 lo pasa a sembrar la fila.
- **Refutación de V1:** la resolución que cambia entre validar y conectar (ya cerrada en `GuardedHandler`, falta atacarla), la
  fuga de la clave y el cambio en caliente con pedidos en curso (el cliente viejo se cierra tres minutos después).
- `HintsTimeoutTests.OnceTheBudgetIsSpent_TheNextCallDoesNotReachTheModel` falló una vez en la batería completa y pasó tres de
  tres sola: prueba el redactor directo, sin este cambio, y depende de los tiempos de la máquina.

## Verificación

Build Debug sin errores. Pruebas: Domain 95/95, Application 216 + 16 salteadas, Integration 738/740 en la batería completa
(la de tiempos de arriba y una salteada) y las 19 del panel, del cifrado y de tiempos, tres de tres.
