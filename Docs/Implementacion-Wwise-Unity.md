# Implementación de Wwise en Unity

Documento técnico de la integración sonora del serious game *Un día con emociones*. Describe el estado actual del runtime: qué motor se usa, cómo se carga, qué objetos suenan en el espacio y qué parámetros del juego mueven el proyecto de Wwise.

Versiones: Wwise 2023.1.19 (build 8928), Unity 6000.3. Banco de la plataforma Windows, `Departamento`, más el banco `Init`.

## 1. Alcance

El juego usa la integración oficial de Audiokinetic para Unity. Wwise sigue siendo la autoridad del diseño sonoro: contenedores, buses, curvas, transiciones musicales y espacialización 3D están autorados en el proyecto de Wwise. Unity inicia el motor, actualiza posiciones y escribe game syncs.

El proyecto de Wwise vive fuera del repositorio de Unity. Los bancos generados se copian a:

`Assets/StreamingAssets/Audio/GeneratedSoundBanks/Windows`

Ese directorio es el que el juego lee en ejecución. Un cambio en el Authoring no se oye en el siguiente Play hasta regenerar el banco y copiarlo. `Init.bnk` se carga antes que `Departamento.bnk`.

## 2. Arquitectura

Hay tres piezas.

| Pieza | Dónde | Rol |
| --- | --- | --- |
| Integración oficial | `Assets/Wwise` | `AkInitializer` arranca el motor y lo mantiene entre escenas. `AkGameObj` actualiza posiciones. `AkAudioListener` es el oyente |
| Puente del juego | `Assets/Scripts/Audio/WwiseAudio.cs` | Carga el banco `Departamento`, elige el listener y postea eventos, states, switches y RTPC con `AkSoundEngine` |
| Casa | `Assets/Scripts/Audio/WwiseHouse.cs` | Ambiente del departamento, zonas, clima, música de la jornada y pulso |

`AkInitializer` vive en un objeto `WwiseGlobal` que no se destruye al cambiar de escena. Ese objeto también hace el tick del motor, así que la música sigue fuera de la casa. El motor se apaga al salir de la aplicación.

En el menú, el listener es un objeto hijo de `WwiseGlobal`. Al entrar a la casa, `AkAudioListener` pasa a la cámara del jugador y el del menú deja de ser el oyente por defecto. Al salir, vuelve el del menú, para que la música del cierre siga teniendo quién la escuche.

Los emisores 3D llevan `AkGameObj`. El efecto RoomVerb del banco se carga desde `Assets/Wwise/API/Runtime/Plugins/Windows/x86_64/DSP/AkRoomVerb.dll`. Ese plugin no crea recintos en la escena. No hay componentes `AkRoom` ni geometría acústica.

## 3. Espacialización

La decisión 2D o 3D está en el objeto de Wwise (`3D Spatialization`: None o Position), no en un componente de Unity. El código solo elige el game object que recibe el evento.

| Escucha | Game object | Contenido |
| --- | --- | --- |
| Oyente, sin posición propia | Listener | Room tone, pulso, respiración, música |
| 3D en el objeto | Ventana | Exterior y golpe de ventana |
| 3D en el objeto | Puerta | Vecinos, golpes, apertura y cierre del evento |
| 3D en el objeto | Heladera, canilla, cama, notebook, celular | Loops y one-shots de cada objeto |
| 3D en el jugador | Jugador | Pasos |

Al salir de la casa se detienen el ambiente colocado y el pulso. La música no se detiene.

## 4. Recintos y superficie

No se usan Rooms de Wwise Spatial Audio. El recinto es el state group `Recinto`, con los states `Bath`, `Dormitorio` y `Estar`. La superficie de los pasos es el switch `Surface`, con `FS_Bath`, `FS_Madera`, `FS_Carpet` y `FS_Kitchen`.

Cada frame, `WwiseHouse` pasa la posición del jugador al espacio local del departamento y la clasifica con cajas alineadas a los ejes. El state se escribe solo cuando la zona cambia. El switch se vuelve a escribir en el jugador inmediatamente antes de cada paso, para que el contenedor de pisadas elija el take correcto.

| Zona | Límites locales | Recinto | Surface |
| --- | --- | --- | --- |
| Baño | x 0–4,4 · z 6,2–10,4 | Bath | FS_Bath |
| Dormitorio | x 0–5,2 · z 0–6,2 | Dormitorio | FS_Madera |
| Alfombra | x 6,2–8,2 · z 4,1–5,4 | Estar | FS_Carpet |
| Cocina | x 11–13,6 · z 2,5–6,5 | Estar | FS_Kitchen |
| Resto | Fuera de esas cajas | Estar | FS_Madera |

La función está en `WwiseHouse.Resolve`. Las pisadas la reutilizan desde `WwiseFootsteps`.

## 5. Pisadas

El ritmo no sale de un loop de Wwise. `WwiseFootsteps` acumula distancia horizontal. El primer paso suena a los 0,65 m y los siguientes cada 1,5 m. Por debajo de 0,45 m/s no hay paso. Si el jugador frena 0,18 s, el acumulador vuelve a cero. Un salto de posición mayor a 1,5 m se descarta como teletransporte. Cada paso postea `Play_Footstep` una vez, con el switch de superficie ya seteado.

## 6. Game syncs que escribe el juego

| Nombre | Tipo | Comportamiento en runtime |
| --- | --- | --- |
| Recinto | State | Zona del jugador. Ver sección 4 |
| Surface | Switch | Misma zona, aplicado al jugador antes de cada paso |
| Bloque | State | `StartMenu`, `Briefing`, `Manana`, `Mediodia`, `Tarde`, `Noche` |
| Impulsividad | RTPC 0–100 | Valor del medidor de afecto. En el cierre del día se fuerza a 0 |
| Menu | RTPC 0–1 | 0 en juego, 1 con la pausa abierta. Las curvas de volumen y low-pass están en `Bus_Musica` |
| Precipitacion | State | `Seco` o `Lluvia`. Un seno de 220 s; la lluvia solo entra en la cresta |
| IntensidadViento | RTPC | Seno de 140 s entre 8 y 36. La fase inicial es aleatoria |
| silencegenerator | RTPC 0–100 | Valor aleatorio que se sostiene el tiempo que indica la curva de Wwise: 10 s en 0 y 60 s en 100 |
| Gender | State | `Girls`, fijo. La respiración usa esa variante |
| Tap | Switch | Lo cambian los propios eventos de la canilla en Wwise, no un script |

`StartMenu` y `Briefing` bloquean al reloj mientras la casa sigue cargada, para que el mediodía o la noche no pisen la música de esas pantallas. Al volver a entrar a la casa se suelta ese bloqueo y el reloj recupera el bloque horario.

## 7. Música interactiva

Hay un solo post de `Play_SWITCH_MUSIC_interactive`, sobre el listener. Los cambios de pieza los hace el Music Switch Container `SWITCH_MUSIC` cuando cambia el state `Bloque`. Unity no vuelve a postear el play, así que la transición es la que está autorada en Wwise, con las piezas de transición del switch.

| State | Cuándo lo escribe Unity | Pieza en el switch |
| --- | --- | --- |
| StartMenu | Menú de inicio, y al volver al inicio | IM_MENU |
| Briefing | Al construir la pantalla de cierre del día | IM_BRIEFING |
| Manana, Mediodia, Tarde, Noche | Reloj de la casa | IM_MAÑANA, IM_MEDIODIA, IM_TARDE, IM_NOCHE |

La música sale por `Bus_Musica`. El menú de pausa no suspende el motor: escribe `Menu = 1`. El reloj sí se pausa. Al cerrar la pausa, `Menu` vuelve a 0.

## 8. Cierre del día

`DebriefController` abre el cierre sin depender de una carga de escena. En ese momento, y en este orden:

1. Escribe `Bloque = Briefing`, para que la música cruce a su pieza.
2. Escribe `Impulsividad = 0`, para que el blend del pulso deje de oírse. Mientras el bloqueo está activo, el medidor de la casa no vuelve a subir ese RTPC.
3. Postea `Stop_All_Except_Music`.

Ese evento para, con un fade de 0,5 s y alcance global, los buses `Bus_Ambience`, `Bus_Body`, `Bus_Foley`, `Bus_Footsteps`, `Bus_Narrative` y `Bus_UI`. No incluye `Bus_Musica`. El ambiente, los pasos, el foley y el cuerpo se apagan. La música sigue.

## 9. Mapa de eventos que postea Unity

| Evento | Dónde se postea | Cuándo |
| --- | --- | --- |
| Play_SWITCH_MUSIC_interactive | Listener | Una vez, al primer cambio de bloque o al entrar a la casa |
| Stop_All_Except_Music | Listener | Al abrir el cierre del día |
| Play_Amb_RoomTone / Stop_Amb_RoomTone | Listener | Entra y sale de la casa |
| Play_Body_Heartbeat / Stop_Body_Heartbeat | Listener | Entra y sale de la casa. El volumen lo maneja Impulsividad |
| Play_Body_Breath | Listener | Paso de respiración de TIPP y al abrir STOP |
| Play_Amb_Exterior, Play_Amb_Window y sus Stop | Ventana | Entra y sale de la casa |
| Play_Amb_Vecino / Stop_Amb_Vecino | Puerta | Entra y sale de la casa |
| Play_Amb_Fridge / Stop_Amb_Fridge | Heladera | Entra y sale de la casa |
| Play_Door_Knock / Stop_Door_Knock | Puerta | Mientras el día hace golpear la puerta |
| Play_open_door_evento, Play_close_door_evento | Puerta | Opción de abrir en el evento de la puerta, y el cierre al seguir |
| Play_Sink_Water / Stop_Sink_Water | Canilla | Interacción con la canilla, o TIPP abierto desde la canilla. TIPP desde el celular no abre el agua |
| Play_Phone_Notify, Play_Phone_Buzz / Stop_Phone_Buzz | Celular | Vibración del evento. El stop entra al interactuar para atender |
| Play_Phone_Typing / Stop_Phone_Typing | Celular | Mientras el chat marca que escriben, y un golpe corto al enviar |
| Play_Laptop_Notify | Notebook | Al llegar el mail |
| Play_Bed_Sheets | Cama | Al llegar el beat de la cama |
| Play_Footstep | Jugador | Cada tramo caminado |

`Play_Test_Clap` existe en el proyecto de Wwise y no se postea.

## 10. Clima y silencios del vecino

El viento y la precipitación no están fijos. Son dos osciladores lentos que arrancan en una fase distinta en cada partida. El viento recorre un seno entre 8 y 36 durante 140 segundos. La lluvia ocupa solo la cresta de un seno de 220 segundos. Por debajo de ese umbral el state queda en `Seco`.

`silencegenerator` no se vuelve a tirar cada pocos segundos. Unity guarda el valor sorteado y espera la duración que la curva de Wwise asocia a ese valor. Si se reescribiera antes, el contenedor de silencio se acortaría a mitad de la pausa.

## 11. Condiciones de uso

- El banco que ya está cargado en un Play no se actualiza. Hay que salir de Play y entrar de nuevo después de copiar los `.bnk`.
- Los nombres de states y switches que envía el código son los nombres exactos del proyecto: `Manana`, `Mediodia`, `Bath`, `Girls`, `StartMenu`, `Briefing`.
- La espacialización Position tiene que estar en el sonido hoja. Un contenedor padre en Position no alcanza si el hijo está forzado a None.
