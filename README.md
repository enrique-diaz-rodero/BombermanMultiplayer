\# 💣 Bomberman Multiplayer 2D (DevChallenge 3)



Juego multijugador \*hyper-casual\* 2D estilo Bomberman, desarrollado en \*\*Unity 6.3 LTS\*\* con \*\*Photon PUN 2\*\*, estética \*\*Pixel Art top-down\*\*, modo online con salas de hasta 4 jugadores, bots controlados por IA, modo práctica offline y un flujo completo de \*Warmup\* / partida oficial / espectadores.



Proyecto académico desarrollado en equipo combinando \*\*agentes de IA conectados a Unity mediante MCP\*\* (Model Context Protocol), iteración de prompts y depuración asistida.



\---



\## 👥 Autores



| Miembro | GitHub | Rol principal |

| :--- | :--- | :--- |

| \*\*Enrique Díaz Roderó\*\* | \[@enrique-diaz-rodero](https://github.com/enrique-diaz-rodero) | Arquitectura de red (Photon PUN 2), Gameplay core, sincronización de rondas, integración MCP/IA |

| \*\*Mamen Busquets\*\* | \[@MamenBusquets](https://github.com/MamenBusquets) | Generación de mapas, integración de sprites/animaciones Pixel Art, audio, UI/Lobby y pruebas |



\---



\## 🎮 Características principales



\### Jugabilidad

\- \*\*Multijugador online (hasta 4 jugadores):\*\* Salas creadas o unidas mediante código aleatorio gestionadas con Photon Cloud (PUN 2).

\- \*\*Modo práctica offline con bots:\*\* Partida 100% local (sin Photon) con 1 humano + hasta 3 bots para probar o demostrar el juego sin red.

\- \*\*Generación procedural determinista de mapas:\*\*

&#x20; - Tamaño adaptativo al número de jugadores: \*\*11×11\*\* (2 jugadores), \*\*13×13\*\* (3 jugadores) y \*\*15×15\*\* (4 jugadores).

&#x20; - Muros indestructibles en el perímetro exterior y en coordenadas pares interiores (patrón clásico).

&#x20; - Bloques destructibles con \*\*75% de probabilidad\*\*, dejando siempre las 4 esquinas y sus celdas adyacentes libres (\*spawns seguros\*).

&#x20; - Semilla determinista por nombre de sala (`FNV-1a`) y sincronización de bloques destruidos para \*late-joiners\*.

\- \*\*Sistema de rondas y flujo de sala:\*\*

&#x20; - \*\*Warmup (Calentamiento):\*\* Se juega mientras se espera a más jugadores; no cuenta como victoria oficial. Si un jugador se suicida estando solo muestra el mensaje humorístico `"¿En serio quieres jugar online? Vete al Hello Kitty Online mejor 😂"`; si hay más gente en sala: `"Espero que se te dé mejor la partida que el calentamiento 🤦"`. Al entrar el 2.º jugador se reinicia el mapa una sola vez de forma sincronizada.

&#x20; - \*\*Partida oficial:\*\* El `MasterClient` puede iniciarla cuando hay ≥ 2 participantes activos (humanos y/o bots configurados).

&#x20; - \*\*Espectadores (Late-join):\*\* Los jugadores que entren con la partida oficial ya iniciada pasan a modo espectador hasta la siguiente ronda.

&#x20; - \*\*Traspaso de Master:\*\* Gestión automática por antigüedad con `OnMasterClientSwitched` y actualización de UI.

&#x20; - \*\*Reinicio automático:\*\* Al quedar 1 jugador vivo se muestra `¡Ganador: \[Nickname]!`, se pausa la acción 5 segundos y todos vuelven sincronizadamente al modo Warmup en la misma escena.

&#x20; - \*\*Rellenar con bots en online:\*\* El Master puede configurar 2, 3 o 4 jugadores totales y rellenar la sala con bots sincronizados.

\- \*\*Power-ups (4 tipos):\*\*

&#x20; - 🟦 \*\*Speed:\*\* Reduce `moveDuration` a la mitad (duplica la velocidad, tope `0.03s`).

&#x20; - 🟩 \*\*BombCapacity:\*\* Aumenta en +1 el límite global de bombas activas.

&#x20; - 🟧 \*\*ExplosionRange:\*\* Aumenta en +1 el rango de la explosión en cruz.

&#x20; - 🟪 \*\*InvertControls:\*\* Invierte los controles (WASD/flechas) durante 5 segundos (debuff temporal).

\- \*\*Estética y audio:\*\*

&#x20; - 4 skins de cuerpo entero: \*\*Gato (Naranja), Zorro (Rojo), Mapache (Gris) y Pájaro (Azul)\*\*.

&#x20; - Animaciones direccionales de 4 frames (Abajo, Izquierda, Derecha, Arriba) a \~9 fps.

&#x20; - Sprites Pixel Art para bombas (3 frames), explosiones en cruz (centro, brazos y 4 puntas), muros, bloques, power-ups y UI con \*9-slice\*.

&#x20; - Efectos de sonido 2D (`AudioSource`) y música de fondo en bucle.



\---



\## 🕹️ Controles



| Acción | Tecla / Control |

| :--- | :--- |

| Moverse por la cuadrícula | `W`, `A`, `S`, `D` o Flechas direccionales |

| Colocar bomba | `Espacio` |

| Seleccionar skin (Lobby) | Botones `Anterior` / `Siguiente` |

| Crear / Unirse a sala | Botones UI del Lobby (requiere Nickname) |

| Iniciar partida oficial | Botón `Iniciar Partida` (solo `MasterClient` con ≥ 2 jugadores) |

| Salir al menú | Botón `Salir` (disponible en Warmup, partida, espectador y offline) |



\---



\## 🛠️ Stack Tecnológico



\- \*\*Motor:\*\* Unity 6.3 LTS (`6000.3.29f1`), renderizado 2D / URP 2D con `Global Light 2D`.

\- \*\*Lenguaje:\*\* C# (.NET Standard 2.1).

\- \*\*Red y Matchmaking:\*\* Photon PUN 2 (`com.exitgames.photon`), Photon Cloud.

\- \*\*Testing multijugador local:\*\* \[ParrelSync](https://github.com/VeriorPies/ParrelSync) (clonación del proyecto en el Editor).

\- \*\*Control de versiones:\*\* Git + GitHub (flujo con ramas `main`, `enrique`, `mamen` y Pull Requests).

\- \*\*IA y Automatización:\*\*

&#x20; - \*\*Unity MCP\*\* (`com.coplaydev.unity-mcp`) para exponer escenas, GameObjects, componentes y scripts a agentes.

&#x20; - \*\*Antigravity CLI (`agy`)\*\* con Gemini como agente principal en la nube.

&#x20; - \*\*Parley + IA Local (Ollama / LM Studio / Bionic)\*\* con modelos `qwen2.5-coder:7b`, `llama3.1:8b` y `gpt-oss-20b` (MXFP4) como alternativa sin tokens.

&#x20; - \*\*Copiloto conversacional (ChatGPT / Claude)\*\* para diagnóstico de bugs complejos y refactorizaciones puntuales.



\---



\## 🚀 Cómo ejecutar y probar el proyecto



\### Requisitos previos

1\. \*\*Unity 6.3 LTS\*\* (`6000.3.29f1`) con módulo \*\*Windows Build Support (IL2CPP)\*\*.

2\. Editor de código (Visual Studio Community o VS Code con soporte C#).

3\. Cuenta gratuita de \*\*Photon Engine\*\* con una \*\*AppID Realtime\*\* configurada en `Assets/Photon/PhotonUnityNetworking/Resources/PhotonServerSettings.asset`.

4\. (Opcional para test local de 2 jugadores) Paquete \*\*ParrelSync\*\* instalado vía Package Manager:

&#x20;  `https://github.com/VeriorPies/ParrelSync.git?path=/ParrelSync`



\### Configuración de escenas (Build Settings)

En `File > Build Settings > Scenes In Build` deben estar exactamente en este orden:

1\. `Assets/Scenes/LobbyScene.unity` \*(índice 0)\*

2\. `Assets/Scenes/SampleScene.unity` \*(índice 1)\*



\### Cómo probar

1\. \*\*Modo Offline con bots (1 PC):\*\*

&#x20;  - Abre `LobbyScene`, pulsa \*\*Play\*\*.

&#x20;  - Escribe tu nickname, selecciona skin, pulsa \*\*Calentamiento con bots\*\*, elige número de bots (0–3) y confirma.

&#x20;  - Se cargará `SampleScene` en modo local sin Photon.

2\. \*\*Modo Online (2 jugadores en 1 mismo PC con ParrelSync):\*\*

&#x20;  - Abre `ParrelSync > Clones Manager` y pulsa \*\*Open in New Editor\*\*.

&#x20;  - En ambas ventanas abre `LobbyScene` y pulsa \*\*Play\*\*.

&#x20;  - Ventana 1: escribe nick → \*\*Jugar Online\*\* → (opcional: marcar \*Rellenar con bots\* y elegir 2/3/4) → \*\*Crear Sala\*\*.

&#x20;  - Ventana 2: escribe nick → \*\*Jugar Online\*\* → \*\*Unirse a Sala\*\*.

&#x20;  - En la ventana 1, pulsa \*\*Iniciar Partida\*\* (ya hay ≥ 2 jugadores activos).

3\. \*\*Modo Online (2 PCs distintos):\*\*

&#x20;  - Ambos ejecutan el proyecto (o build `.exe`) conectados a internet con la misma AppID de Photon.

&#x20;  - Uno crea sala y el otro pulsa \*Unirse a Sala\*.



\---



\## 🏗️ Arquitectura del código



```text

Assets/

├── Scenes/

│   ├── LobbyScene.unity          # Menú principal, selección de skin/bots y lobby online

│   └── SampleScene.unity         # Mapa de juego, HUD, cámara y GameManager

├── Resources/

│   ├── PlayerPrefab.prefab       # Jugador/bot en red (PhotonView + PhotonTransformView)

│   ├── BombPrefab.prefab         # Bomba instanciable por red o local

│   ├── ExplosionPrefab.prefab    # Segmento/efecto de explosión

│   ├── PowerUpSpeed.prefab       # 4 prefabs de power-ups

│   ├── PowerUpBomb.prefab

│   ├── PowerUpRange.prefab

│   └── PowerUpInvert.prefab

├── Scripts/

│   ├── GameSession.cs            # Estado estático de sesión (nick, skin, modo offline/bots online)

│   ├── NetworkManager.cs         # Conexión Photon, lobby y AutomaticallySyncScene

│   ├── LobbyUI.cs                # Paneles MainMenu/OnlineLobby, skins, bots, Create/Join

│   ├── GameManager.cs            # Ciclo Warmup/Partida oficial, victoria, espectadores, RPCs y Room Properties

│   ├── MapGenerator.cs           # Generación determinista 11/13/15, bloques, spawns y sincronización

│   ├── PlayerController.cs       # Movimiento interpolado en grid, IsMine, bombas, power-ups, skin

│   ├── BotController.cs          # IA de bots: esquivar peligro, huir y poner bombas

│   ├── BombController.cs         # Mecha 3s, cadena, rango sincronizado, destrucción

│   ├── ExplosionController.cs    # Expansión en cruz, destrucción de bloques/players, spawn power-ups

│   ├── PowerUpController.cs      # Recogida y aplicación sincronizada por red

│   ├── CameraController.cs       # Seguimiento local (solo humano !IsBot \&\& IsMine) / FitCamera

│   ├── PlayerSpriteAnimator.cs   # Animación local por frames según dirección y movimiento

│   ├── BackgroundMusic.cs        # Música en bucle

│   └── FacingDirection.cs        # Enum de direcciones

├── Sprites/                      # Personajes, Bombas/Explosiones, Suelo, UI, PowerUps

└── Audio/                        # SFX y BGM



\### Flujo de red clave (Photon PUN 2)



\- \*\*Room Custom Properties:\*\* `isGameStarted`, `fillBots`, `botTarget`, `roundId`, `activeActors`, `matchEnded`, `winnerName`, `endMessage`, `mapSeed`, `mapPlayerCount`, `mapGenId`.

\- \*\*Autoridad local:\*\*

&#x20; - Cada cliente instancia solo a su propio jugador humano con `PhotonNetwork.Instantiate`.

&#x20; - El `MasterClient` instancia los bots con `PhotonNetwork.InstantiateRoomObject`.

&#x20; - En `PlayerController`, el input se restringe a humanos locales (`!IsBot \&\& (offline || photonView.IsMine)`).

\- \*\*Sincronización de fin de ronda y desbloqueo:\*\*

&#x20; - El estado de fin de ronda se propaga mediante `MatchEndedPropertyKey` + `EndMessagePropertyKey` en Room Properties (en lugar de depender solo de RPC sobre objetos de escena).

&#x20; - Cuando `Time.timeScale == 0f` (pausa de victoria), `GameManager.Update()` llama a `PhotonNetwork.NetworkingClient.Service()` para mantener vivos el envío/recepción de paquetes y ACKs de Photon (ya que `FixedUpdate` se detiene con `timeScale = 0`).



\---



\## 🤖 Desarrollo con Agentes de IA y Proceso de Depuración



El requisito principal del \*\*DevChallenge 3\*\* era desarrollar el proyecto con agentes de IA y documentar el proceso real. Nuestra experiencia incluyó aciertos, límites de cuota y el fracaso práctico de los modelos locales pequeños.



\### Herramientas y evolución

1\. \*\*Configuración inicial y Unity MCP:\*\*

&#x20;  - Instalación de \*\*Unity MCP\*\* y \*\*Antigravity CLI (`agy`)\*\*.

&#x20;  - Uso de `agy` para generar la base: `PlayerController`, `MapGenerator`, `BombController`, `ExplosionController`, `GameManager`, `LobbyUI` y `NetworkManager`.

&#x20;  - Aprendizaje clave: no pedirle que edite `.unity`/`.prefab`/`.meta` como YAML a mano; usar siempre MCP para preservar GUIDs.

2\. \*\*Fracaso de la IA local para \*tool-calling\*:\*\*

&#x20;  - Probamos Ollama, LM Studio y Bionic con `qwen2.5-coder:7b`, `llama3.1:8b` y `gpt-oss-20b` (MXFP4) en equipos con RTX 3060 Ti / 4060 Ti (8 GB VRAM) y 16–32 GB de RAM.

&#x20;  - Aunque se configuró \*offload\* de expertos MoE a CPU (`n\_cpu\_moe`), contexto 8192, KV Cache `Q8\_0` y `Parley`, los modelos fallaban al invocar herramientas MCP: devolvían JSON en texto plano, entraban en bucles de `old\_string was not found`, excedían límites de contexto (`openai\_round\_limit`) o devolvían `openai\_stream\_error`.

&#x20;  - Incluso tareas mínimas (cambiar `moveDuration`) consumían horas de iteración sin resultado estable, lo que motivó volver a `agy` cuando se reiniciaban los tokens semanales y usar un chat copiloto para los parches finales.

3\. \*\*Límites de `agy` y trabajo híbrido:\*\*

&#x20;  - `agy` resolvió correctamente la base y la mayoría de refactorizaciones (Lobby, bots, Warmup, power-ups), pero en tareas muy largas agotaba cuota a mitad de proceso dejando archivos a medio editar.

&#x20;  - La solución fue dividir en prompts atómicos, revisar con `git diff`/`grep` y aplicar ajustes precisos.



\### Bugs críticos resueltos durante el desarrollo



| Problema detectado | Causa | Solución aplicada |

| :--- | :--- | :--- |

| `CS0120: PhotonView.IsMine` | Uso estático de `PhotonView.IsMine` | Buscar instancia con `FindObjectsByType<PhotonView>(FindObjectsSortMode.None)` y comprobar `vista.IsMine \&\& !IsBot` |

| `Operation SetProperties (252) ... client state: Leaving` | `SetCustomProperties` invocado tras `LeaveRoom()` | Guards `!PhotonNetwork.InRoom` y `NetworkClientState != Joined`; quitar `IsOfficialMatchRunning = true` prematuro en `LobbyUI.StartGame()`; esperar `OnLeftRoom()` |

| Cliente congelado (`timeScale=0`) cuando gana el Master | `Time.timeScale = 0` detenía `FixedUpdate()` y Photon dejaba de procesar ACKs/mensajes entrantes; además se pausaba en Warmup | Pausar solo si `IsOfficialMatchRunning == true`; llamar a `PhotonNetwork.NetworkingClient.Service()` en `Update()` cuando `Time.timeScale == 0f` |

| Cámara siguiendo a un bot en el Master | Los bots creados con `InstantiateRoomObject` tienen `IsMine == true` en Master | Filtrar `!IsBot` y usar slots deterministas por `ActorNumber` |

| Doble `StartGameButton` / botones muertos | Restos de UI en `OnlineLobbyPanel` y `SetLobbyButtonsInteractable(false)` | Eliminar botón duplicado, asignar referencias por MCP y reactivar en `RefreshUI()` |



\---



\## 📌 Decisiones de diseño y descartes



\- \*\*Descartado \*Among Us\* / Isaac completo:\*\* Complejidad excesiva para 4 semanas (roles ocultos, sinergias de ítems, procedural complejo). Bomberman ofrece núcleo sólido, legible y sincronizable en red.

\- \*\*Mapa procedural con semilla determinista en lugar de mapa fijo:\*\* Mantiene la rejugabilidad y garantiza igualdad entre clientes.

\- \*\*Room Properties para estado de ronda/fin:\*\* Más fiable que RPCs sobre `PhotonView` de escena cuando el objeto no se instancia por red.

\- \*\*Modo offline con bots independiente de Photon:\*\* Permite demo y pruebas sin conexión.



\---



\## 📄 Licencia y créditos



Proyecto académico sin ánimo de lucro desarrollado para el \*\*DevChallenge 3\*\*.



\- Sprites Pixel Art y recursos de audio libres/CC0 integrados en el repositorio.

\- Photon PUN 2 (Free Tier) © Exit Games GmbH.

\- ParrelSync © VeriorPies (MIT).

\- Unity MCP © CoplayDev (MIT).

