# 05. Backlog Técnico, Hitos y Playbook de Mantenimiento

> **Versión:** Ejecutiva + Técnica | [Ver detalle forense completo](../05-problemas-soluciones-y-mantenimiento.md) | [Volver al Índice](README.md)

---

## 1. Hitos Clave Extraídos del Historial de Git

- **Migración a Strategy por `ScriptableObject` (`bf2d2e8` → `f2a7fa4`):** Se eliminaron las subclases heredadas `BallSpecial`/`BallLucky` unificando todas las bolas bajo `BallBehaviour` y prefabs idénticos.
- **Integridad del Árbol en Escena (`543a49b`, `b8e316f`, `7bf06a5`, `bca76df`):** Corrección de `MaxLevel` en el editor de grafo y saneamiento de `fileID` únicos en los 107 nodos de escena.
- **Balance y UX clave (`20442e4`, `0b42bb0`):** `Sticky` pasó a activación probabilística (`30%`), se ensancharon los slots (`96%` del paso), el spawn se movió fuera del borde superior de cámara y la ruleta de Gambler pasó a activación manual por clic.

---

## 2. Backlog Priorizado de Bugs y Deuda Técnica

| Prioridad | Elemento (Archivo) | Impacto en producto / ingeniería | Esfuerzo est. |
|---|---|---|---|
| **P0 (Crítico)** | Recompensas permanentes de Gacha perdidas en `GameManager.TryPrestige()` | Los jugadores pierden bonos permanentes de valor/bolas/luck ganados en cápsulas tras ascender. | Bajo–Medio |
| **P0 (Crítico)** | `SkillTreeController.Buy(skill)` ejecuta `BuySelected()` tras `Select` fallido | Riesgo de comprar una habilidad diferente a la pulsada. | Muy bajo |
| **P0 (Crítico)** | `UIButtonMotion.SetRestingScale()` con `ReducedMotion` antes de `Awake()` | Nodos inicialmente ocultos pueden quedar atascados permanentemente a escala `0`. | Muy bajo |
| **P0 (Crítico)** | `GaltonBoard.ExportSaveState()` omite `requestedRows` | Si se guarda con expansión pendiente en vuelo, la fila pagada se pierde al recargar. | Muy bajo |
| **P1 (Alto)** | `GamePresentation.Update()` omite `PinWorkshopUI` en `Escape` y no bloquea `1..4` en modales | UX inconsistente al navegar con teclado. | Bajo |
| **P1 (Alto)** | `MusicFolderPlayer` se detiene en clip corrupto (`null`) y falla con rutas relativas (`Uri`) | La música de fondo deja de avanzar o lanza excepción al editar la ruta manualmente. | Bajo |
| **P1 (Alto)** | `RewardCollection.TryOpen` cobra ticket y marca reclamado antes de `ApplyCollectionReward` | Posible inconsistencia transaccional ante fallo al aplicar el premio. | Muy bajo |
| **P1 (Alto)** | `BallBatchCard` rompe su caché cada frame con *pity timer*; `PinWorkshopUI`/`BatchConfigurationUI` refrescan cerrados | Alocaciones de string y reconstrucciones TMP innecesarias en cada impacto o frame. | Bajo |
| **P1 (Alto)** | `SkillDefinition.Details` muestra coste sin descuento de Prestigio | El jugador ve precios distintos en la descripción frente al botón de compra. | Muy bajo |
| **P1 (Alto)** | `GaltonEffects.PlayFlash` inversión de prioridad + riesgo de *shader stripping* en builds | Flashes de pin pueden apagar flashes prioritarios de slot; posible pérdida de mezcla aditiva en build PC. | Bajo |
| **P1 (Alto)** | `GaltonScriptTemplates` genera `BallBase` obsoleto en lugar de `BallBehaviour` | Trampa para futuros desarrolladores que creen bolas desde `GaltonEditorWindow`. | Bajo |
| **P2 (Medio)** | Sin Object Pooling para bolas + `SkillTreeLines` rebuild por frame + `Pin.RefreshModifierSymbol` llama `GetComponent<Renderer>` | Carga extra de GC y render bajo enjambres masivos (`Overclock` + `Dupliball` + `Ghost`). | Medio |
| **P2 (Medio)** | `SaveSystem` (`File.Delete`+`Move`, write cada `30s` sin cambios) + `BatchConfigurationUI` listener leak + `SkillNodeUI` doble `Select` | Higiene técnica, seguridad de guardado y limpieza de memoria. | Bajo |

---

## 3. Playbook Rápido de Mantenimiento

- **Antes de compilar release PC:** Verificar en `ProjectSettings/GraphicsSettings.asset` o materiales en escena la inclusión de `"Universal Render Pipeline/Particles/Unlit"` y confirmar el `DrawMode` de `Slot 1..9` en `Mayne.unity`.
- **Al añadir contenido:**
  - Usar siempre **`Tools/Bouncy Bally/Editor`** (`Sync catalogs` + `Sync scene`) tras crear/editar `SkillDefinition`, `BallDefinition` o catálogos; utilizar [`Tools/excel_sync.py`](../../Tools/excel_sync.py) para balanceo masivo de metas/skills.
  - **Nunca** insertar miembros antes de `Magnet = 10` en `PinModifierEffect` ni dentro de los rangos `19..26` de `SkillEffect` o `0..5` de `ChallengeMetric`.
  - **No** renombrar sin revisar código los sub-objetos UI `"Symbol"`, `"ModifierSymbol"`, `"Preview"`, `"Label"`, `"Progress"`, `"Claim"`, `"Box"`, `"Odds"`, `"Open"` ni usar `"Ghost"`/`"Golden"` accidentalmente en títulos de nuevas bolas.
- **Limpieza rápida de plantilla (opcional):** Retirar paquetes 2D/Timeline/Multiplayer no utilizados en `Packages/manifest.json` y el asset huérfano `Assets/Settings/InputSystem_Actions.inputactions` tras verificar en Editor.
