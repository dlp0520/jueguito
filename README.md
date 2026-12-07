# GatoGame (Proyecto Unity 3D)

Juego de acción y combate cuerpo a cuerpo en tercera persona desarrollado en Unity (URP + New Input System + AI Navigation). El jugador debe sobrevivir y derrotar 6 oleadas progresivas de enemigos (**Lobos** y **Gatos**, incluyendo jefes en los niveles 5 y 6) mientras gestiona su vida, sus vidas restantes y recoge cruces verdes curativas en el mapa.

---

## 1. ¿Cómo funciona el juego?

### Flujo de la partida
1. **Menú Principal (`MenuPrincipalUI`)**: Al iniciar la escena `SampleScene.unity`, el juego arranca pausado (`Time.timeScale = 0f`) mostrando el menú principal con opciones de **Jugar** y **Créditos**.
2. **Selección de Personaje (`SelectorPersonaje`)**: Al pulsar **Jugar**, se muestra el panel de selección de personaje, vincula la cámara en tercera persona y el HUD de vida al personaje elegido, y reanuda el tiempo (`Time.timeScale = 1f`).
3. **Combate por Niveles (`GestorNiveles`)**: El jugador avanza a través de **6 niveles**. Cada nivel genera una oleada específica de lobos y/o gatos en posiciones libres alrededor del jugador. Al derrotar a todos los enemigos de un nivel, tras una breve pausa (`nextLevelDelay = 1.25s`), comienza automáticamente el siguiente nivel.
4. **Vida, Curación y Vidas (`ComponenteVida`, `SistemaVidasJugador`, `SpawnerCruzVerde`)**:
   - El jugador inicia con **100 de vida** y **3 vidas** (`vidasIniciales = 3`, máximo `9`).
   - Cada 15 segundos aparecen **Cruces Verdes** (`CruzVerdePickup`) en el mapa (máximo 2 simultáneas) que curan un **+10%** de la vida máxima al recogerlas.
   - Si la vida del jugador llega a 0, reaparece en `respawnPosition` con 100% de vida y pierde 1 vida. Al llegar a **0 vidas**, se muestra la pantalla de **Game Over** y el juego se pausa.
5. **Pausa y Victoria**:
   - Pulsar **ESC** abre/cierra el menú de pausa (`MenuPausaUI`), pausando también la música de fondo (`MusicaFondoManager`) y los pasos del jugador.
   - Al completar el **Nivel 6**, se muestra el **Panel de Victoria** con botón para reiniciar la partida.

---

## 2. Controles

| Acción | Entrada | Script responsable |
| :--- | :--- | :--- |
| Moverse | `W`, `A`, `S`, `D` (relativo a la cámara) | `ControladorJugador.cs` |
| Saltar | `Espacio` | `ControladorJugador.cs` |
| Ataque cuerpo a cuerpo | `Clic izquierdo` | `ControladorJugador.cs` |
| Rotar cámara | Mantener `Clic derecho` + mover ratón | `CamaraTerceraPersona.cs` |
| Zoom de cámara | `Rueda del ratón` | `CamaraTerceraPersona.cs` |
| Pausar / Continuar | `ESC` | `MenuPausaUI.cs` |

---

## 3. Progresión de los 6 Niveles (`GestorNiveles.cs`)

| Nivel | Enemigos generados | Características clave |
| :---: | :--- | :--- |
| **1** | 1 Lobo normal | Velocidad `4.0`, Daño `5`, Alcance `1.9`, Vida `100` |
| **2** | 2 Lobos normales | Mismas estadísticas base |
| **3** | 2 Lobos normales + 1 Gato normal | El gato se mueve al doble de velocidad (`8.0`), Daño `2`, Alcance `2.0`, Vida `100` |
| **4** | 3 Lobos normales + 2 Gatos normales | Combinación de persecución terrestre y saltos en plataformas |
| **5** | **1 Lobo Jefe (`WolfBoss_L5`)** | Escala `1.35x`, Velocidad `2.6`, Daño `7`, Alcance `2.3`, Vida `180` |
| **6** | 4 Gatos normales + **1 Gato Jefe (`CatBoss_L6`)** | Gato Jefe: Escala `2.0x`, Velocidad `8.0`, Daño `5`, Alcance `2.3`, Vida `150` |

> Si un enemigo cae fuera del mapa (`y < -15f`), `GestorNiveles` lo elimina automáticamente para evitar que la oleada quede bloqueada.

---

## 4. Inteligencia Artificial de los NPCs

El proyecto utiliza **dos sistemas de IA diferenciados** según el tipo de enemigo, filtrados mediante el componente `EnemyIdentity` (`EnemyType`: `Cat`, `Wolf`, `Dog`, `Robot`, `Other`):

### A. IA Terrestre con Evasión de Obstáculos (`ControladorEnemigo.cs` — Lobos)
Utilizada por los **Lobos** (y cualquier enemigo que no tenga `CatPlatformAI` activo). Funciona mediante `CharacterController` sin depender de NavMesh:

1. **Detección del objetivo**: Busca automáticamente al objeto con tag `"Player"` si `target` no está asignado o se desactiva.
2. **Máquina de estados implícita en `Update()`**:
   - **Patrulla / Divagar (`distancia > detectRange`)**: Elige un punto aleatorio dentro de `wanderRadius` (`16m`), limitado a `[-mapHalfExtent, mapHalfExtent]`, y camina hacia él al `60%` de su velocidad (`wanderSpeedMultiplier = 0.6f`). Recalcula destino al llegar (`< 1.2m`) o tras `wanderInterval` (`3.5s ± 30%`).
   - **Persecución (`attackRange < distancia <= detectRange`)**: Se dirige hacia el jugador a velocidad completa (`moveSpeed`) aplicando evasión de obstáculos.
   - **Ataque (`distancia <= attackRange` y `diferenciaAltura <= maxAttackHeightDiff`)**: Se detiene, gira hacia el jugador y, cuando termina `attackCooldown`, dispara la animación `Attack`, reproduce `sonidoAtaque` y llama a `_vidaObjetivo.RecibirDano(attackDamage)`.
3. **Evasión de Obstáculos (`CalcularDireccionConEvasion`)**:
   - Lanza un `Physics.SphereCastNonAlloc` hacia la dirección deseada (`obstacleDetectDistance = 2.4f`, `obstacleCheckRadius = 0.45f`), ignorando el suelo (`"Ground"`), al propio enemigo y al jugador.
   - Si detecta un obstáculo, prueba ángulos alternativos en abanico: **±35°, ±70° y ±105°**, recordando el último lado exitoso (`_ultimoLadoEvasion`) para evitar oscilar de izquierda a derecha. Si todos fallan, gira 90°.
4. **Audio Espacial 3D Dinámico**:
   - Alterna entre `sonidosPasivo` (cada `5–10s`) y `sonidosHostil` (cada `3–6s`) sin repetir el mismo clip dos veces seguidas, con transición inmediata al detectar al jugador.
5. **Muerte / Reaparición**:
   - En modo niveles (`respawnOnDeath = false`), dispara el evento `AlSerDerrotado` hacia `GestorNiveles` y se destruye.
   - Si `respawnOnDeath = true`, busca una posición libre con `Physics.OverlapSphereNonAlloc` a una distancia mínima `minDistanceFromPlayer` del jugador y reinicia su vida.

### B. IA 3D en Plataformas con NavMesh y Saltos Parabólicos (`CatPlatformAI.cs` — Gatos)
Utilizada exclusivamente por enemigos con `EnemyIdentity.IsCat == true` (si no es gato, el script se desactiva en `Awake()`). Cuando `CatPlatformAI` está activo, `ControladorEnemigo.Update()` cede el control de movimiento/combate y solo queda a cargo del evento de muerte.

1. **Navegación con `NavMeshAgent` (`com.unity.ai.navigation`)**:
   - Desactiva `autoTraverseOffMeshLink` y `updateRotation` para controlar manualmente los saltos y la rotación visual con `modelYawOffset`.
   - Recalcula la ruta hacia el jugador cada `destinationUpdateInterval` (`0.15s`) para optimizar rendimiento.
2. **Estados**:
   - **Patrulla (`distanciaHorizontal > chaseRange`)**: Genera puntos aleatorios en `wanderRadius` (`18m`), los proyecta sobre la malla navegable con `NavMesh.SamplePosition` y los asigna al agente.
   - **Persecución (`distanciaHorizontal <= chaseRange`)**: Persigue al jugador sobre el NavMesh.
   - **Ataque (`distanciaHorizontal <= attackRange` y `diferenciaAltura <= maxAttackHeightDiff`)**: Detiene el agente, gira suavemente hacia el jugador y ataca respetando `attackCooldown`.
3. **Salto Parabólico en `NavMeshLink` (`RealizarSaltoParabolico`)**:
   - Cuando `_agent.isOnOffMeshLink` es verdadero, pausa el agente, dispara el trigger `Jump` del `Animator` y ejecuta una corrutina de duración `jumpDuration` (`0.55s`).
   - Interpola linealmente entre `inicio` y `fin` (`Vector3.Lerp`) y suma una curva senoidal vertical:
     $$\text{alturaArco} = \sin(\pi \cdot t) \cdot \text{jumpArcHeight}$$
   - Al aterrizar, llama a `_agent.CompleteOffMeshLink()` y usa `NavMesh.SamplePosition` + `Warp` como red de seguridad si quedó ligeramente fuera del NavMesh.

---

## 5. Variables y Dónde se Usan (Referencia por Script)

Todos los scripts de gameplay viven en `Assets/Scripts/` bajo el `namespace GatoGame`.

### `ControladorJugador.cs` (En el GameObject del Jugador, ej. `np`)
| Variable | Tipo | Valor por defecto | Uso |
| :--- | :--- | :--- | :--- |
| `moveSpeed` | `float` | `4.5f` | Velocidad de desplazamiento horizontal (m/s). |
| `rotationSpeed` | `float` | `12f` | Velocidad de interpolación (`Slerp`) al girar hacia el movimiento. |
| `jumpHeight` | `float` | `1.5f` | Altura máxima del salto (calculada con $\sqrt{h \cdot -2g}$). |
| `gravity` | `float` | `-20f` | Gravedad vertical aplicada al `CharacterController`. |
| `modelYawOffset` | `float` | `180f` | Corrección de orientación Y del modelo 3D. |
| `attackCooldown` | `float` | `0.35f` | Tiempo mínimo entre ataques cuerpo a cuerpo. |
| `attackDamage` | `float` | `10f` | Daño infligido al enemigo más cercano en rango. |
| `attackRange` | `float` | `2.4f` | Radio de la esfera `Physics.OverlapSphereNonAlloc` del golpe. |
| `respawnPosition` | `Vector3` | `(0, 0.758, 0)` | Coordenadas donde reaparece el jugador al morir. |
| `sonidoCaminar` / `volumenPasos` | `AudioClip` / `float` | `null` / `0.65f` | Audio en bucle de pasos mientras camina en el suelo. |

### `CamaraTerceraPersona.cs` (En `Main Camera`)
| Variable | Tipo | Valor por defecto | Uso |
| :--- | :--- | :--- | :--- |
| `target` | `Transform` | Auto (`Player`) | Personaje seguido por la cámara. |
| `targetOffset` | `Vector3` | `(0, 0.6, 0)` | Punto de enfoque sobre el personaje. |
| `distance`, `minDistance`, `maxDistance` | `float` | `4.0f`, `2.0f`, `10.0f` | Distancia actual y límites del zoom con la rueda. |
| `yaw`, `pitch` | `float` | `0f`, `20f` | Ángulos horizontal y vertical (pitch limitado entre `5°` y `70°`). |
| `sensitivity`, `zoomSpeed` | `float` | `0.2f`, `0.5f` | Sensibilidad de órbita con clic derecho y velocidad de zoom. |
| `followSmoothTime` | `float` | `0.08f` | Suavizado de `Vector3.SmoothDamp`. |
| `useBounds`, `minBounds`, `maxBounds` | `bool`, `Vector3` | `true`, `(-66, 0.8, -66)` a `(66, 35, 66)` | Límites espaciales para que la cámara no salga del mapa. |
| `evitarColisiones`, `radioColision`, `margenPared` | `bool`, `float` | `true`, `0.25f`, `0.15f` | `SphereCastNonAlloc` para acercar la cámara ante paredes/obstáculos. |

### `ComponenteVida.cs` (En Jugador y Enemigos)
| Variable / Propiedad | Tipo | Valor por defecto | Uso |
| :--- | :--- | :--- | :--- |
| `maxHealth` | `float` | `100f` | Vida máxima de la entidad. |
| `VidaActual`, `VidaNormalizada`, `EstaMuerto` | `float` / `bool` | — | Estado actual de salud. |
| `AlCambiarVida`, `AlMorir` | `event Action` | — | Eventos escuchados por HUD, `SistemaVidasJugador`, `ControladorJugador` y `ControladorEnemigo`. |

### `ControladorEnemigo.cs` (En Prefabs de Lobo y Gato)
| Variable | Tipo | Valor por defecto | Uso |
| :--- | :--- | :--- | :--- |
| `target` | `Transform` | Auto (`Player`) | Objetivo a perseguir. |
| `moveSpeed`, `rotationSpeed`, `gravity`, `modelYawOffset` | `float` | `4.0f`, `8f`, `-20f`, `180f` | Movimiento y física terrestre. |
| `detectRange`, `attackRange`, `maxAttackHeightDiff` | `float` | `30f`, `1.9f`, `1.4f` | Distancias de detección y ataque. |
| `attackDamage`, `attackCooldown` | `float` | `5f`, `1.2f` | Daño y enfriamiento de ataque. |
| `respawnOnDeath`, `mapHalfExtent`, `minDistanceFromPlayer`, `spawnY` | `bool` / `float` | `true`, `60f`, `12f`, `0.05f` | Reaparición cuando no está gestionado por niveles. |
| `wanderRadius`, `wanderInterval`, `wanderSpeedMultiplier` | `float` | `16f`, `3.5f`, `0.6f` | Parámetros de patrulla fuera de rango. |
| `obstacleDetectDistance`, `obstacleCheckRadius` | `float` | `2.4f`, `0.45f` | Parámetros del `SphereCastNonAlloc` de evasión. |
| `sonidosPasivo`, `sonidosHostil`, `sonidoAtaque`, `volumenAudio`, `intervaloSonidoPasivo`, `intervaloSonidoHostil` | Audio | `0.85f`, `(5,10)`, `(3,6)` | Audio 3D espacial de comportamiento. |

### `CatPlatformAI.cs` y `EnemyIdentity.cs` (En Prefab de Gato)
| Variable | Tipo | Valor por defecto | Uso |
| :--- | :--- | :--- | :--- |
| `enemyType` (`EnemyIdentity`) | `EnemyType` | `EnemyType.Cat` | Activa `CatPlatformAI` solo si es `Cat`. |
| `chaseRange`, `destinationUpdateInterval` | `float` | `45f`, `0.15f` | Rango de persecución y frecuencia de `SetDestination`. |
| `jumpDuration`, `jumpArcHeight` | `float` | `0.55f`, `1.6f` | Duración y altura del arco parabólico al cruzar un `NavMeshLink`. |
| `attackRange`, `maxAttackHeightDiff`, `attackDamage`, `attackCooldown` | `float` | `2.0f`, `1.4f`, `8f`, `1.1f` | Parámetros de combate del gato. |
| `wanderRadius`, `wanderInterval`, `mapHalfExtent` | `float` | `18f`, `3.5f`, `60f` | Patrulla sobre el NavMesh. |

### `GestorNiveles.cs` (En `LevelManager`)
| Variable | Tipo | Valor por defecto | Uso |
| :--- | :--- | :--- | :--- |
| `wolfPrefab`, `catPrefab` | `GameObject` | — | Prefabs instanciados en cada oleada. |
| `wolfBaseSpeed`, `wolfBaseDamage`, `wolfBaseRange`, `wolfBaseHealth` | `float` | `4.0f`, `5.0f`, `1.9f`, `100f` | Estadísticas base del lobo normal. |
| `bossWolfScaleMultiplier`, `bossWolfSpeed`, `bossWolfDamage`, `bossWolfRange`, `bossWolfHealth` | `float` | `1.35f`, `2.6f`, `7.0f`, `2.3f`, `180f` | Estadísticas del Lobo Jefe (Nivel 5). |
| `bossCatScaleMultiplier`, `bossCatHealth` | `float` | `2.0f`, `150f` | Estadísticas del Gato Jefe (Nivel 6). |
| `mapHalfExtent`, `minDistanceFromPlayer`, `maxDistanceFromPlayer`, `spawnY`, `nextLevelDelay` | `float` | `60f`, `10f`, `22f`, `0.05f`, `1.25f` | Reglas de generación y transición entre niveles. |

### Otros Sistemas (`LevelManager`, HUD y Menús)
- **`SistemaVidasJugador.cs`** (`LevelManager`): `vidasIniciales = 3`, `vidasMaximas = 9`, `textoVidas`, `panelGameOver`. Singleton `Instance`.
- **`SpawnerCruzVerde.cs`** (`LevelManager`): `cruzVerdePrefab`, `intervaloAparicion = 15f`, `maximoActivas = 2`, `mapHalfExtent = 60f`, `alturaSpawn = 1.0f`.
- **`CruzVerdePickup.cs`** (Prefab Cruz Verde): `porcentajeCuracion = 0.10f`, `velocidadGiro = 90f`, `amplitudFlotacion = 0.2f`, `velocidadFlotacion = 2.5f`.
- **`MusicaFondoManager.cs`** (`LevelManager`): `musicaFondo`, `volumen = 0.45f`. Pausa y reanuda automáticamente según `Time.timeScale`.
- **`PlayerHealthHUD.cs`** (`PlayerHUDCanvas`): `playerHealth`, `fillImage`, `healthText`. Cambia de color (verde → naranja `≤50%` → rojo pulsante `≤25%`) y muestra destellos al recibir daño o curarse.
- **`WorldHealthBar.cs`** (Enemigos): `healthComponent`, `fillImage`, `healthText`. Barra flotante en World Space orientada siempre a `Camera.main`.
- **`MenuPrincipalUI.cs`** (`MainMenuCanvas`): `panelMenu`, `panelCreditos`, `characterSelectCanvas`.
- **`MenuPausaUI.cs`** (`PauseMenuCanvas`): `panelPausa`, `botonContinuar`, `botonVolverAlMenu`.
- **`SelectorPersonaje.cs`** (`CharacterSelectCanvas`): `personajeNicolas`, `personajeDiego`, `panelSeleccion`, `camaraTerceraPersona`, `playerHealthHUD`.

---

## 6. Cómo abrir el proyecto

1. Clona el repositorio:
   ```bash
   git clone https://github.com/dlp0520/jueguito.git
   ```
2. Abre **Unity Hub**, haz clic en **Add → Add project from disk** y selecciona la carpeta del repositorio.
3. Abre la escena principal en `Assets/Scenes/SampleScene.unity` y pulsa **Play**.
