# 05. Backlog Técnico, Hitos y Playbook de Mantenimiento

> **Versión:** Ejecutiva + Técnica | [Ver detalle forense completo](../05-problemas-soluciones-y-mantenimiento.md) | [Volver al Índice](README.md)

---

## 1. Hitos Clave Extraídos de la Evolución del Código

- **Consolidación post-refactorización (`61` → `45` scripts, `13.951` → `5.088` LOC):** Unificación de los 11 comportamientos de bola en `BallBehaviour` (`BallSpecialKind`), reemplazo de búsquedas por string en filas dinámicas por `UIListRow`, eliminación de plantillas obsoletas (`GaltonScriptTemplates`) y fusión de utilidades en sus dominios.
- **Rediseño de Prestigio (`GameManager.TryPrestige`):** Introducción de 4 requisitos simultáneos (dinero desde `$50,000`, skills, bolas y filas), escalado coherente de costes (`PrestigeCostMultiplier`) y reinicio intencionado de metas/gachas/inventario por ascensión para mantener el bucle de progresión.
- **Correcciones aplicadas en la refactorización:** `BallSpawner` ya consulta `BallSpecialKind.Ghost` en lugar de subcadenas de título; `SkillDefinition.Details` refleja el coste con descuento de Prestigio; `BallBatchCard` redujo el refresco a intervalos de `0.25s`/`0.08s`; `SoundManager` diferencia claves de caché por tipo de pin.

---

## 2. Backlog Priorizado de Bugs y Deuda Técnica Actual

| Prioridad | Elemento (Archivo) | Impacto en producto / ingeniería | Esfuerzo est. |
|---|---|---|---|
| **P0 (Crítico)** | `GaltonBoard.ExportSaveState()` omite `requestedRows` | Si se guarda con expansión pendiente en vuelo, la fila pagada se pierde al recargar. | Muy bajo |
| **P0 (Crítico)** | `UIButtonMotion.SetRestingScale()` con `ReducedMotion` antes de `Awake()` | Botones/nodos inicialmente ocultos pueden quedar atascados permanentemente a escala `0`. | Muy bajo |
| **P0 (Crítico)** | `SkillTreeController.Buy(s)` ejecuta `BuySelected()` tras `Select` fallido | Riesgo de comprar una habilidad diferente si `Select` rechaza el parámetro. | Muy bajo |
| **P1 (Alto)** | `GamePresentation.Update()` omite `PinWorkshopUI` en `Escape` y no bloquea `1..4` en modales | UX inconsistente al navegar con teclado. | Bajo |
| **P1 (Alto)** | `MusicFolderPlayer` se detiene en clip corrupto (`null`) y falla con rutas relativas (`Uri`) | La música de fondo deja de avanzar o lanza excepción al editar la ruta manualmente. | Bajo |
| **P1 (Alto)** | `PinWorkshopUI` y `BatchConfigurationUI` refrescan cerrados; `DistributionChart` y `ProgressionUI` actualizan pestañas ocultas | Alocaciones de string y reconstrucciones TMP/malla innecesarias en cada evento económico. | Bajo |
| **P1 (Alto)** | `ProjectSettings/EditorBuildSettings.asset` tiene `Mayne.unity` con `enabled: 0` | El build ejecutable no incluirá la escena principal si no se marca como activa. | Trivial |
| **P2 (Medio)** | Sin Object Pooling para bolas + `SkillTreeLines` rebuild por frame + `GaltonBoard.TryUpgradeSmart` emite evento por pin | Carga extra de GC y render bajo enjambres masivos (`Overclock` + `Dupliball` + `Ghost`). | Medio |
| **P2 (Medio)** | `GaltonEffects.PlayFlash` inversión de prioridad en índice `0` + `BallVisualEffects` satura brillo en `$99` + `SaveSystem` escribe cada `30s` sin cambios | Higiene visual, persistencia y limpieza de listeners en `BatchConfigurationUI.OnDestroy`. | Bajo |

---

## 3. Playbook Rápido de Mantenimiento

- **Antes de compilar release PC:** Activar `Assets/Scenes/Mayne.unity` (`enabled: 1`) en Build Settings, confirmar el `DrawMode` de `Slot 1..9` y verificar `sparksSystem` en `GaltonEffects`.
- **Al añadir contenido:**
  - Usar siempre **`Tools/Bouncy Bally/Editor`** (`Sync All`) tras crear/editar `SkillDefinition`, `BallDefinition` o catálogos; utilizar [`Tools/excel_sync.py`](../../Tools/excel_sync.py) para balanceo masivo de metas/skills.
  - **Nunca** insertar miembros antes de `Magnet = 10` en `PinModifierEffect` ni dentro de los rangos `19..26` de `SkillEffect` o `0..14` de `ChallengeMetric`.
  - Evitar usar `"Golden"` en `Title` de nuevas bolas salvo que se busque activar el efecto visual `JACKPOT!` en `GaltonEffects.PlaySlot`.
- **Limpieza rápida de plantilla (opcional):** Retirar paquetes 2D/Timeline/Multiplayer no utilizados en `Packages/manifest.json` y el asset huérfano `Assets/Settings/InputSystem_Actions.inputactions` tras verificar en Editor.
