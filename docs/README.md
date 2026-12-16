# Documentación de BouncyBally

> **Dos rutas de lectura disponibles en `docs/`:**
> - **Para jugadores y presentación funcional:** [`00-tutorial-y-caracteristicas.md`](00-tutorial-y-caracteristicas.md) — Objetivo del juego paso a paso en formato tutorial, controles y catálogo completo de mecánicas.
> - **Versión Exhaustiva (documentos `01..05` en `docs/`):** Arquitectura, dependencias, catálogo completo de los **45 scripts C#** (`5.088` líneas), flujos end-to-end, deuda técnica verificada y guía de mantenimiento.
> - **Versión Ejecutiva + Técnica ([`ejecutivo-tecnico/README.md`](ejecutivo-tecnico/README.md)):** Síntesis estratégica, decisiones de arquitectura, dependencias y portabilidad, mapa de módulos y backlog priorizado.

---

## 1. Ficha Técnica Verificada del Proyecto

| Aspecto | Valor verificado en el repositorio | Evidencia |
|---|---|---|
| **Nombre / Compañía** | `BouncyBally` / `HSK` | `ProjectSettings/ProjectSettings.asset` |
| **Versión de Unity** | `6000.3.24f1 (4e7b9b5b6244)` | `ProjectSettings/ProjectVersion.txt` |
| **Render Pipeline** | Universal Render Pipeline (URP) 2D (`com.unity.render-pipelines.universal` `17.3.0`) | `Packages/manifest.json`, `Assets/Settings/UniversalRP.asset`, `Assets/Settings/Renderer2D.asset` |
| **Plataforma objetivo y resolución** | PC (`1920x1080`, `defaultIsNativeResolution: 1`, `ScreenSpaceOverlay` `1600x900`) | `ProjectSettings/ProjectSettings.asset`, `Assets/Scenes/Mayne.unity` |
| **Sistema de Input** | New Input System (`activeInputHandler: 1`, `com.unity.inputsystem` `1.20.0`) | `ProjectSettings/ProjectSettings.asset`, `Packages/manifest.json` |
| **Escena en Build** | `Assets/Scenes/Mayne.unity` *(nota: en `EditorBuildSettings.asset` figura actualmente con `enabled: 0`)* | `ProjectSettings/EditorBuildSettings.asset` |
| **Tags y Layers** | Tags vacíos (`[]`), 6 Layers por defecto (`Default`, `TransparentFX`, `Ignore Raycast`, `Water`, `UI`), 1 Sorting Layer (`Default`) | `ProjectSettings/TagManager.asset` |
| **Física 2D** | Gravedad `(0, -9.81)` configurada pero **sin `Rigidbody2D` en bolas ni pines** (movimiento 100% cinemático por corrutinas; `CircleCollider2D` en `Pin.prefab` solo como `isTrigger` para `Physics2DRaycaster`) | `ProjectSettings/Physics2DSettings.asset`, `Assets/Prefab/*.prefab`, `Assets/Scenes/Mayne.unity` |
| **Ensamblados y Namespaces** | 0 archivos `.asmdef` (ensamblados por defecto `Assembly-CSharp` y `Assembly-CSharp-Editor`). Ninguno de los 45 scripts declara `namespace` (espacio global) | Búsqueda en `Assets/` |
| **Código propio** | **45 scripts `.cs`** (`43` en `Assets/Scripts/`, `2` en `Assets/Editor/`) — **5.088 líneas** | Conteo de líneas en `Assets/` |
| **Contenido (`ScriptableObject` y Prefabs)** | `12` `BallDefinition`, `11` `BallBehaviour`, `109` `SkillDefinition`, `16` `PinModifierDefinition`, `3` `BatchEffectDefinition`, `37` `ChallengeDefinition`, `6` `GachaDefinition`, `32` `RewardDefinition`, `1` `BouncyBallySettings`, `1` `GaltonColors`, `13` prefabs de juego (`Ball.prefab`, `11` bolas extra, `Pin.prefab`) + `3` prefabs UI (`UIListRow`) | Inventario en `Assets/` |

---

## 2. Qué Hace el Proyecto y Funcionalidades Principales

**BouncyBally** es un juego incremental (*idle/clicker*) basado en un tablero de Galton 2D con economía exponencial, árbol de habilidades, personalización física de pines, cápsulas Gacha y sistema de Ascensión (Prestigio) con progreso y escalado de costes:

1. **Lanzamiento de tandas (*Batches*):**
   - Hasta **4 tandas manuales** configurables (`Batch 1..4`, mediante botones o teclas `1..4`) y **1 tanda automática** (`Auto Batch`, índice `4`) dedicada a `Basic Ball`.
   - Soporte de **tandas divididas (*Split Batch*)** que intercalan dos tipos de bola (`A` y `B`) sumando cantidades y cooldowns.
   - Sustitución aleatoria por bolas sorpresa (`RandomOnly`: `Constructor Ball`, `Gambler Ball`, `Golden Ball`) ponderada por suerte (`Luck`), con opción de desactivar `Gambler Ball` en configuración de tandas.
2. **Tablero de Galton cinemático y pines modificables:**
   - Tablero triangular expansible de `3` a `8` filas (`GaltonBoard.MaxRows = 8`, inicial `startingRows = 3` en `BouncyBallySettings.asset`), adaptado dinámicamente al tamaño ortográfico de la cámara y con multiplicadores simétricos en los slots inferiores (duplicables con `Double Slots I/II`).
   - Recorrido de bolas por interpolación parabólica (Bézier cuadrático en `BallController`) sin depender del motor Box2D.
   - Pines individuales mejorables en nivel (`+0.1` bono/nivel; atajos `Doble Clic`, `Shift+Clic` fila, `Ctrl+Clic` máximo), ajustables en sesgo direccional (`30%..70%` izquierda/derecha vía `PinTuning`) y equipables con **16 módulos modificadores** (`Amplifier`, `Lucky`, `Echo`, `Streak`, `Zigzag`, `Chain`, `Midas`, `Prism`, `Tesla`, `Turbo`, `Magnet`, `Nova`, `Gravity`, `Mirror`, `Vortex`, `Jackpot`).
3. **12 tipos de bola con estrategia unificada (`BallBehaviour` + `BallSpecialKind`):**
   - `Basic Ball` estándar + 11 bolas especiales gobernadas por el enum `BallSpecialKind`: `Basket`, `Beach`, `Chemical` (buff reactivo a otra bola activa cada 3 contactos), `Constructor` (otorga `BallPlans`), `Gambler` (abre ruleta manual `GamblingPanel` de `0x/1x/5x/10x`), `Ghost` (rápida, pequeña, re-duplicable en cadena en `BallSpawner`), `Golden` (`x10` recompensa base), `Marble` (velocidad aleatoria y `x2` al primero en aterrizar), `Steel` (pesada con vibración y `x3`), `Sticky` (probabilidad escalada por suerte de dar 3 contactos por pin) y `Trick` (fuerza el primer rebote a la derecha).
4. **Efectos de tanda (*Batch Effects*):**
   - `Dupliball` (clonación probabilística con herencia parcial y opacidad reducida), `Bouncy Rage` (rebotes repetidos por pin durante `4.5s` con probabilidad aumentada por *pity timer*) y `Overclock` (aceleración de caída, recarga más rápida y auto-relanzamiento durante `7s`).
5. **Árbol de Habilidades, Metas, Gacha y Prestigio:**
   - **109 nodos de habilidad** navegables en un grafo interactivo (`10000x5000` en `BouncyBallySettings.asset`) con pan, inercia y zoom anclado al cursor.
   - **37 Metas (`ChallengeDefinition`)** que otorgan *Cores/Tickets* (`ProgressionSystem`) para abrir **6 Cápsulas Gacha (`GachaDefinition`)** con **32 recompensas únicas** sin reemplazo (`RewardCollection`).
   - **Prestigio (Ascensión):** Exige cumplir **4 requisitos simultáneos** (`RunEarned >= PrestigeRunThreshold` desde `$50,000`, `RunSkillLevelsPurchased >= 35..220`, `UnlockedBallCount >= 3..10` y `CurrentBoardRows >= 5..7`). Otorga *Prestige Shards*, *Bonus Cores*, rango acumulativo (`NOVICE` a `SINGULARITY`), multiplicador global (`+15%` por shard + `+20%` por ascensión + `x1.5` desde la 5.ª), escalado coherente de costes (`PrestigeMultiplier^0.90`), hitos por número de ascensiones y 4 mejoras permanentes de Prestigio. Reinicia cash, skills, pines, inventario, metas y gachas para la nueva *run*.
6. **Audio, VFX y Persistencia:**
   - Síntesis procedural de SFX a `44.1 kHz` en tiempo real (`SoundManager`) y reproductor de música desde carpeta local (`MusicFolderPlayer` en `Music/`).
   - Efectos visuales URP 2D con presupuestos de partículas (`900` máx., `280`/frame), luces `Light2D` limitadas (`24` en bolas, `10` flashes), camera shake en hooks de render y modo `ReducedMotion`.
   - Guardado automático (`30s` / debounce `3s` / pausa / salida) y manual en JSON (`Application.persistentDataPath/bouncybally_save.json`) con respaldo por `.tmp`.

---

## 3. Flujo General del Juego, Estados y Escena

### Escena configurada (`ProjectSettings/EditorBuildSettings.asset`)
| Orden | Escena | Estado en BuildSettings | Notas |
|---:|---|---|---|
| `0` | `Assets/Scenes/Mayne.unity` (`guid: 8c9cfa26abfee488c85f1582747f6a02`) | `enabled: 0` | Única escena del proyecto *(activar antes de compilar Build)* |

### Estados globales de ejecución (`Time.timeScale`)
Controlados centralmente por [`GamePresentation`](03-referencia-codigo.md#gamepresentationcs):

```mermaid
flowchart LR
    Boot["Boot (Awake/Start + TryLoad)"] --> Menu["Main Menu (timeScale = 0)"]
    Menu -->|Play / Continue / Resume| Active["Gameplay Activo (timeScale = 1)"]
    Active -->|Click HUD / Atajo 1..4 / Auto| Drop["Lanzamiento y Caida de Bolas (timeScale = 1)"]
    Drop -->|Pago y Registro| Active
    Active -->|Click Derecho / Boton| NonPause["Paneles No Pausantes: Skill Tree / Workshop / Batch Config (timeScale = 1)"]
    NonPause -->|Cerrar| Active
    Active -->|Escape / Settings| Pause["Paneles Pausantes: Settings / Options / Goals / Gacha / Landings / Prestige (timeScale = 0)"]
    Menu -->|Settings| Pause
    Pause -->|Back / Close| Active
    Pause -->|Main Menu| Menu
    Active -->|Gambler Ball aterriza| Roulette["GamblingPanel Activo (Time.unscaledDeltaTime, timeScale = 1)"]
    Roulette -->|Click Rueda + Resolucion| Active
```

---

## 4. Árbol Explicado de `Assets/` (y Herramientas en Raíz)

*(Se excluyen `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, archivos `.meta` y el contenido interno de `Assets/TextMesh Pro/`.)*

```text
BouncyBally/
├── Assets/
│   ├── Art/UI/                 # Sprites base de UI (ArcadeCard.png, ArcadeDisc.png, ArcadeGlow.png)
│   ├── Balls/                  # Basic Ball.asset y subcarpeta Behaviors/ (11 BallBehaviour SO)
│   ├── Editor/                 # 2 scripts de tooling: GaltonEditorWindow.cs (incluye BallDefinitionInspector) y GaltonSceneBuilder.cs
│   ├── Effects/                # 3 BatchEffectDefinition SO (Bouncy Rage, Dupliball, Overclock)
│   ├── Gacha/                  # 6 GachaDefinition SO (Starter, Tinker, Charged, GravityVault, JackpotReliquary, QuantumCrate)
│   ├── Goals/                  # 37 ChallengeDefinition SO (Goal_01..Goal_37)
│   ├── Modifiers/              # 16 PinModifierDefinition SO equipables en pines
│   ├── Prefab/                 # Ball.prefab, 11 prefabs de bolas extra, Pin.prefab y UI/ (GachaBoxRow, GoalRow, ModuleRow)
│   ├── Resources/              # BouncyBallySettings.asset + ExtraBalls/ (11 BallDefinition cargados vía Resources.LoadAll)
│   ├── Rewards/                # 32 RewardDefinition SO sorteados por las cápsulas Gacha
│   ├── Scenes/                 # Mayne.unity (única escena del juego)
│   ├── Scripts/
│   │   ├── Audio/              # MusicFolderPlayer.cs, SoundManager.cs (2 scripts)
│   │   ├── Balls/              # BallBase, BallBehaviour, BallController, BallDefinition, BallSpawner (5 scripts)
│   │   ├── Board/              # GaltonBoard, Pin, PinModuleInventory, SlotView (4 scripts)
│   │   ├── Economy/            # GameManager (incluye GaltonNumbers), SaveSystem (2 scripts)
│   │   ├── Progression/        # Settings, definiciones de metas/gacha/efectos/recompensas/mods y lógica (8 scripts)
│   │   ├── Skills/             # SkillAction, SkillDefinition, SkillTreeController (3 scripts)
│   │   ├── UI/                 # HUD, tarjetas, workshop, árbol, ruleta, gráficas, theme, opciones, helpers UI (16 scripts)
│   │   └── Visuals/            # BallVisualEffects, GaltonColors, GaltonEffects (3 scripts)
│   ├── Settings/               # UniversalRP.asset, Renderer2D.asset, DefaultVolumeProfile.asset, InputSystem_Actions.inputactions
│   ├── Skills/                 # 109 SkillDefinition SO organizados en 13 subcarpetas temáticas
│   ├── TextMesh Pro/           # Fuentes SDF (LiberationSans, Roboto-Bold), shaders y assets base de TMP
│   └── GaltonColors.asset      # Paleta global de gradientes para pines, bolas, trails y slots
├── Music/                      # Pistas locales (.mp3) leídas por MusicFolderPlayer en el Editor
└── Tools/                      # Script Python (excel_sync.py) para sincronización bidireccional .asset <-> .xlsx
```

---

## 5. Índice de Documentación

### A. Guía de Juego (`docs/`)
0. **[`00-tutorial-y-caracteristicas.md`](00-tutorial-y-caracteristicas.md)** — Tutorial paso a paso del objetivo del juego, controles rápidos y catálogo completo de bolas, efectos, módulos, metas, cápsulas y Ascensión.

### B. Versión Técnica Exhaustiva (`docs/`)
1. **[`01-arquitectura-y-metodos.md`](01-arquitectura-y-metodos.md)** — Patrones de diseño con rutas exactas, decisiones técnicas por subsistema (física cinemática, input, uGUI, URP 2D, audio procedural, JSON save), acoplamiento entre módulos y diagramas.
2. **[`02-librerias-y-dependencias.md`](02-librerias-y-dependencias.md)** — Análisis de compilación, tabla completa de `Packages/manifest.json`, matriz cruzada de los **20 `using`** detectados, recursos dinámicos (`Resources.Load`) y herramientas externas.
3. **[`03-referencia-codigo.md`](03-referencia-codigo.md)** — Documentación exhaustiva de los **45 scripts propios** organizados en **9 módulos**: herencia, atributos, configuración, callbacks de Unity y catálogo de métodos con firmas exactas.
4. **[`04-flujos-funcionamiento.md`](04-flujos-funcionamiento.md)** — Explicación paso a paso y diagramas Mermaid de los 6 flujos críticos de extremo a extremo (arranque/carga, bucle principal, mecánicas especiales/efectos, habilidades y expansión diferida, Pin Workshop/Gacha, Prestigio y guardado).
5. **[`05-problemas-soluciones-y-mantenimiento.md`](05-problemas-soluciones-y-mantenimiento.md)** — Historial de cambios en Git, patrones defensivos, mejoras tras la refactorización, bugs/deuda técnica verificada en el código actual, guía para extender el proyecto e inventario de escena.

### C. Versión Ejecutiva + Técnica (`docs/ejecutivo-tecnico/`)
1. **[`ejecutivo-tecnico/README.md`](ejecutivo-tecnico/README.md)** — Resumen ejecutivo, KPIs de código/contenido, madurez técnica y mapa de riesgos principales.
2. **[`ejecutivo-tecnico/01-arquitectura-y-metodos.md`](ejecutivo-tecnico/01-arquitectura-y-metodos.md)** — Resumen de decisiones arquitectónicas, trade-offs y diagrama de alto nivel.
3. **[`ejecutivo-tecnico/02-librerias-y-dependencias.md`](ejecutivo-tecnico/02-librerias-y-dependencias.md)** — Stack real frente a paquetes de plantilla sin uso y matriz de portabilidad.
4. **[`ejecutivo-tecnico/03-referencia-codigo.md`](ejecutivo-tecnico/03-referencia-codigo.md)** — Inventario estructurado de los 9 módulos y los 45 scripts en formato tabla ejecutiva.
5. **[`ejecutivo-tecnico/04-flujos-funcionamiento.md`](ejecutivo-tecnico/04-flujos-funcionamiento.md)** — Los 4 flujos troncales de negocio y gameplay sintetizados con diagramas Mermaid.
6. **[`ejecutivo-tecnico/05-problemas-soluciones-y-mantenimiento.md`](ejecutivo-tecnico/05-problemas-soluciones-y-mantenimiento.md)** — Backlog priorizado (P0/P1/P2), hitos de desarrollo y *playbook* rápido de mantenimiento.
