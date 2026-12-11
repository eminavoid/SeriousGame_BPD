# Notas de la implementación de Wwise

Esto es el cómo y el porqué, para vos. El documento de entrega es el otro: `Docs/Implementacion-Wwise-Unity.md`. Acá está la decisión, el archivo y el motivo.

## Rooms

No usé Rooms de Wwise ni Spatial Audio. No hay `AkRoom`, no hay geometría y no hay portal. `AkRoomVerb.dll` es el efecto del banco, no un cuarto de la escena.

El “cuarto” es un state. `WwiseHouse.ApplyZone` toma la posición del jugador, la pasa al espacio local de `HouseLayout` y llama a `WwiseHouse.Resolve`. Esa función mira cuatro cajas:

- Baño: x 0–4,4 y z 6,2–10,4. State `Bath`, switch `FS_Bath`.
- Dormitorio: x 0–5,2 y z 0–6,2. State `Dormitorio`, switch `FS_Madera`.
- Alfombra: x 6,2–8,2 y z 4,1–5,4. State `Estar`, switch `FS_Carpet`.
- Cocina: x 11–13,6 y z 2,5–6,5. State `Estar`, switch `FS_Kitchen`.
- Cualquier otro punto: `Estar` y `FS_Madera`.

Lo hice así porque el departamento ya tenía un layout con coordenadas locales y los states ya existían en Wwise con esos nombres. Un Room de Spatial Audio habría pedido geometría, portales y otro módulo del SDK que esta integración no inicializa. El state alcanza para que el diseño de Wwise cambie el tono del cuarto, y el switch alcanza para los pasos.

El state se escribe cuando la zona cambia (`SetState("Recinto", room)`). El switch no: `WwiseFootsteps.Step` vuelve a llamar a `Resolve` y hace `SetSwitch("Surface", surface, Id)` justo antes de `Play_Footstep`. Si el switch llegara tarde, el contenedor usaría la superficie anterior.

## Integración oficial

Al principio no estaba instalada, así que el juego hablaba con una DLL propia. Eso quedó reemplazado. `WwiseAudio.cs` ahora llama a `AkSoundEngine`. `AkInitializer` arranca el motor, carga `Init.bnk` y hace el tick aunque cambie la escena. `AkBankManager.LoadBank("Departamento")` carga el banco del juego. `AkGameObj` reemplaza al emisor propio, y `AkAudioListener` al listener de id 1.

`WwiseGame.dll` ya no está en `Assets/Plugins`. Si las dos quedaban cargadas, había dos motores. El RoomVerb del banco no viene en el paquete base: está copiado en `Assets/Wwise/API/Runtime/Plugins/Windows/x86_64/DSP/AkRoomVerb.dll`.

## Dónde se engancha cada sonido

`HouseBootstrap.AttachHud` llama a `WwiseHouse.Install`. Ahí arranca todo lo de la casa.

`WwiseHouse.Begin` hace, en orden: cargar bancos, poner `AkAudioListener` en la cámara, colgar un `AkGameObj` en celular, puerta, notebook, canilla, cama, ventana, heladera, sillón, café y espejo, crear las pisadas en el jugador, fijar `Gender = Girls` y `Menu = 0`, sortear la fase del clima, enganchar afecto y reloj, y postear el ambiente.

Ambiente, en `StartPlacedAmbience`:

- `Play_Amb_RoomTone` en el listener. Es 2D a propósito.
- `Play_Amb_Vecino` en la puerta. Si hay `HouseContext.Door`, usa esa. Si no, `HouseLayout.Door`.
- `Play_Amb_Exterior` y `Play_Amb_Window` en la ventana.
- `Play_Amb_Fridge` en la heladera.

No hay canilla ambiente (`Play_Amb_Pipe` se dejó de postear porque ese objeto se borró del proyecto).

Al destruirse la casa, `OnDestroy` para room tone, vecino, exterior, ventana, heladera y pulso. No para la música y no apaga el motor. Si apagara el motor, el cambio de escena cortaría el tema.

El pulso es `Play_Body_Heartbeat` en el listener. El volumen lo maneja el RTPC `Impulsividad`, escrito en `OnAffect` desde `GameSession.Affect.Impulsivity`. Mientras `Bloque` está en `StartMenu` o `Briefing`, `OnAffect` no escribe, para que el cierre pueda dejar el RTPC en 0.

## Objetos que suenan por interacción

| Qué | Archivo | Qué postea |
| --- | --- | --- |
| Vibración y tipeo | `Assets/Scripts/World/PhoneController.cs` | `Play_Phone_Notify`, `Play_Phone_Buzz`, `Stop_Phone_Buzz`, typing y su stop. `StopBuzzing` lo llama `DayDirector.StopSignals` cuando la interacción abre el evento |
| Golpes de la puerta | `Assets/Scripts/World/DoorController.cs` | `Play_Door_Knock` / `Stop_Door_Knock` |
| Abrir y cerrar en el evento | `Assets/Scripts/Narrative/EventRunner.cs` | `Play_open_door_evento` si la opción es `open`. `Play_close_door_evento` al terminar, solo si se había abierto |
| Mail | `Assets/Scripts/World/DayDirector.cs` | `Play_Laptop_Notify` en el notebook |
| Sábanas | El mismo `DayDirector.EnterPending` | `Play_Bed_Sheets` en la cama |
| Agua | `SinkWater`, al final de `WwiseHouse.cs` | Un solo play. `DayDirector.PlayAmbient` lo prende al usar la canilla. `TippSkill` lo prende solo si `UseSinkWater` es true, y eso solo lo marca la interacción con la canilla. El TIPP del celular no lo marca |
| Respiración | `TippSkill.cs` y `StopSkill.cs` | `Play_Body_Breath` en el listener. No hay evento de stop en el proyecto |
| Pasos | `WwiseFootsteps.cs` | Ver más abajo |

Los takes del celular quedaron en loop infinito dentro de `Sequence Cellphone`. El corte es `Stop_Phone_Buzz`, que apunta a ese contenedor. Por eso hay que postearlo en el mismo game object que el play: el `PhoneController`.

## Pasos

Antes el contenedor de Wwise parecía continuo y además tenía delay inicial, así que los pasos llegaban tarde y se apilaban. Lo dejé en modo Step, sin loop, en shuffle, y el ritmo lo pone Unity por distancia. Con la caminata a 3,2 m/s, un stride de 0,72 m quedaba demasiado seguido. Quedó en 1,5 m, y el primer paso a los 0,65 m. Esas constantes están arriba de `WwiseFootsteps`.

## Música

`SWITCH_MUSIC` ya estaba armado contra el state `Bloque`, con los mismos nombres que el reloj (`Manana`, `Mediodia`, `Tarde`, `Noche`). No hizo falta traducir. Después se sumaron `StartMenu` y `Briefing`, con `IM_MENU` e `IM_BRIEFING`.

`WwiseAudio.PlayInBloque` escribe el state y, si todavía no hay música, postea `Play_SWITCH_MUSIC_interactive` una sola vez. Un segundo play habría apilado otro tema. La transición la hace el switch de Wwise.

Quién escribe cada state:

- `AppFlow.ShowBoot` escribe `StartMenu`.
- `DebriefController.BuildUi` escribe `Briefing`. No está en `OnSceneLoaded`. El cierre se abre con la casa todavía cargada, así que el reloj seguiría en `Noche` si no se bloqueara. `BloqueHeld` existe por eso. `WwiseHouse.Begin` llama a `ReleaseBloque` antes de leer el reloj, así el día nuevo vuelve a mandar.
- `WwiseHouse.ApplyBlock` escribe el bloque del reloj.
- El aviso de contenido no cambia la música. Sigue en `StartMenu` hasta entrar a la casa.

La pausa, en `PauseMenu`, antes suspendía el motor entero y la música moría. Ahora solo escribe `Menu` en 1 al abrir y en 0 al cerrar. El duck y el low-pass están en las curvas de `Bus_Musica` en Wwise. El código no elige los decibeles.

## Cierre: solo música

`Stop_All_Except_Music` está en el work unit de Events, así que entra solo al banco `Departamento`. Tiene seis acciones Stop, alcance global, fade 0,5 s, sobre `Bus_Ambience`, `Bus_Body`, `Bus_Foley`, `Bus_Footsteps`, `Bus_Narrative` y `Bus_UI`. `SWITCH_MUSIC` sale por `Bus_Musica`, que no está en la lista.

`DebriefController.BuildUi` hace las tres cosas en este orden, y el orden importa: primero el state `Briefing` para que la música empiece a cruzar, después `Impulsividad = 0`, después el stop. Si el stop fuera antes, no pasaría nada grave porque no toca la música, pero el state tiene que estar escrito para que la transición sea la del switch y no un corte.

## Clima y silencio

`Precipitacion` es un state (`Seco` / `Lluvia`), no un RTPC, así que no puede ser un seno continuo. `ApplyWeather` usa un seno de 220 s y solo pasa a `Lluvia` cuando la cresta supera 0,72. El resto del ciclo queda seco. El viento sí es continuo: seno de 140 s entre 8 y 36, cerca del 15 que estaba fijo antes. La fase se sortea en `Begin` para que dos partidas no arranquen iguales.

`RollSilence` sortea 0–100, escribe `silencegenerator` y espera `Lerp(10, 60, valor/100)` segundos. Esa espera copia la curva de longitud de silencio de Wwise. Si el RTPC cambiara antes, Wwise acortaba el silencio que ya estaba sonando.

## Qué no está en Unity

- Buses. Unity no los nombra, salvo al no parar `Bus_Musica`.
- Atenuaciones `Att_Departamento` y `Att_Apertura`. Están en el proyecto de Wwise.
- El switch `Tap` de la canilla. Lo setean `Play_Sink_Water` y `Stop_Sink_Water` adentro de Wwise.
- `Play_Test_Clap`. No tiene llamada.

## Para probar un cambio de Wwise

Generar el banco Windows de `Departamento` y copiar `Init.bnk`, `Departamento.bnk` y los txt/xml a `Assets/StreamingAssets/Audio/GeneratedSoundBanks/Windows`. Salir de Play y volver a entrar. El banco que ya está cargado no se reemplaza en caliente.
