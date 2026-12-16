# 03. Mapa Técnico de Módulos y los 61 Scripts

> **Versión:** Ejecutiva + Técnica | [Ver catálogo exhaustivo de métodos y firmas](../03-referencia-codigo.md) | [Volver al Índice](README.md)

Resumen ejecutivo de los **11 módulos** y **todos los 61 scripts C#** del proyecto, clasificados por tipo, tamaño (LOC), rol funcional y principales puntos de riesgo/integración.

---

## 1. Economy (`Assets/Scripts/Economy/` — 3 scripts, 1.367 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Scripts/Economy/GaltonNumbers.cs`](../../Assets/Scripts/Economy/GaltonNumbers.cs) | `static class` | 49 | Sanitizado (`NonNegative`) y formato compacto (`K..Qi`, `E+0`). | Glitch menor de redondeo en fronteras (`999.999` → `"1,000"`). |
| [`Assets/Scripts/Economy/GameManager.cs`](../../Assets/Scripts/Economy/GameManager.cs) | `MonoBehaviour` (`-200`) | 952 | Autoridad de economía, upgrades, Luck, Pulse, Prestigio y resets. | **Riesgo P0:** `TryPrestige()` no re-aplica recompensas permanentes Gacha; `Settings`/`Collection`/`Progression` sin null-checks en `Awake`. |
| [`Assets/Scripts/Economy/SaveSystem.cs`](../../Assets/Scripts/Economy/SaveSystem.cs) | `MonoBehaviour` + DTOs | 366 | Autosave `30s`, debounce `3s`, JSON en `persistentDataPath` y carga en 8 pasos. | Escritura `.tmp` + `Delete`/`Move`; `version = 1` sin migrador; escribe cada `30s` aunque no haya cambios. |

---

## 2. Board (`Assets/Scripts/Board/` — 5 scripts, 1.436 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Scripts/Board/GaltonBoard.cs`](../../Assets/Scripts/Board/GaltonBoard.cs) | `MonoBehaviour` (`-100`) | 424 | Pirámide de pines (`3..8` filas), encuadre de cámara, multiplicadores y expansión diferida. | **Riesgo P0:** `ExportSaveState` no guarda `requestedRows`; `TryUpgradeSmart` emite evento por cada compra en bucle. |
| [`Assets/Scripts/Board/Pin.cs`](../../Assets/Scripts/Board/Pin.cs) | `MonoBehaviour` + `IPointer*` | 449 | Probabilidad/sesgo, nivel, 16 efectos de módulo, animaciones y atajos de ratón. | Llama `GetComponent<Renderer>()` en `RefreshModifierSymbol` durante hover/impacto; acoplado a `Physics2DRaycaster`. |
| [`Assets/Scripts/Board/PinModuleInventory.cs`](../../Assets/Scripts/Board/PinModuleInventory.cs) | `MonoBehaviour` | 168 | Propiedad 1-a-1 de módulos, equipamiento en pines y mejoras con `BallPlans`. | Mezcla igualdad por `id` vs por referencia; `ImportSaveState` emite `Changed` dos veces. |
| [`Assets/Scripts/Board/PinTuning.cs`](../../Assets/Scripts/Board/PinTuning.cs) | `static class` | 21 | Constantes (`30%..70%`) y fórmula de coste `first * exp^(purchases²)`. | Incluye guarda logarítmica defensiva contra `Infinity`/`NaN`. |
| [`Assets/Scripts/Board/SlotView.cs`](../../Assets/Scripts/Board/SlotView.cs) | `MonoBehaviour` | 93 | Render de multiplicador y animación elástica de caída en slots. | Requiere `SpriteRenderer.drawMode` `Sliced`/`Tiled` en escena; sin null-check en `multiplierText`. |

---

## 3. Balls Core, Behaviors y Types (`Assets/Scripts/Balls/` — 18 scripts, 1.661 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Scripts/Balls/BallBase.cs`](../../Assets/Scripts/Balls/BallBase.cs) | `MonoBehaviour` | 213 | Estado por bola, acumulación de bonos, duplicados, `ActiveBalls` y `VisualChanged`. | `ActiveBalls` sin reset en Domain Reload disabled; `Definition` llega tras `OnSetup`. |
| [`Assets/Scripts/Balls/BallBatchState.cs`](../../Assets/Scripts/Balls/BallBatchState.cs) | `sealed class` (C# puro) | 69 | FSM de tanda (`Ready` → `Dropping` → `CoolingDown`). | Topes duros (`count <= 500`, `cd >= 0.25s`) no validados en `BallSpawner.CanLaunch`. |
| [`Assets/Scripts/Balls/BallBehaviour.cs`](../../Assets/Scripts/Balls/BallBehaviour.cs) | `abstract ScriptableObject` | 36 | Contrato Strategy para física, bonos, contactos y VFX por tipo de bola. | Activos compartidos: las subclases nunca deben guardar estado por instancia. |
| [`Assets/Scripts/Balls/BallController.cs`](../../Assets/Scripts/Balls/BallController.cs) | `MonoBehaviour` | 309 | Corrutinas `Traverse`/`MoveTo` (Bézier), modificadores, multi-contacto y pago. | Sin pooling de bolas; corrutina por salto; muta `bounceHeight` en sitio. |
| [`Assets/Scripts/Balls/BallDefinition.cs`](../../Assets/Scripts/Balls/BallDefinition.cs) | `ScriptableObject` | 37 | Configuración Flyweight de cada bola (`BallRule`, prefab, stats base, color). | `[Min]` sobre `double` en Inspector; requiere `Prefab` no nulo. |
| [`Assets/Scripts/Balls/BallSpawner.cs`](../../Assets/Scripts/Balls/BallSpawner.cs) | `MonoBehaviour` | 691 | Orquestador de 4 tandas + Auto Batch, Split, `RandomOnly`, clonación y efectos. | Detección de `Ghost` por subcadena de `Title`; `Overclock`/`Auto` verifican `CanLaunch` cada frame. |
| [`Assets/Scripts/Balls/Types/BallPlans.cs`](../../Assets/Scripts/Balls/Types/BallPlans.cs) | `static class` | 47 | Almacén global de planos de Constructor con `RuntimeInitializeOnLoadMethod`. | Clave `PlayerPrefs` legada (`BouncyBally.ConstructorPlans`) solo se borra en `Reset()`. |
| [`Assets/Scripts/Balls/Behaviors/BasketBallBehaviour.cs`](../../Assets/Scripts/Balls/Behaviors/BasketBallBehaviour.cs) | `BallBehaviour` | 13 | Chispas de vuelo y ráfaga naranja en pin; arco alto vía `.asset`. | Sin riesgos. |
| [`Assets/Scripts/Balls/Behaviors/BeachBallBehaviour.cs`](../../Assets/Scripts/Balls/Behaviors/BeachBallBehaviour.cs) | `BallBehaviour` | 13 | Etiqueta `"FLOAT"`, chispa cian en pin; flotación/tamaño vía `.asset`. | `HasCustomSpark` heredado en `false`. |
| [`Assets/Scripts/Balls/Behaviors/ChemicalBallBehaviour.cs`](../../Assets/Scripts/Balls/Behaviors/ChemicalBallBehaviour.cs) | `BallBehaviour` | 44 | Cada 3 contactos mejora otra bola activa de `ActiveBalls` y lanza reacción VFX. | Lista estática `candidates` retiene referencias hasta el siguiente proc. |
| [`Assets/Scripts/Balls/Behaviors/ConstructorBallBehaviour.cs`](../../Assets/Scripts/Balls/Behaviors/ConstructorBallBehaviour.cs) | `BallBehaviour` | 48 | Añade casco visual hijo y suma `BallPlans` al aterrizar. | Clones otorgan planos completos; casco hijo mantiene opacidad `1f`. |
| [`Assets/Scripts/Balls/Behaviors/GamblerBallBehaviour.cs`](../../Assets/Scripts/Balls/Behaviors/GamblerBallBehaviour.cs) | `BallBehaviour` | 26 | Pausa en aterrizaje para girar `GamblingPanel` (`0x/1x/5x/10x`). | Retiene `result.landed == 0` y fase `Dropping` mientras espera clic. |
| [`Assets/Scripts/Balls/Behaviors/GhostBallBehaviour.cs`](../../Assets/Scripts/Balls/Behaviors/GhostBallBehaviour.cs) | `BallBehaviour` | 14 | Identidad `"GHOST"` y partículas pálidas; sin bloqueo de clones en `BallSpawner`. | Lógica de juego real acoplada al título `"Ghost"` en `BallSpawner`. |
| [`Assets/Scripts/Balls/Behaviors/GoldenBallBehaviour.cs`](../../Assets/Scripts/Balls/Behaviors/GoldenBallBehaviour.cs) | `BallBehaviour` | 14 | Etiqueta `"GOLD"` y burst dorado; `10x` recompensa vía `.asset`. | Efecto Jackpot acoplado al título `"Golden"` en `GaltonEffects`. |
| [`Assets/Scripts/Balls/Behaviors/MarbleBallBehaviour.cs`](../../Assets/Scripts/Balls/Behaviors/MarbleBallBehaviour.cs) | `BallBehaviour` | 31 | Velocidad aleatoria al nacer y `2x` al primero en aterrizar (`IsFirstArrival`). | Posible empate en mismo frame o ante `Gambler` bloqueado. |
| [`Assets/Scripts/Balls/Behaviors/SteelBallBehaviour.cs`](../../Assets/Scripts/Balls/Behaviors/SteelBallBehaviour.cs) | `BallBehaviour` | 14 | Marca `HasHeavyLanding => true` (shake + pulso URP por golpe); `3x` vía `.asset`. | Sin riesgos. |
| [`Assets/Scripts/Balls/Behaviors/StickyBallBehaviour.cs`](../../Assets/Scripts/Balls/Behaviors/StickyBallBehaviour.cs) | `BallBehaviour` | 26 | `30%` (escalado por `Luck`) de dar `3` contactos por pin en lugar de `1`. | Sin riesgo de bucle infinito (tirada única acotada). |
| [`Assets/Scripts/Balls/Behaviors/TrickBallBehaviour.cs`](../../Assets/Scripts/Balls/Behaviors/TrickBallBehaviour.cs) | `BallBehaviour` | 19 | Fuerza la dirección del rebote en fila `0` (`firstBounceRight`). | Duplicados en fila `0` invierten la dirección por `forceFirstDir`. |

---

## 4. Progression y Skills (`Assets/Scripts/Progression/` y `Assets/Scripts/Skills/` — 11 scripts, 1.312 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Scripts/Progression/BatchEffectDefinition.cs`](../../Assets/Scripts/Progression/BatchEffectDefinition.cs) | `ScriptableObject` | 41 | Datos de efecto de tanda (`Dupliball`, `BouncyRage`, `Overclock`). | Campos públicos mutables sin `OnValidate()`. |
| [`Assets/Scripts/Progression/BouncyBallySettings.cs`](../../Assets/Scripts/Progression/BouncyBallySettings.cs) | `ScriptableObject` | 54 | Catálogo maestro + balance global (`Resources.Load("BouncyBallySettings")`). | `Current` reintenta `Resources.Load` si falta el asset. |
| [`Assets/Scripts/Progression/ChallengeDefinition.cs`](../../Assets/Scripts/Progression/ChallengeDefinition.cs) | `ScriptableObject` | 35 | Definición de meta (`ChallengeMetric 0..14`) con recompensa en Cores. | `0..5` fijos por compatibilidad con assets; sincronizado con `excel_sync.py`. |
| [`Assets/Scripts/Progression/GachaDefinition.cs`](../../Assets/Scripts/Progression/GachaDefinition.cs) | `ScriptableObject` | 15 | Cápsula cerrada (`[MovedFrom("CapsuleDefinition")]`): coste, skill y pool. | IDs duplicados o vacíos invalidan silenciosamente la cápsula. |
| [`Assets/Scripts/Progression/PinModifierDefinition.cs`](../../Assets/Scripts/Progression/PinModifierDefinition.cs) | `ScriptableObject` | 38 | Definición de módulo de pin (`PinModifierEffect 0..15`). | Riesgo de colisión en enum entre implícitos `0..9` y explícitos `10..15`. |
| [`Assets/Scripts/Progression/ProgressionSystem.cs`](../../Assets/Scripts/Progression/ProgressionSystem.cs) | `MonoBehaviour` + Helper | 299 | Métricas de run, evaluación/reclamo de 37 metas, Cores y exportación. | `GetInvocationList()` por notificación; drop silencioso bajo re-entrancy lock `changing`. |
| [`Assets/Scripts/Progression/RewardCollection.cs`](../../Assets/Scripts/Progression/RewardCollection.cs) | `MonoBehaviour` | 253 | Sorteo Gacha sin reemplazo con CSPRNG Fisher-Yates y pesos `Luck`. | **Riesgo P1:** cobra ticket antes de `ApplyCollectionReward`; aloca listas en `Pool()` (`O(R²*G)`). |
| [`Assets/Scripts/Progression/RewardDefinition.cs`](../../Assets/Scripts/Progression/RewardDefinition.cs) | `ScriptableObject` | 28 | Premio único Gacha (`CollectionRewardEffect 0..9`). | Exige `amount > 0` incluso para `Modifier`/`UnlockBall`. |
| [`Assets/Scripts/Skills/SkillAction.cs`](../../Assets/Scripts/Skills/SkillAction.cs) | `abstract ScriptableObject` | 11 | Estrategia abstracta para `SkillEffect.Custom`. | Sin subclases en el proyecto actual. |
| [`Assets/Scripts/Skills/SkillDefinition.cs`](../../Assets/Scripts/Skills/SkillDefinition.cs) | `ScriptableObject` | 222 | Datos de habilidad (`SkillEffect 0..15, 18..26`), curva de coste y `Details`. | **Riesgo P1:** `Details()` muestra coste base sin descuento de Prestigio. |
| [`Assets/Scripts/Skills/SkillTreeController.cs`](../../Assets/Scripts/Skills/SkillTreeController.cs) | `MonoBehaviour` | 336 | Estado de 107 skills, compra, LOD por zoom y persistencia. | **Riesgo P0:** `Buy(skill)` puede comprar la selección anterior si `Select` falla. |

---

## 5. UI, Audio y Visuals (`UI/`, `Audio/`, `Visuals/` — 19 scripts, 6.370 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Scripts/UI/BallBatchCard.cs`](../../Assets/Scripts/UI/BallBatchCard.cs) | `MonoBehaviour` | 321 | Tarjeta HUD de tanda manual (`0..3`) o Auto (`4`) con pulso `Ready`. | **Riesgo P1:** comparación exacta `cachedEffectChance == effectChance` falla cada frame con *pity timer*. |
| [`Assets/Scripts/UI/BatchConfigurationUI.cs`](../../Assets/Scripts/UI/BatchConfigurationUI.cs) | `MonoBehaviour` | 556 | Modal de asignación de bolas (simple/split) y selector de efectos. | No limpia `Button.onClick` en `OnDestroy`; refresca aunque esté cerrado. |
| [`Assets/Scripts/UI/DistributionChart.cs`](../../Assets/Scripts/UI/DistributionChart.cs) | `MaskableGraphic` | 108 | Histograma procedural de últimos 128 aterrizajes. | Redibuja TMP y malla aunque `Landings` esté oculto. |
| [`Assets/Scripts/UI/GaltonTheme.cs`](../../Assets/Scripts/UI/GaltonTheme.cs) | `static class` | 180 | Paleta, contraste WCAG lineal, colores de rama y sprites SDF procedurales. | Carga `Roboto-Bold SDF` desde `Resources`. |
| [`Assets/Scripts/UI/GamblingPanel.cs`](../../Assets/Scripts/UI/GamblingPanel.cs) | `MonoBehaviour` | 191 | Controlador de ruleta `GamblerBall` con skip, Luck y watchdog en `Update`. | Solo cede z-order ante `SkillTree`, no ante `Settings`/`Options`/`Prestige`. |
| [`Assets/Scripts/UI/GamePresentation.cs`](../../Assets/Scripts/UI/GamePresentation.cs) | `MonoBehaviour` (`+200`) | 760 | Mediador UI, `Time.timeScale`, Prestigio, atajos y botones Save/Reset en runtime. | **Riesgo P1:** `Escape` omite `PinWorkshopUI`; `GetComponentInParent` cada frame; teclas `1..4` activas con modales abiertos. |
| [`Assets/Scripts/UI/OptionsUI.cs`](../../Assets/Scripts/UI/OptionsUI.cs) | `MonoBehaviour` | 319 | Opciones de `ReducedMotion`, volumen SFX/Música y carpeta musical. | `BrowseFolder` solo abre diálogo nativo en Editor; guarda `PlayerPrefs` al arrastrar slider. |
| [`Assets/Scripts/UI/PinWorkshopUI.cs`](../../Assets/Scripts/UI/PinWorkshopUI.cs) | `MonoBehaviour` | 564 | Taller de pines: módulos, `HoldRepeater`, tuning, 4 modos y mejora por `BallPlans`. | **Riesgo P1:** `Refresh()` se ejecuta en cada `MoneyChanged` aunque esté cerrado. |
| [`Assets/Scripts/UI/ProgressionUI.cs`](../../Assets/Scripts/UI/ProgressionUI.cs) | `MonoBehaviour` | 643 | Paneles Goals, Landings y Gacha + corrutina cinematográfica de apertura. | `CloseAll()` no detiene `AnimateCapsuleOpening`; clona filas faltantes al arrancar. |
| [`Assets/Scripts/UI/RouletteWheel.cs`](../../Assets/Scripts/UI/RouletteWheel.cs) | `MaskableGraphic` | 105 | Malla procedural de 10 sectores (`Multipliers`) y radios metálicos. | Borde exterior `1.05R` sobresale ligeramente del `RectTransform`. |
| [`Assets/Scripts/UI/SkillNodeUI.cs`](../../Assets/Scripts/UI/SkillNodeUI.cs) | `MonoBehaviour` + `IPointerClick` | 211 | Nodo de habilidad, doble clic de compra, LOD de zoom y celebración. | Doble llamada a `Select` al pulsar; conflicto de escala con `UIButtonMotion`. |
| [`Assets/Scripts/UI/SkillTreeLines.cs`](../../Assets/Scripts/UI/SkillTreeLines.cs) | `MaskableGraphic` | 227 | Enlaces Bézier cúbicos con glow, chevrón y pulsos animados. | `LateUpdate` llama `SetVerticesDirty()` cada frame si hay flujo activo. |
| [`Assets/Scripts/UI/UIButtonMotion.cs`](../../Assets/Scripts/UI/UIButtonMotion.cs) | `MonoBehaviour` + `IPointer*` | 129 | Resorte subamortiguado en 224 botones + sonido de clic. | **Riesgo P0:** escala `0` permanente si `SetRestingScale` corre antes de `Awake` en `ReducedMotion`. |
| [`Assets/Scripts/UI/UIDragArea.cs`](../../Assets/Scripts/UI/UIDragArea.cs) | `MonoBehaviour` + `IDrag*`/`IScroll` | 260 | Paneo con inercia exponencial y zoom anclado al cursor. | `ResetView` al redimensionar ventana; `ClampPosition()` cada `LateUpdate`. |
| [`Assets/Scripts/Audio/MusicFolderPlayer.cs`](../../Assets/Scripts/Audio/MusicFolderPlayer.cs) | `MonoBehaviour` | 427 | Reproductor de carpeta (`.mp3`/`.ogg`/`.wav`) con historial y shuffle. | **Riesgo P1:** se detiene en clip corrupto (`null`); `UriFormatException` en ruta relativa. |
| [`Assets/Scripts/Audio/SoundManager.cs`](../../Assets/Scripts/Audio/SoundManager.cs) | `MonoBehaviour` | 493 | Síntesis PCM 44.1 kHz pentatónica con throttling y respaldo de clips. | `pinHeavyClips` ignora `hasModifier` tras el primer caché; `PlayerPrefs.Save` en setter. |
| [`Assets/Scripts/Visuals/BallVisualEffects.cs`](../../Assets/Scripts/Visuals/BallVisualEffects.cs) | `MonoBehaviour` | 195 | Halo HDR, `TrailRenderer`, pulso de rebote y tope de `24` `Light2D`. | `valueProgress` satura a `$99` (divide `/ 2f` en vez de `/ 4f`); `activeLights` sin reset estático. |
| [`Assets/Scripts/Visuals/GaltonColors.cs`](../../Assets/Scripts/Visuals/GaltonColors.cs) | `ScriptableObject` | 136 | Gradientes de pines, ciclos logarítmicos de bolas y tiers áureos de slots. | Salto brusco al reiniciar ciclo en módulo `% ballCycleValue`. |
| [`Assets/Scripts/Visuals/GaltonEffects.cs`](../../Assets/Scripts/Visuals/GaltonEffects.cs) | `MonoBehaviour` | 762 | Pools (32 TMP, 10 `Light2D`, 12 rings), `ParticleSystem`, URP `Volume` y shake. | Inversión de prioridad en `PlayFlash`; riesgo de *shader stripping* de partículas URP; `EmitRisingParticles` muerto. |

---

## 6. Editor (`Assets/Editor/` — 5 scripts, 1.847 LOC)

| Script (Ruta) | Tipo | LOC | Rol principal | Puntos de integración / riesgo |
|---|---|---:|---|---|
| [`Assets/Editor/BallDefinitionInspector.cs`](../../Assets/Editor/BallDefinitionInspector.cs) | `Editor` | 22 | Dibuja inspector embebido del `BallBehaviour` desde `BallDefinition`. | Edita directamente el `.asset` compartido sin aviso de múltiples usuarios. |
| [`Assets/Editor/GaltonAssetDeletion.cs`](../../Assets/Editor/GaltonAssetDeletion.cs) | `static class` | 156 | Limpia referencias en escena/assets antes de enviar a papelera. | Solo corre desde `GaltonEditorWindow` (no intercepta borrados desde Project window). |
| [`Assets/Editor/GaltonEditorWindow.cs`](../../Assets/Editor/GaltonEditorWindow.cs) | `EditorWindow` | 1.319 | Herramienta integral de autoría (`Tools/Bouncy Bally/Editor`) con grafo visual. | `DrawOptionalScript` crea/destruye un `Editor` cada `OnGUI`; edición directa de `prerequisite` no valida ciclos. |
| [`Assets/Editor/GaltonSceneBuilder.cs`](../../Assets/Editor/GaltonSceneBuilder.cs) | `static class` | 251 | Sincroniza `BouncyBallySettings`, 107 `SkillNodeUI` y elecciones de bola en escena. | No sincroniza filas de Workshop/Goals/Gachas (delegado a clonación runtime). |
| [`Assets/Editor/GaltonScriptTemplates.cs`](../../Assets/Editor/GaltonScriptTemplates.cs) | `static class` (`[InitializeOnLoad]`) | 98 | Generador de plantillas y auto-vinculación tras compilar. | **Desfase:** genera `BallBase` en lugar de `BallBehaviour`; usa `enumValueIndex` en `SkillEffect`. |
