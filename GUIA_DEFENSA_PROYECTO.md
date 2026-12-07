# Guía de Defensa del Proyecto — GatoGame (Unity)

Esta guía resume dónde se encuentra cada sistema del juego, qué parámetros controlan el comportamiento de los personajes y enemigos, y cómo modificar niveles, estadísticas y tamaños durante una demostración o defensa.

---

## 1. Estructura General del Proyecto

- **Escena principal:** `Assets/Scenes/SampleScene.unity`
- **Scripts (`Assets/Scripts/`):**
  - `ControladorJugador.cs` — Movimiento (WASD), salto (Espacio), gravedad, ataque cuerpo a cuerpo (clic izquierdo) y reaparición del jugador.
  - `ComponenteVida.cs` — Sistema reutilizable de vida (usado tanto por el jugador como por los enemigos).
  - `SelectorPersonaje.cs` — Pantalla inicial para elegir entre **Nicolas** (`np`) y **Diego** (`diego`).
  - `ControladorEnemigo.cs` — IA de persecución, ataque y muerte de enemigos (lobos y gatos).
  - `GestorNiveles.cs` — Progresión de los 6 niveles, generación de enemigos, transición entre oleadas y pantalla de victoria/reinicio.
  - `CamaraTerceraPersona.cs` — Cámara en tercera persona con órbita (clic derecho) y zoom (rueda del ratón).
  - `PlayerHealthHUD.cs` — Barra y porcentaje de vida del jugador en pantalla.
  - `WorldHealthBar.cs` — Barra de vida flotante sobre la cabeza de cada enemigo.
- **Modelos 3D (`Assets/Models/`):** `np.fbx` (Nicolas), `diego.fbx` (Diego), además de los modelos de enemigos.
- **Animators (`Assets/Animators/`):** `GatoAnimator.controller` (compartido por Nicolas y Diego), `GatoEnemyAnimator.controller` y `WolfAnimator.controller`.
- **Materiales y Texturas:**
  - Nicolas (`np`): `Assets/Materials/NpMaterial.mat`
  - Diego (`diego`): `Assets/Materials/Material_0.001.mat` con textura `Assets/Textures/textuta_diego.png`.

---

## 2. Personajes Jugables y Selección Inicial

En la jerarquía de `SampleScene` existen dos GameObjects jugables con el tag `"Player"`:
- **`np`** (Nicolas)
- **`diego`** (Diego)

Ambos comparten el mismo esqueleto (`Esqueleto`) y el mismo `Animator` (`GatoAnimator.controller`, con los parámetros `IsWalking` y `Attack`), por lo que ejecutan exactamente las mismas animaciones.

### ¿Cómo funciona la selección antes de jugar?
Está controlada por **`SelectorPersonaje.cs`** en el objeto **`CharacterSelectCanvas`**:
1. Al iniciar la escena (`Start()`), muestra `PanelSeleccion`, desbloquea el cursor y pausa el juego (`Time.timeScale = 0f`).
2. Al presionar **Nicolas** (`SeleccionarNicolas()`) o **Diego** (`SeleccionarDiego()`):
   - Activa el personaje elegido y desactiva el otro.
   - Redirige la cámara llamando a `CamaraTerceraPersona.EstablecerObjetivo(elegido.transform)`.
   - Conecta la barra de vida llamando a `PlayerHealthHUD.EstablecerJugador(vida)`.
   - Oculta el panel y reanuda el juego (`Time.timeScale = 1f`).

---

## 3. Dónde se Configuran Vida, Velocidad, Salto y Ataque

### A. Jugador (`np` y `diego`)
Seleccionando `np` o `diego` en la Jerarquía, en el **Inspector**:

| Característica | Componente / Script | Variable en Inspector | Valor por defecto | Efecto al modificarlo |
| :--- | :--- | :--- | :--- | :--- |
| **Vida máxima** | `ComponenteVida` | `maxHealth` | `100` | Más alto = resiste más golpes. |
| **Velocidad** | `ControladorJugador` | `moveSpeed` | `4.5` | Velocidad de desplazamiento (m/s). |
| **Velocidad de giro** | `ControladorJugador` | `rotationSpeed` | `12` | Qué tan rápido gira hacia la dirección WASD. |
| **Salto** | `ControladorJugador` | `jumpHeight` | `1.5` | Altura máxima del salto (tecla Espacio). |
| **Gravedad** | `ControladorJugador` | `gravity` | `-20` | Más negativo = cae más rápido. |
| **Orientación modelo** | `ControladorJugador` | `modelYawOffset` | `180` | Corrección en grados (eje Y) del frente del modelo. |
| **Daño de ataque** | `ControladorJugador` | `attackDamage` | `10` | Daño por golpe (clic izquierdo). |
| **Alcance de ataque** | `ControladorJugador` | `attackRange` | `2.4` | Radio de la esfera de golpe (`Physics.OverlapSphere`). |
| **Cadencia de ataque** | `ControladorJugador` | `attackCooldown` | `0.35` | Segundos mínimos entre ataques. |
| **Punto de reaparición** | `ControladorJugador` | `respawnPosition` | `(0, 0.758, 0)` | Coordenadas donde reaparece al morir. |

> **Nota:** Si quieres que Nicolas y Diego tengan estadísticas distintas (por ejemplo, Diego más rápido o con más vida), basta con cambiar estos valores en el Inspector de `np` o `diego` por separado.

### B. Enemigos (Lobos y Gatos)
Los enemigos usan **`ComponenteVida`** y **`ControladorEnemigo`** (`moveSpeed`, `rotationSpeed`, `detectRange = 30`, `attackRange = 1.9`, `attackDamage = 10`, `attackCooldown = 1.2`).

> **Importante para la defensa:** Aunque el prefab del enemigo tiene valores por defecto en `ControladorEnemigo`, cuando el juego corre por niveles, **`GestorNiveles.cs` sobreescribe** la velocidad, daño, alcance y vida de cada enemigo mediante `ConfigurarEstadisticas(...)` y `EstablecerVidaMaxima(...)`. Por lo tanto, para cambiar estadísticas de enemigos en los niveles, se edita **`LevelManager` (`GestorNiveles`)**.

---

## 4. Sistema de Niveles (`GestorNiveles.cs`)

El objeto **`LevelManager`** en la escena contiene el script `GestorNiveles.cs`, que controla **6 niveles consecutivos**.

### ¿Cómo funciona internamente?
1. En `Start()` busca al jugador (`ResolverJugador()`), guarda su posición inicial y llama a `IniciarNivel(1)`.
2. `IniciarNivel(numeroNivel)` instancia los enemigos de ese nivel alrededor del jugador evitando obstáculos (`BuscarPosicionAparicionValida`) y se suscribe al evento `AlSerDerrotado` de cada enemigo.
3. Cada vez que un enemigo muere, `ManejarEnemigoDerrotado` lo elimina de `_enemigosActivos` y actualiza el texto del HUD (`Nivel X / 6 | Enemigos: Y`).
4. Cuando `_enemigosActivos.Count == 0`:
   - Si `_nivelActual < 6`: espera `nextLevelDelay` (`1.25` segundos) con la corrutina `AvanzarSiguienteNivelRutina` y lanza el siguiente nivel.
   - Si `_nivelActual == 6`: llama a `MostrarInterfazVictoria()`, muestra `victoryPanel` y habilita el botón `restartButton` (`ReiniciarJuego()`).

### Composición actual de los 6 niveles

| Nivel | Enemigos | Características especiales |
| :---: | :--- | :--- |
| **1** | 1 Lobo normal | Velocidad `4.0`, Daño `10`, Vida `100` |
| **2** | 2 Lobos normales | Estadísticas base de lobo |
| **3** | 2 Lobos normales + 1 Gato normal | El gato normal tiene **doble velocidad** (`wolfBaseSpeed * 2`) y **mitad de daño** (`wolfBaseDamage * 0.5`) |
| **4** | 3 Lobos normales + 2 Gatos normales | Combinación de oleada media |
| **5** | 1 **Lobo Jefe** (`WolfBoss_L5`) | Escala `1.35x`, Velocidad `2.6` (más lento), Daño `18`, Alcance `2.3`, Vida `180` |
| **6** | 4 Gatos normales + 1 **Gato Jefe** (`CatBoss_L6`) | Gato Jefe con escala `2.0x` (tamaño lobo), Velocidad `8.0`, Daño `10`, Vida `150` |

### ¿Cómo editar cada nivel?

#### Opción 1: Desde el Inspector de `LevelManager` (sin tocar código)
Selecciona **`LevelManager`** en la Jerarquía y ajusta:
- **Estadísticas Base del Lobo:** `wolfBaseSpeed`, `wolfBaseDamage`, `wolfBaseRange`, `wolfBaseHealth` (afectan a lobos y proporcionalmente a los gatos normales).
- **Lobo Jefe (Nivel 5):** `bossWolfScaleMultiplier`, `bossWolfSpeed`, `bossWolfDamage`, `bossWolfRange`, `bossWolfHealth`.
- **Gato Jefe (Nivel 6):** `bossCatScaleMultiplier`, `bossCatHealth`.
- **Configuración de Aparición:** `mapHalfExtent`, `minDistanceFromPlayer`, `maxDistanceFromPlayer`, `nextLevelDelay`.

#### Opción 2: Desde código (`Assets/Scripts/GestorNiveles.cs`)
- Para cambiar qué enemigos aparecen en un nivel, edita el `switch (numeroNivel)` dentro de `IniciarNivel(int numeroNivel)` (líneas 155–211).
  - Por ejemplo, para poner 4 lobos en el Nivel 2, cambia `for (int i = 1; i <= 2; i++)` por `for (int i = 1; i <= 4; i++)`.
- Para agregar un **Nivel 7**:
  1. Cambia `private const int TotalNiveles = 6;` a `7`.
  2. Agrega un `case 7:` dentro de `IniciarNivel(...)` llamando a `GenerarLobo(...)` y/o `GenerarGato(...)`.

---

## 5. Dónde se Configura el Tamaño de los Personajes

### A. Jugadores (`np` y `diego`)
1. **Tamaño visual:** Selecciona `np` o `diego` en la Jerarquía → **`Transform` → `Scale` (X, Y, Z)**.
2. **Colisión física:** En el mismo objeto, ajusta el componente **`CharacterController`** (`Height`, `Radius` y `Center`) para que la cápsula de colisión coincida con el nuevo tamaño y el personaje no flote ni se hunda en el suelo.

### B. Enemigos (Lobos y Gatos)
1. **Tamaño base del prefab:** Abre el prefab asignado en `wolfPrefab` o `catPrefab` y edita su `Transform → Scale` y su `CharacterController`.
2. **Multiplicador de tamaño por nivel (Jefes):**
   - En el Inspector de `LevelManager` → `GestorNiveles`:
     - `bossWolfScaleMultiplier` (`1.35` = 35% más grande en Nivel 5).
     - `bossCatScaleMultiplier` (`2.0` = doble de tamaño en Nivel 6).
   - En código (`GestorNiveles.cs`), `GenerarEnemigo(...)` aplica:
     ```csharp
     instancia.transform.localScale *= multiplicadorEscala;
     ```

---

## 6. Cámara y HUD

- **Cámara (`Main Camera` → `CamaraTerceraPersona.cs`):**
  - `target`: Transform del personaje seguido (se actualiza automáticamente al elegir Nicolas o Diego).
  - `distance` (`4.0`), `minDistance` (`2.0`), `maxDistance` (`10.0`): zoom con la rueda del ratón.
  - `sensitivity` (`0.2`): velocidad de órbita con clic derecho.
  - `targetOffset` (`0, 0.6, 0`): altura del punto al que apunta la cámara.
  - `followSmoothTime` (`0.08`): suavizado del seguimiento.
- **HUD del Jugador (`PlayerHUDCanvas` → `PlayerHealthHUD.cs`):**
  - Se suscribe al evento `ComponenteVida.AlCambiarVida` para actualizar la barra (`fillImage.fillAmount`) y el texto (`Jugador: XX%`).
- **Barra de Vida de Enemigos (`WorldHealthBar.cs`):**
  - Canvas en espacio del mundo sobre cada enemigo que rota en `LateUpdate()` para mirar siempre a `Camera.main` (efecto *billboard*).

---

## 7. Respuestas Rápidas para Preguntas de Defensa

- **¿Por qué se usa programación orientada a eventos (`event Action`) en `ComponenteVida` y `ControladorEnemigo`?**
  Para desacoplar sistemas: `ComponenteVida` no necesita conocer el HUD ni el `GestorNiveles`; solo dispara `AlCambiarVida` y `AlMorir`, y quienes estén suscritos reaccionan automáticamente.
- **¿Cómo detecta el jugador a los enemigos al atacar?**
  Usa `Physics.OverlapSphere(transform.position, attackRange)` en `ControladorJugador.EjecutarGolpeCuerpoACuerpo`, buscando el primer objeto distinto al jugador que tenga `ComponenteVida` y esté vivo.
- **¿Cómo funciona la animación compartida entre Nicolas y Diego?**
  `diego.fbx` conserva la misma jerarquía de huesos (`Esqueleto`) que `np.fbx`, por lo que ambos usan el mismo `GatoAnimator.controller` sin necesidad de duplicar animaciones.
- **¿Cómo se evita que los enemigos aparezcan dentro de árboles o encima del jugador?**
  `GestorNiveles.BuscarPosicionAparicionValida` y `ControladorEnemigo.BuscarPosicionReaparicionAleatoria` prueban posiciones aleatorias verificando distancia mínima al jugador (`minDistanceFromPlayer`) y ausencia de colisiones con `Physics.OverlapSphere` (ignorando `Ground`).
