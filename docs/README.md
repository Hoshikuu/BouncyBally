# Documentación Técnica de BouncyBally (Archivo Pre-Refactorización)

> **Nota para evaluación / entrega:** Este directorio `docs/` conserva la documentación forense previa a la refactorización del código (`61` scripts / `107` skills). El documento oficial actualizado para entregar al profesor está en [`DOCUMENTACION_ENTREGA.md`](../DOCUMENTACION_ENTREGA.md) y su resumen para defensa oral en [`GUIA_PRESENTACION.md`](../GUIA_PRESENTACION.md).

> **Dos versiones históricas disponibles en este archivo:**
> - **Versión Exhaustiva (documentos en esta carpeta `docs/`):** Análisis forense de arquitectura, dependencias, catálogo completo de los 61 scripts C# (campos, callbacks y todos los métodos), flujos end-to-end, deuda técnica y guía de mantenimiento.
> - **Versión Ejecutiva + Técnica ([`ejecutivo-tecnico/README.md`](ejecutivo-tecnico/README.md)):** Síntesis estratégica, decisiones de arquitectura, análisis de dependencias y portabilidad, mapa técnico de módulos y backlog priorizado de riesgos para toma de decisiones y *onboarding* rápido.

---

## 1. Ficha Técnica Verificada del Proyecto

| Aspecto | Valor verificado en el repositorio | Evidencia |
|---|---|---|
| **Nombre / Compañía** | `BouncyBally` / `HSK` | `ProjectSettings/ProjectSettings.asset` |
| **Versión de Unity** | `6000.3.24f1 (4e7b9b5b6244)` | `ProjectSettings/ProjectVersion.txt` |
| **Render Pipeline** | Universal Render Pipeline (URP) 2D (`com.unity.render-pipelines.universal` `17.3.0`) | `Packages/manifest.json`, `Assets/Settings/UniversalRP.asset`, `Assets/Settings/Renderer2D.asset` |
| **Plataforma objetivo y resolución** | PC (`1920x1080`, `defaultIsNativeResolution: 1`, `ScreenSpaceOverlay` `1600x900`) | `ProjectSettings/ProjectSettings.asset`, `Assets/Scenes/Mayne.unity` |
| **Sistema de Input** | New Input System (`activeInputHandler: 1`, `com.unity.inputsystem` `1.20.0`) | `ProjectSettings/ProjectSettings.asset`, `Packages/manifest.json` |
| **Escenas en Build** | 1 escena activa: `Assets/Scenes/Mayne.unity` | `ProjectSettings/EditorBuildSettings.asset` |
| **Tags y Layers** | Tags vacíos (`[]`), 6 Layers por defecto (`Default`, `TransparentFX`, `Ignore Raycast`, `Water`, `UI`), 1 Sorting Layer (`Default`) | `ProjectSettings/TagManager.asset` |
| **Física 2D** | Gravedad `(0, -9.81)` configurada pero **sin `Rigidbody2D` en bolas ni pines** (movimiento 100% cinemático por corrutinas; `CircleCollider2D` en `Pin.prefab` solo como `isTrigger` para `Physics2DRaycaster`) | `ProjectSettings/Physics2DSettings.asset`, `Assets/Prefab/*.prefab`, `Assets/Scenes/Mayne.unity` |
| **Ensamblados y Namespaces** | 0 archivos `.asmdef` (ensamblados por defecto `Assembly-CSharp` y `Assembly-CSharp-Editor`). Ninguno de los 61 scripts declara `namespace` (todos residen en el espacio global) | Búsqueda en `Assets/` |
| **Código propio** | **61 scripts `.cs`** (56 en `Assets/Scripts/`, 5 en `Assets/Editor/`) — **13.951 líneas** | Conteo de líneas en `Assets/` |
| **Contenido (`ScriptableObject` y Prefabs)** | 12 `BallDefinition`, 11 `BallBehaviour`, 107 `SkillDefinition`, 16 `PinModifierDefinition`, 3 `BatchEffectDefinition`, 37 `ChallengeDefinition`, 6 `GachaDefinition`, 32 `RewardDefinition`, 1 `BouncyBallySettings`, 1 `GaltonColors`, 13 prefabs (`Ball.prefab`, 11 bolas extra, `Pin.prefab`) | Inventario en `Assets/` |

> **Nota de inventario:** El archivo auxiliar [`Documentation/SkillTree_Skills.txt`](../Documentation/SkillTree_Skills.txt) indica 106 skills en su cabecera, pero la exploración actual del repositorio verifica **107** assets `SkillDefinition` en `Assets/Skills/`, 107 referencias en `Assets/Resources/BouncyBallySettings.asset` y 107 `SkillNodeUI` en `Assets/Scenes/Mayne.unity`.

---

## 2. Qué Hace el Proyecto y Funcionalidades Principales

**BouncyBally** es un juego incremental (*idle/clicker*) basado en un tablero de Galton 2D con economía exponencial, árbol de habilidades, personalización física de pines, cápsulas Gacha y sistema de Ascensión (Prestigio):

1. **Lanzamiento de tandas (*Batches*):**
   - Hasta **4 tandas manuales** configurables (`Batch 1..4`, accesibles mediante botones o teclas `1..4`) y **1 tanda automática** (`Auto Batch`, índice `4`) dedicada a `Basic Ball`.
   - Soporte de **tandas divididas (*Split Batch*)** que intercalan dos tipos de bola (`A` y `B`) en la misma tanda sumando cantidades y cooldowns.
   - Sustitución aleatoria de bolas sorpresa (`RandomOnly`: `Constructor Ball`, `Gambler Ball`, `Golden Ball`) ponderada por suerte (`Luck`).
2. **Tablero de Galton cinemático y pines modificables:**
   - Tablero triangular expansible de `3` a `8` filas (`GaltonBoard.MaxRows = 8`), adaptado dinámicamente al tamaño ortográfico de la cámara y con multiplicadores simétricos en los slots inferiores (duplicables mediante upgrades de slots).
   - Recorrido de bolas mediante interpolación parabólica (Bézier cuadrático en `BallController`) sin depender del motor Box2D.
   - Pines individuales mejorables en nivel (incrementando el bono aditivo de multiplicador), ajustables en sesgo direccional (`30%..70%` izquierda/derecha vía `PinTuning`) y equipables con **16 módulos modificadores** (`Amplifier`, `Lucky`, `Echo`, `Streak`, `Zigzag`, `Chain`, `Midas`, `Prism`, `Tesla`, `Turbo`, `Magnet`, `Nova`, `Gravity`, `Mirror`, `Vortex`, `Jackpot`).
3. **12 tipos de bola con comportamientos polimórficos:**
   - `Basic Ball` estándar + 11 bolas especiales con estrategias `BallBehaviour`: `Basket`, `Beach`, `Chemical` (buff reactivo a otra bola activa cada 3 contactos), `Constructor` (otorga `BallPlans`), `Gambler` (dispara ruleta `GamblingPanel` de `0x/1x/5x/10x`), `Ghost` (rápida, pequeña, sin bloqueo de re-duplicación en `BallSpawner`), `Golden` (`x10` recompensa base), `Marble` (velocidad aleatoria y `x2` al primero en llegar), `Steel` (pesada con vibración y `x3`), `Sticky` (`30%` de realizar 3 contactos por pin) y `Trick` (fuerza el primer rebote hacia la derecha).
4. **Efectos de tanda (*Batch Effects*):**
   - `Dupliball` (clonación probabilística con herencia parcial y opacidad reducida), `Bouncy Rage` (rebotes repetidos por pin durante 6s con probabilidad de activación incrementada por *pity timer*) y `Overclock` (aceleración de caída, recarga más rápida y auto-relanzamiento durante 7s).
5. **Árbol de Habilidades, Metas, Gacha y Prestigio:**
   - **107 nodos de habilidad** navegables en un grafo interactivo de `8400x4400` con pan, inercia, zoom anclado al cursor y LOD semántico.
   - **37 Metas (`ChallengeDefinition`)** que otorgan *Cores/Tickets* (`ProgressionSystem`) para abrir **6 Cápsulas Gacha (`GachaDefinition`)** con **32 recompensas únicas** sin reemplazo (`RewardCollection`).
   - **Prestigio (Ascensión):** Disponible desde `$2,500` ganados en la *run* (`GameManager.CanPrestige`), otorgando *Prestige Shards*, *Bonus Cores*, rango acumulativo (`NOVICE` a `SINGULARITY`), multiplicadores globales, hitos por número de ascensiones y 4 mejoras permanentes de Prestigio.
6. **Audio, VFX y Persistencia:**
   - Síntesis procedural de SFX en tiempo real (`SoundManager`) y reproductor de música desde carpeta local (`MusicFolderPlayer` en `Music/`).
   - Efectos visuales URP 2D con presupuestos de partículas, luces `Light2D` limitadas, cámara shake en render hooks y modo `ReducedMotion`.
   - Guardado automático y manual en JSON (`Application.persistentDataPath/bouncybally_save.json`) con respaldo por `.tmp`.

---

## 3. Flujo General del Juego, Estados y Escenas en Build

### Escenas configuradas en Build (`ProjectSettings/EditorBuildSettings.asset`)
| Orden | Escena | Estado en Build | Notas |
|---:|---|---|---|
| `0` | `Assets/Scenes/Mayne.unity` (`guid: 8c9cfa26abfee488c85f1582747f6a02`) | `enabled: 1` | Única escena del proyecto y única escena en build |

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

*(Se excluyen `Library/`, `Temp/`, `Obj/`, `Logs/`, `UserSettings/`, archivos `.meta` y el código interno de `Assets/TextMesh Pro/`.)*

```text
BouncyBally/
├── Assets/
│   ├── Art/UI/                 # Sprites base de UI (ArcadeCard.png, ArcadeDisc.png, ArcadeGlow.png)
│   ├── Balls/                  # Basic Ball.asset y subcarpeta Behaviors/ (11 BallBehaviour SO)
│   ├── Editor/                 # 5 scripts de tooling: inspector, borrado seguro, editor window, scene builder y templates
│   ├── Effects/                # 3 BatchEffectDefinition SO (Bouncy Rage, Dupliball, Overclock)
│   ├── Gacha/                  # 6 GachaDefinition SO (Starter, Tinker, Charged, GravityVault, JackpotReliquary, QuantumCrate)
│   ├── Goals/                  # 37 ChallengeDefinition SO (Goal_01..Goal_37)
│   ├── Modifiers/              # 16 PinModifierDefinition SO equipables en pines
│   ├── Prefab/                 # Ball.prefab, 11 prefabs de bolas extra (mismos componentes base) y Pin.prefab
│   ├── Resources/              # BouncyBallySettings.asset + ExtraBalls/ (11 BallDefinition cargados vía Resources.LoadAll)
│   ├── Rewards/                # 32 RewardDefinition SO sorteados por las cápsulas Gacha
│   ├── Scenes/                 # Mayne.unity (única escena del juego)
│   ├── Scripts/
│   │   ├── Audio/              # MusicFolderPlayer.cs, SoundManager.cs (2 scripts)
│   │   ├── Balls/              # Core de bolas (6), Behaviors/ (11) y Types/BallPlans.cs (1) — 18 scripts total
│   │   ├── Board/              # GaltonBoard, Pin, PinModuleInventory, PinTuning, SlotView (5 scripts)
│   │   ├── Economy/            # GaltonNumbers, GameManager, SaveSystem (3 scripts)
│   │   ├── Progression/        # Settings, definiciones de metas/gacha/efectos/recompensas/mods y lógica (8 scripts)
│   │   ├── Skills/             # SkillAction, SkillDefinition, SkillTreeController (3 scripts)
│   │   ├── UI/                 # HUD, tarjetas, workshop, árbol, ruleta, gráficas, theme, opciones (14 scripts)
│   │   └── Visuals/            # BallVisualEffects, GaltonColors, GaltonEffects (3 scripts)
│   ├── Settings/               # UniversalRP.asset, Renderer2D.asset, DefaultVolumeProfile.asset, InputSystem_Actions.inputactions
│   ├── Skills/                 # 107 SkillDefinition SO organizados en 13 subcarpetas temáticas
│   ├── TextMesh Pro/           # Fuentes SDF (LiberationSans, Roboto-Bold), shaders y assets base de TMP
│   └── GaltonColors.asset      # Paleta global de gradientes para pines, bolas, trails y slots
├── DataExports/                # Exportaciones .xlsx de Skills y Goals (BouncyBally_Skills.xlsx, BouncyBally_Goals.xlsx)
├── Documentation/              # Referencia previa autogenerada (SkillTree_Skills.txt)
├── Music/                      # Pistas locales (.mp3) leídas por MusicFolderPlayer en el Editor
└── Tools/                      # Script Python (excel_sync.py) para sincronización bidireccional .asset <-> .xlsx
```

---

## 5. Índice de Documentación

### A. Versión Exhaustiva (`docs/`)
1. **[`01-arquitectura-y-metodos.md`](01-arquitectura-y-metodos.md)** — Patrones de diseño con rutas exactas, decisiones técnicas por subsistema (física cinemática, input, uGUI, URP 2D, audio procedural, JSON save), acoplamiento entre módulos y diagramas de arquitectura.
2. **[`02-librerias-y-dependencias.md`](02-librerias-y-dependencias.md)** — Análisis de compilación, tabla completa de `Packages/manifest.json`, matriz cruzada de los 25 `using` detectados, recursos dinámicos (`Resources.Load`) y herramientas externas.
3. **[`03-referencia-codigo.md`](03-referencia-codigo.md)** — Documentación exhaustiva de los **61 scripts propios** organizados en 11 módulos: herencia, atributos, configuración, callbacks de Unity, catálogo completo de métodos con firmas exactas y fragmentos críticos comentados.
4. **[`04-flujos-funcionamiento.md`](04-flujos-funcionamiento.md)** — Explicación paso a paso y diagramas Mermaid de los 6 flujos críticos de extremo a extremo (arranque/carga, bucle principal, mecánicas especiales/efectos, habilidades y expansión diferida, Pin Workshop/Gacha, Prestigio y guardado).
5. **[`05-problemas-soluciones-y-mantenimiento.md`](05-problemas-soluciones-y-mantenimiento.md)** — Historial de errores reales en Git, patrones defensivos, catálogo priorizado de bugs/deuda técnica verificada, guía paso a paso para extender el proyecto e inventario de elementos `[Configurado en Inspector / Pendiente de verificar]`.

### B. Versión Ejecutiva + Técnica (`docs/ejecutivo-tecnico/`)
1. **[`ejecutivo-tecnico/README.md`](ejecutivo-tecnico/README.md)** — Resumen ejecutivo, KPIs de código/contenido, madurez técnica y mapa de riesgos principales.
2. **[`ejecutivo-tecnico/01-arquitectura-y-metodos.md`](ejecutivo-tecnico/01-arquitectura-y-metodos.md)** — Resumen de decisiones arquitectónicas, trade-offs y diagrama de alto nivel.
3. **[`ejecutivo-tecnico/02-librerias-y-dependencias.md`](ejecutivo-tecnico/02-librerias-y-dependencias.md)** — Stack real frente a paquetes de plantilla sin uso y matriz de portabilidad.
4. **[`ejecutivo-tecnico/03-referencia-codigo.md`](ejecutivo-tecnico/03-referencia-codigo.md)** — Inventario estructurado de los 11 módulos y los 61 scripts en formato tabla ejecutiva.
5. **[`ejecutivo-tecnico/04-flujos-funcionamiento.md`](ejecutivo-tecnico/04-flujos-funcionamiento.md)** — Los 4 flujos troncales de negocio y gameplay sintetizados con diagramas Mermaid.
6. **[`ejecutivo-tecnico/05-problemas-soluciones-y-mantenimiento.md`](ejecutivo-tecnico/05-problemas-soluciones-y-mantenimiento.md)** — Backlog priorizado (P0/P1/P2), hitos de desarrollo y *playbook* rápido de mantenimiento.
