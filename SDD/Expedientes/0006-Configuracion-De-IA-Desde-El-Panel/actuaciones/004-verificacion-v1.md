# 004 — V1: verificación de la superficie de IA

| Campo | Valor |
| --- | --- |
| Fecha | 2026-12-17 |
| Fase | V1 (tarea 230, fase 1588) |
| Sigue a | [003](003-pantalla-c2.md) |
| Criterio del PO | Respuesta a las preguntas 9 y 10 (15/12): el administrador configura la IA para todo el sistema; la casa usa my-ai; la opción paga queda en el panel sin contratar. Si el servidor es externo, el panel lo avisa y pide confirmación al encenderla |

## 1. Refutación

Se revisaron los tres frentes del plan: SSRF, fuga de la clave y cambio en caliente con pedidos en curso.

| # | Hallazgo | Estado |
| --- | --- | --- |
| R1 | **La ubicación del servidor se fijaba sólo al guardar.**<br>Al conectar se controlaba nada más que la dirección fuera admitida (ni bucle local ni enlace local).<br>Si el DNS cambiaba después de guardar, un servidor guardado como «servidor propio» podía mandar las pistas a un servicio externo sin la confirmación del administrador (condición 5). | **Arreglado.** `AiOptions.OnlyLaboratoryNetwork`: con un servidor propio, `ModelClientFactory.GuardedHandler` exige al conectar una dirección de la red del laboratorio. La ubicación entra en la clave del cliente, así que un cambio de ubicación rehace el cliente. Prueba: `GuardedHandlerTests` |
| R2 | **La clave no viaja a otro servidor.** Cambiar el tipo o la dirección la borra (condición 7). Ninguna respuesta la devuelve, y los registros no la escriben. | Sin hallazgo |
| R3 | **El cambio en caliente usa el cliente nuevo desde el próximo pedido.** El pedido que ya está en curso termina con el anterior (`AiRuntime`: instantánea inmutable; la clave del cliente cambia con cada dato). | Sin hallazgo |
| R4 | **El administrador puede apuntar a otro servicio interno del laboratorio** (la misma red de contenedores). Los pedidos van sólo a las rutas fijas del servidor de modelos y la respuesta no se muestra, sólo su resultado. | Se acepta: el administrador es de confianza y el riesgo es bajo |
| R5 | **No hay tope de bytes por respuesta del servidor de modelos.** | Se acepta por ahora: el servidor lo elige el administrador. Queda anotado para otra fase |

## 2. Lo que la e2e encontró y se arregló

- **500 al mostrar segundos.** `Directory.Build.props` fija `InvariantGlobalization`, y la pantalla pedía la cultura «es-AR», que en ese modo no existe. Rompía al verificar el modelo y en el diálogo de encendido. Ahora la coma decimal va con un formato propio.
- **Servicio externo.** La pantalla decía «todavía no está disponible». Ahora, como pide el PO:
  - «Encender la IA» abre un diálogo que dice qué viaja (wireframe §2.9). La confirmación llega a la API (`ConfirmoServicioExterno`).
  - Con la IA encendida, pasar las pistas a «con IA» pide marcar una casilla en Funciones. Sin ella, la API responde que hace falta confirmarlo.
  - La redacción de conceptos con IA sigue sin ofrecerse con un externo (condición 5): mandaría afuera la pregunta del alumno.

## 3. e2e con my-ai (escena local, 17/12)

- **Escena.** La API y la Web publicadas desde esta rama, con un almacén propio y un administrador sembrado (`POST /v1/cuentas/administrador`, como el banco local de la suite).
- **Servidor de modelos.** my-ai, por el nombre de la red de la casa.

| Caso | Qué se vio | Ancho |
| --- | --- | --- |
| 1. Sin IA | «Sin configurar. El laboratorio funciona completo sin ella»; sin desborde | 1280 |
| 2. my-ai desde el panel | Lo siguiente, todo sin reiniciar:<ul><li>servidor guardado como «servidor propio»;</li><li>conexión verificada: 20 ms y 13 modelos;</li><li>`qwen3.5:4b` verificado en 0,3 s;</li><li>la IA se encendió y las pistas pasaron a redactarse con IA;</li><li>`/salud` dice `assistantAi: disponible` y `/v1/ia/funciones` dice `pistas: true`.</li></ul> | 1280 |
| 3. Servicio externo | Lo siguiente:<ul><li>al guardar `https://api.openai.com`, la IA se apagó sola y la pantalla dice «Dónde corre: servicio externo»;</li><li>el diálogo enumera qué viaja y deja encender;</li><li>pasar las pistas a «con IA» sin la casilla se rechaza, y con la casilla se guarda;</li><li>a 1280 px, el diálogo mide 520 px de ancho;</li><li>a 390 px, el diálogo mide 362 px y los botones, 312×44;</li><li>a 390 px, la casilla y su texto forman un objetivo de 300×48.</li></ul> | 1280 y 390 |

- **A 390 px:** ninguna página desborda.
- **Objetivos chicos:** el único de menos de 24 px es la casilla misma, y su etiqueta de 300×48 también la marca.
- **Diálogo largo:** a 390 px el diálogo pasa el alto de la pantalla, pero se desplaza con la página y el botón se alcanza.
- **Hora en UTC:** la escena mostró horas UTC porque su contenedor corre en UTC. La pantalla usa `ToLocalTime()`, como el resto de la Web.

## 4. Despliegue

Ver el cierre de la fase en el PR.
