# 💣 Bomberman Multiplayer 2D (DevChallenge 3)

Juego multijugador *hyper-casual* 2D estilo Bomberman, desarrollado en **Unity 6.3 LTS** con **Photon PUN 2**, estética **Pixel Art top-down**, modo online con salas de hasta 4 jugadores, bots controlados por IA, modo práctica offline y un flujo completo de *Warmup* / partida oficial / espectadores.

Proyecto académico desarrollado en equipo combinando **agentes de IA conectados a Unity mediante MCP** (Model Context Protocol), iteración de prompts y depuración asistida.

---

## 👥 Autores

| Miembro | GitHub | Rol principal |
| :--- | :--- | :--- |
| **Enrique Díaz Roderó** | [@enrique-diaz-rodero](https://github.com/enrique-diaz-rodero) | Arquitectura de red (Photon PUN 2), Gameplay core, sincronización de rondas, integración MCP/IA |
| **Mamen Busquets** | [@MamenBusquets](https://github.com/MamenBusquets) | Generación de mapas, integración de sprites/animaciones Pixel Art, audio, UI/Lobby y pruebas |

---

## 📦 Descarga

[Descargar Bomberman Multiplayer para Windows (v1.0.0)](https://github.com/enrique-diaz-rodero/BombermanMultiplayer/releases/latest)

> El archivo descargado es un `.zip`. Descomprímelo por completo y ejecuta `BombermanMultiplayer.exe`.

---

## 🎮 Características principales

### Jugabilidad
- **Multijugador online (hasta 4 jugadores):** Salas creadas o unidas mediante código aleatorio gestionadas con Photon Cloud (PUN 2).
- **Modo práctica offline con bots:** Partida 100% local (sin Photon) con 1 humano + hasta 3 bots para probar o demostrar el juego sin red.
- **Generación procedural determinista de mapas:**
  - Tamaño adaptativo al número de jugadores: **11×11** (2 jugadores), **13×13** (3 jugadores) y **15×15** (4 jugadores).
  - Muros indestructibles en el perímetro exterior y en coordenadas pares interiores (patrón clásico).
  - Bloques destructibles con **75% de probabilidad**, dejando siempre las 4 esquinas y sus celdas adyacentes libres (*spawns seguros*).
  - Semilla determinista por nombre de sala (`FNV-1a`) y sincronización de bloques destruidos para *late-joiners*.
- **Sistema de rondas y flujo de sala:**
  - **Warmup (Calentamiento):** Se juega mientras se espera a más jugadores; no cuenta como victoria oficial. Al entrar el 2.º jugador se reinicia el mapa una sola vez de forma sincronizada.
  - **Partida oficial:** El `MasterClient` puede iniciarla cuando hay ≥ 2 participantes activos (humanos y/o bots configurados).
  - **Espectadores (Late-join):** Los jugadores que entren con la partida oficial ya iniciada pasan a modo espectador hasta la siguiente ronda.
  - **Traspaso de Master:** Gestión automática por antigüedad con `OnMasterClientSwitched` y actualización de UI.
  - **Reinicio automático:** Al quedar 1 jugador vivo se muestra `¡Ganador: [Nickname]!`, se pausa la acción 5 segundos y todos vuelven sincronizadamente al modo Warmup en la misma escena.
  - **Rellenar con bots en online:** El Master puede configurar 2, 3 o 4 jugadores totales y rellenar la sala con bots sincronizados.
- **Power-ups (4 tipos):**
  - 🟦 **Speed:** Reduce `moveDuration` a la mitad (duplica la velocidad, tope `0.03s`).
  - 🟩 **BombCapacity:** Aumenta en +1 el límite global de bombas activas.
  - 🟧 **ExplosionRange:** Aumenta en +1 el rango de la explosión en cruz.
  - 🟪 **InvertControls:** Invierte los controles (WASD/flechas) durante 5 segundos (debuff temporal).
- **Estética y audio:**
  - 4 skins de cuerpo entero: **Gato (Naranja), Zorro (Rojo), Mapache (Gris) y Pájaro (Azul)**.
  - Animaciones direccionales de 4 frames (Abajo, Izquierda, Derecha, Arriba) a ~9 fps.
  - Sprites Pixel Art para bombas (3 frames), explosiones en cruz (centro, brazos y 4 puntas), muros, bloques, power-ups y UI con *9-slice*.
  - Efectos de sonido 2D (`AudioSource`) y música de fondo en bucle.

---

## 🕹️ Controles

| Acción | Tecla / Control |
| :--- | :--- |
| Moverse por la cuadrícula | `W`, `A`, `S`, `D` o Flechas direccionales |
| Colocar bomba | `Espacio` |
| Seleccionar skin (Lobby) | Botones `Anterior` / `Siguiente` |
| Crear / Unirse a sala | Botones UI del Lobby (requiere Nickname) |
| Iniciar partida oficial | Botón `Iniciar Partida` (solo `MasterClient` con ≥ 2 jugadores) |
| Salir al menú | Botón `Salir` (disponible en Warmup, partida, espectador y offline) |

---

## 🛠️ Stack Tecnológico

- **Motor:** Unity 6.3 LTS (`6000.3.29f1`), renderizado 2D / URP 2D con `Global Light 2D`.
- **Lenguaje:** C# (.NET Standard 2.1).
- **Red y Matchmaking:** Photon PUN 2 (`com.exitgames.photon`), Photon Cloud.
- **Testing multijugador local:** [ParrelSync](https://github.com/VeriorPies/ParrelSync) (clonación del proyecto en el Editor).
- **Control de versiones:** Git + GitHub (flujo con ramas `main`, `enrique`, `mamen` y Pull Requests).
- **IA y Automatización:**
  - **Unity MCP** (`com.coplaydev.unity-mcp`) para exponer escenas, GameObjects, componentes y scripts a agentes.
  - **Antigravity CLI (`agy`)** con Gemini como agente principal en la nube.
  - **Parley + IA Local (Ollama / LM Studio / Bionic)** con modelos `qwen2.5-coder:7b`, `llama3.1:8b` y `gpt-oss-20b` (MXFP4) como alternativa sin tokens.
  - **Copiloto conversacional (Deepseek)** para diagnóstico de bugs complejos y refactorizaciones puntuales.

---

## 🚀 Cómo ejecutar y probar el proyecto

### Requisitos previos
1. **Unity 6.3 LTS** (`6000.3.29f1`) con módulo **Windows Build Support (IL2CPP)**.
2. Editor de código (Visual Studio Community o VS Code con soporte C#).
3. Cuenta gratuita de **Photon Engine** con una **AppID Realtime** configurada en `Assets/Photon/PhotonUnityNetworking/Resources/PhotonServerSettings.asset`.
4. (Opcional para test local de 2 jugadores) Paquete **ParrelSync** instalado vía Package Manager:
   `https://github.com/VeriorPies/ParrelSync.git?path=/ParrelSync`

### Configuración de escenas (Build Profiles)
En `File > Build Profiles > Scene List` deben estar exactamente en este orden:
1. `Assets/Scenes/LobbyScene.unity` *(índice 0)*
2. `Assets/Scenes/SampleScene.unity` *(índice 1)*

### Cómo probar
1. **Modo Offline con bots (1 PC):**
   - Abre `LobbyScene`, pulsa **Play**.
   - Escribe tu nickname, selecciona skin, pulsa **Calentamiento con bots**, elige número de bots (0–3) y confirma.
   - Se cargará `SampleScene` en modo local sin Photon.
2. **Modo Online (2 jugadores en 1 mismo PC con ParrelSync):**
   - Abre `ParrelSync > Clones Manager` y pulsa **Open in New Editor**.
   - En ambas ventanas abre `LobbyScene` y pulsa **Play**.
   - Ventana 1: escribe nick → **Jugar Online** → (opcional: marcar *Rellenar con bots* y elegir 2/3/4) → **Crear Sala**.
   - Ventana 2: escribe nick → **Jugar Online** → **Unirse a Sala**.
   - En la ventana 1, pulsa **Iniciar Partida** (ya hay ≥ 2 jugadores activos).
3. **Modo Online (2 PCs distintos):**
   - Ambos ejecutan el proyecto (o el build `.exe` de la sección [Descarga](#-descarga)) conectados a internet con la misma AppID de Photon.
   - Uno crea sala y el otro pulsa *Unirse a Sala*.

---

## 🏗️ Arquitectura del código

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
│   ├── GameManager.cs           # Ciclo Warmup/Partida oficial, victoria, espectadores, RPCs y Room Properties
│   ├── MapGenerator.cs           # Generación determinista 11/13/15, bloques, spawns y sincronización
│   ├── PlayerController.cs       # Movimiento interpolado en grid, IsMine, bombas, power-ups, skin
│   ├── BotController.cs          # IA de bots: esquivar peligro, huir y poner bombas
│   ├── BombController.cs         # Mecha 3s, cadena, rango sincronizado, destrucción
│   ├── ExplosionController.cs    # Expansión en cruz, destrucción de bloques/players, spawn power-ups
│   ├── PowerUpController.cs      # Recogida y aplicación sincronizada por red
│   ├── CameraController.cs       # Seguimiento local (solo humano !IsBot && IsMine) / FitCamera
│   ├── PlayerSpriteAnimator.cs   # Animación local por frames según dirección y movimiento
│   ├── BackgroundMusic.cs        # Música en bucle
│   └── FacingDirection.cs        # Enum de direcciones
├── Sprites/                      # Personajes, Bombas/Explosiones, Suelo, UI, PowerUps
└── Audio/                        # SFX y BGM
```

### Flujo de red clave (Photon PUN 2)

- **Room Custom Properties:** `isGameStarted`, `fillBots`, `botTarget`, `roundId`, `activeActors`, `matchEnded`, `winnerName`, `endMessage`, `mapSeed`, `mapPlayerCount`, `mapGenId`.
- **Autoridad local:**
  - Cada cliente instancia solo a su propio jugador humano con `PhotonNetwork.Instantiate`.
  - El `MasterClient` instancia los bots con `PhotonNetwork.InstantiateRoomObject`.
  - En `PlayerController`, el input se restringe a humanos locales (`!IsBot && (offline || photonView.IsMine)`).
- **Sincronización de fin de ronda y desbloqueo:**
  - El estado de fin de ronda se propaga mediante `MatchEndedPropertyKey` + `EndMessagePropertyKey` en Room Properties (en lugar de depender solo de RPC sobre objetos de escena).
