# 04. Flujos de Funcionamiento de Extremo a Extremo

> **Versión:** Exhaustiva | [Ver síntesis Ejecutiva + Técnica](ejecutivo-tecnico/04-flujos-funcionamiento.md) | [Volver al Índice](README.md)

Este documento describe paso a paso los **6 flujos de ejecución más críticos** de **BouncyBally**, trazando los métodos, corrutinas, eventos y cambios de estado exactos desde la entrada del jugador hasta la persistencia.

---

## 1. Flujo de Arranque, Inicialización Ordenada y Carga de Partida

Unity ejecuta los `Awake` y `Start` de `Assets/Scenes/Mayne.unity` siguiendo las prioridades explícitas de `[DefaultExecutionOrder]`:

1. **`GameManager.Awake()` (`-200`):** Garantiza el Singleton, ejecuta `BallPlans.Reset()`, carga `BouncyBallySettings.Current` vía `Resources.Load("BouncyBallySettings")`, aplica `ApplyRunStartDefaults()` (dinero inicial + `PrestigeStartCash`, lotes y desbloqueos por Prestigio) e inyecta dependencias en `Progression.Initialize(...)` y `Collection.Initialize(...)`.
2. **`GaltonBoard.Awake()` (`-100`):** Lee `Settings.startingRows` (`3` en `BouncyBallySettings.asset`), fija `initialRows` y `requestedRows`.
3. **Orden por defecto (`0`):**
   - `BallSpawner.Awake()`: dimensiona `batchBalls[4]`, `secondaryBatchBalls[4]` y crea los 5 `BallBatchState`.
   - `SkillTreeController.Awake()`: fija `Instance` y carga `balls`/`skills` desde `BouncyBallySettings.Current` (`12` bolas, `109` skills).
   - `SoundManager.Awake()`, `MusicFolderPlayer.Awake()`, `OptionsUI.Awake()` (`ReducedMotion`), `GamblingPanel.Awake()`.
   - `GaltonEffects.Awake()`: inicializa hasta `32` etiquetas flotantes de `floatingLabels`, pre-crea `10` luces `Light2D` (`"Payout flash"`) y `12` anillos (`"Shockwave ring"`), configura `sparksSystem` con `ParticleLimit` (`900`) y cachea el `Volume` URP.
4. **Fase `Start()`:**
   - `GaltonBoard.Start()` ajusta la pirámide a la cámara (`UpdateLayout`), instancia los primeros pines (`AddMissingRows`, `6` pines para `3` filas) y configura `SlotView[0..3]`.
   - `BallSpawner.Start()` rellena ranuras vacías con `Basic Ball`, `MusicFolderPlayer.Start()` lanza el escaneo y reproducción de la carpeta musical.
5. **`GamePresentation.Start()` (`+200`):**
   - Inicializa en orden `SkillTreeController`, `PinWorkshopUI` (instancia las `16` filas `UIListRow` de módulos), `ProgressionUI` (instancia las `37` metas y `6` gachas), `BatchConfigurationUI`, `OptionsUI` y las `5` `BallBatchCard`.
   - Enlaza botones de Settings, Prestigio y guardado (`saveGameButton`, `resetSaveButton`).
   - Inicializa `saveSystem.Initialize(game, game?.Board, spawner, tree)` y ejecuta `saveSystem.TryLoad()`, que si encuentra `bouncybally_save.json` restaura los sistemas en orden estricto de dependencias y llama `RefreshAllAfterLoad()`.
   - Finalmente llama `ShowMainMenu()`, fijando `Time.timeScale = 0` hasta que el jugador pulse `Play` / `Continue`.

```mermaid
sequenceDiagram
    participant Unity as "Unity Lifecycle"
    participant GM as "GameManager (-200)"
    participant Board as "GaltonBoard (-100)"
    participant Sub as "Spawner/Tree/Audio/VFX (0)"
    participant Pres as "GamePresentation (+200)"
    participant Save as "SaveSystem"

    Unity->>GM: Awake()
    GM->>GM: Cargar BouncyBallySettings + ApplyRunStartDefaults + Init Progression/Collection
    Unity->>Board: Awake()
    Board->>Board: Fijar initialRows = 3
    Unity->>Sub: Awake() y Start()
    Board->>Board: UpdateLayout() + AddMissingRows() + RefreshSlots()
    Unity->>Pres: Start()
    Pres->>Sub: Initialize() en Tree/Workshop/Progression/BatchConfig/Options/Cards
    Pres->>Save: Initialize() + TryLoad()
    alt Existe bouncybally_save.json
        Save->>GM: ImportSaveState(data)
        Save->>Board: ImportSaveState(data, inventory, settings)
        Save->>Sub: ImportSaveState en Tree, Spawner, Progression, Collection
        Pres->>Pres: RefreshAllAfterLoad()
    end
    Pres->>Pres: ShowMainMenu() (timeScale = 0)
```

---

## 2. Bucle Principal: Lanzamiento de Tanda, Recorrido Cinemático y Pago

1. **Disparador de entrada:** El jugador pulsa una `BallBatchCard` (`GamePresentation.RequestLaunch`), presiona las teclas `1..4` (`GamePresentation.Update`), o bien `BallSpawner.Update()` dispara automáticamente el `Auto Batch` (índice `4`) o un relanzamiento bajo `Overclock` (`TryLaunch(i, false)`).
2. **Validación y transición de estado (`BallSpawner.TryLaunch`):**
   - `CanLaunch(index)` comprueba `Time.timeScale > 0`, desbloqueo de la tanda, bola(s) y prefab válidos, `states[index].Phase == Ready`, tope `pendingBalls + totalCount <= maxActiveBalls` (`250`) y ausencia de expansión pendiente bloqueada (`board.RequestedRows == board.Rows || pendingBalls == 0`).
   - Si `pendingBalls == 0`, aplica expansiones pendientes (`board.ApplyPendingExpansion()`).
   - Llama `states[index].TryBegin(...)` (pasa a `Dropping`), registra `Result` en `results[id]`, inicia la corrutina `SpawnBatch(...)` y reproduce `SoundManager.PlayBatchLaunch`.
3. **Instanciación (`BallSpawner.SpawnBallInstance`):**
   - En tandas manuales evalúa sustitución aleatoria por bolas `RandomOnly` (`Constructor`, `Gambler`, `Golden`) ponderada con `BoostChance` (respetando `gamblerEnabled`).
   - Calcula el margen superior visible de la cámara (`board.GetSpawnPosition`), instancia el prefab y llama `BallBase.SetDefinitions(...)` + `BallController.Setup(...)`.
4. **Recorrido por pines (`BallController.Traverse`):**
   - Realiza la caída inicial acelerada (`MoveTo(..., false)`) hasta `PinContact(0, 0)`.
   - Por cada fila `0 .. board.Rows - 1`:
     - Decide derecha/izquierda comparando `Random.value` contra `pin.GetEffectiveRightChance(row, col)` y pasa por `ball.Direction(row, right)` (`Trick` fuerza fila `0`).
     - Aplica modificadores de velocidad (`Accelerator` multiplica por `1 + 0.22 * power`, tope `16`; `Gravity` por `0.84`, suelo `0.45`).
     - Ejecuta `contacts = ball.RollContacts() + spawner.GetRageBounces(batchSlot) - 1` contactos en el mismo pin:
       - Cada contacto resuelve `pin.ResolveContactBonus(...)` → `ball.AddPinBonus(...)` (dispara `VisualChanged` hacia `BallVisualEffects`), suena (`SoundManager.PlayPinHit`), activa `Pulse` si aplica, anima pin (`Pin.PlayImpact`) y VFX (`GaltonEffects.PlayPin`), llama `ball.Contact(pin)` (`Chemical`), evalúa clonación por `Mirror` (`TrySpawnMirrorDuplicate`) y notifica efectos de tanda (`spawner.NotifyPinHit`).
     - Avanza `col++` si giró a la derecha y ejecuta el arco de Bézier cuadrático (`MoveTo(target, true)`).
5. **Aterrizaje y pago:**
   - Calcula `reward = ball.ComputeReward(slotMult + SlotBonus) * rewardFactor * GameManager.Instance.PulseFactor(type)`.
   - Cede en `yield return ball.Resolve(this, result => factor = result)` (`Constructor`, `Gambler`, `Marble` o `1d`), multiplica `reward *= factor` y acredita `GameManager.Instance.AddMoney(reward)`.
   - Llama `spawner.RecordResult(batchId, col, reward)` (actualiza `DistributionChart` vía `BallLanded` y `SlotView.PlayLand`).
   - Tras `EndDelay` (`0.15s`), `BallController.Finish()` llama `spawner.BallFinished(batchId)`: decrementa `pendingBalls`, y al completarse la tanda limpia pines (`board.EndBatch`), actualiza HUD (`economy.ReportBatch`), metas (`economy.Progression.NotifyBatch`), dispara `BatchCompleted` y aplica expansiones de tablero si `pendingBalls == 0`.

```mermaid
sequenceDiagram
    participant Input as "HUD / Tecla 1..4 / Auto"
    participant Spawner as "BallSpawner"
    participant State as "BallBatchState"
    participant Ball as "BallController / BallBase"
    participant Pin as "Pin"
    participant GM as "GameManager"
    participant Fx as "GaltonEffects / SoundManager"

    Input->>Spawner: TryLaunch(slot)
    Spawner->>State: TryBegin(count, cooldown)
    Spawner->>Ball: Instantiate + Setup() -> StartCoroutine(Traverse)
    Ball->>Ball: MoveTo(Pin 0,0, bounce=false)
    loop Cada fila 0..Rows-1
        Ball->>Pin: GetEffectiveRightChance(row, col)
        loop Cada contacto (Sticky + BouncyRage)
            Ball->>Pin: ResolveContactBonus(...)
            Ball->>Ball: AddPinBonus(...) -> VisualChanged
            Ball->>Fx: PlayPinHit + PlayPin + PlayBounce
            Ball->>Spawner: NotifyPinHit(...) / TrySpawnMirrorDuplicate(...)
        end
        Ball->>Ball: MoveTo(siguiente pin o slot, bounce=true)
    end
    Ball->>Ball: Resolve() -> factor
    Ball->>GM: AddMoney(reward)
    Ball->>Spawner: RecordResult(id, col, reward)
    Spawner->>Fx: NotifySlotLand + PlaySlot + PlayLand
    Ball->>Spawner: BallFinished(id) -> CompleteBall()
    opt Ultima bola de la tanda
        Spawner->>GM: ReportBatch + Progression.NotifyBatch
        Spawner->>Spawner: ApplyPendingExpansion si pendingBalls == 0
    end
```

---

## 3. Mecánicas Especiales de Bolas y Efectos de Tanda

Durante el nacimiento, contacto con pines y aterrizaje interactúan las sustituciones `RandomOnly`, los efectos de tanda asignados en `BatchConfigurationUI` y `BallBehaviour` (`BallSpecialKind`):

```mermaid
flowchart TD
    Spawn["SpawnBallInstance (Manual)"] --> RollRandom{"Tiro BoostChance: RandomOnly (Constructor / Gambler / Golden)?"}
    RollRandom -->|Si| Swap["Cambia appearance pero conserva stats base o max"]
    RollRandom -->|No| Keep["Conserva BallDefinition elegida"]

    Swap --> PinHit["Contacto con Pin en Traverse"]
    Keep --> PinHit

    PinHit --> ModSpeed{"Pin es Accelerator o Gravity?"}
    ModSpeed -->|Accelerator| SpeedUp["speed = min(16, speed * (1 + 0.22*power))"]
    ModSpeed -->|Gravity| SlowDown["speed = max(0.45, speed * 0.84)"]

    PinHit --> ModDup{"Pin es Mirror y !HasDuplicated (o Ghost)?"}
    ModDup -->|Acierto RNG| CloneM["TrySpawnMirrorDuplicate (dir opuesta, gain 0.75 o 1 si Ghost)"]

    PinHit --> BatchFx{"BatchEffect equipado en slot"}
    BatchFx -->|Dupliball| CheckDup{"!RandomOnly y CloneDepth < 4 y (Ghost o 1er toque sin dup)?"}
    CheckDup -->|Acierto RNG| CloneD["TrySpawnDuplicate (dir opuesta, CloneDepth+1)"]
    BatchFx -->|Bouncy Rage| Rage["Activa 4.5s: contactos extra por pin + boost chance"]
    BatchFx -->|Overclock| OC["Activa 7s: xSpeed, xRecharge y auto-relanzamiento"]

    PinHit --> Chem{"Es Chemical y contactCounter % 3 == 0?"}
    Chem -->|Si| BuffOther["Elige otra bola de ActiveBalls y llama AddPinBonus"]

    PinHit --> Land["Aterrizaje en Slot"]
    Land --> Resolve{"BallBehaviour.ResolveLanding"}
    Resolve -->|Constructor| Plan["BallPlans.Add(1) + Callout"]
    Resolve -->|Marble| Race{"IsFirstArrival?"}
    Race -->|Si| Mult2["factor = 2x"]
    Race -->|No| Mult1["factor = 1x"]
    Resolve -->|Gambler| Roulette["GamblingPanel.Spin -> click usuario -> 0x/1x/5x/10x"]
```

---

## 4. Árbol de Habilidades y Expansión Diferida del Tablero

1. El jugador abre el árbol (botón `Skills` o clic derecho en `GamePresentation.Update`). `SkillTreeController.Open()` activa el grafo (`10000x5000` en `BouncyBallySettings.asset`), enfoca el nodo raíz la primera vez (`Focus`) y muestra los nodos visibles de entre las `109` habilidades.
2. Al hacer clic o doble clic (`SkillNodeUI.OnPointerClick`), `SkillTreeController.BuySelected()` comprueba `CanBuy(selected)` (nivel `< MaxLevel`, requisitos cumplidos, `GameManager.CanApplySkill` y `Money >= GetSkillCost` con multiplicador y descuento de Prestigio).
3. `GameManager.TrySpendMoney` descuenta el dinero, `SkillTreeController` sube `levels[bought]`, y `GameManager.ApplySkill(bought)` aplica el efecto:
   - Si el efecto es `SkillEffect.BoardRows`, llama a `GaltonBoard.RequestExpansion()` (incrementa `requestedRows` y emite `Changed` sin destruir pines actuales).
4. **Barrera de seguridad en vuelo:** Si quedan bolas cayendo (`BallSpawner.pendingBalls > 0`), `CanLaunch` bloquea nuevos lanzamientos cuando `board.RequestedRows != board.Rows`.
5. Cuando la última bola activa invoca `BallSpawner.BallFinished`, `pendingBalls` llega a `0` y el spawner llama a `GaltonBoard.ApplyPendingExpansion()`: recalcula `UpdateLayout()`, instancia los nuevos pines de la fila recién desbloqueada, reposiciona todos los pines existentes, reconfigura los `SlotView` inferiores y notifica `Changed` para que `DistributionChart` ajuste sus columnas.

```mermaid
sequenceDiagram
    participant User as "Jugador"
    participant Tree as "SkillTreeController"
    participant GM as "GameManager"
    participant Board as "GaltonBoard"
    participant Spawner as "BallSpawner"
    participant Chart as "ProgressionUI / Chart"

    User->>Tree: Comprar skill BoardRows
    Tree->>GM: TrySpendMoney(cost) + ApplySkill(BoardRows)
    GM->>Board: RequestExpansion() -> requestedRows++
    Note over Spawner,Board: Mientras pendingBalls > 0, no se altera la geometria ni se lanzan tandas nuevas
    Spawner->>Spawner: Ultima bola llama BallFinished() -> pendingBalls == 0
    Spawner->>Board: ApplyPendingExpansion()
    Board->>Board: rows = requestedRows + UpdateLayout() + AddMissingRows() + RefreshSlots()
    Board-->>Chart: Changed -> BoardChanged() -> SetSlots(rows + 1)
```

---

## 5. Pin Workshop, Metas (Goals) y Cápsulas Gacha

### 5.1 Interacción con Pines y Taller (`PinWorkshopUI`)
- `Main Camera` incorpora `Physics2DRaycaster`, que detecta el `CircleCollider2D (isTrigger)` de cada `Pin` instanciado.
- Al hacer clic sobre un pin (`Pin.OnPointerClick`), llama a `GamePresentation.Instance.SelectPin(this)` → `PinWorkshopUI.Select(pin)`:
  - Si el taller tenía un módulo armado (`placing == true`), llama `PinModuleInventory.Equip(pin, armed)` (equipamiento único 1-a-1 en tablero) y fija `placementClickSequence = true` para evitar que un doble clic rápido compre también un nivel.
  - Si no estaba en modo colocación, `Ctrl+Click` compra al máximo (`TryUpgradeMaxAffordable`), `Shift+Click` mejora la fila (`TryUpgradeRow`), doble clic sube 1 nivel (`Pin.TryUpgrade`), o un clic selecciona el pin en el taller para usar los botones de `PinWorkshopUI` (4 modos de mejora con `UIHoldRepeater`, `LEFT`/`RIGHT` de `PinTuning` o subida de nivel del módulo gastando `BallPlans`).

### 5.2 Metas y Sorteo Gacha (`ProgressionUI` + `RewardCollection`)
- Al cumplirse el objetivo de alguna de las `37` metas (`ChallengeDefinition`) —notificado vía `NotifyEarned`, `NotifyBatch` o `NotifyModuleUse`— el botón `CLAIM` en `ProgressionUI` llama `ProgressionSystem.Claim(goal)`, que suma `Tickets` (`Cores`).
- Al abrir una cápsula en `ProgressionUI`, se ejecuta `RewardCollection.TryOpen(gacha, out reward)`:
  1. Construye el pool filtrando premios no reclamados y otorgables (`CanGrantCollectionReward`).
  2. Baraja el pool (Fisher-Yates con `UnityEngine.Random`) y calcula pesos ajustados por `Luck` (`EffectiveWeight`).
  3. Registra `claimed.Add(id)` y `claimedOrder.Add(id)`, cobra `progress.TrySpendTickets(cost)` (revirtiendo si falla el cobro) y aplica el premio vía `GameManager.ApplyCollectionReward(reward)`.
  4. `ProgressionUI` lanza la corrutina `AnimateCapsuleOpening(box, reward)` con ruleta de títulos, flash, post-procesado URP y celebración.

```mermaid
sequenceDiagram
    participant User as "Jugador"
    participant Ray as "Physics2DRaycaster / Pin"
    participant WS as "PinWorkshopUI"
    participant Inv as "PinModuleInventory"
    participant ProgUI as "ProgressionUI"
    participant ProgSys as "ProgressionSystem"
    participant Gacha as "RewardCollection"
    participant GM as "GameManager"

    User->>ProgUI: Click Claim en Meta
    ProgUI->>ProgSys: Claim(goal) -> Tickets += goal.tickets
    User->>ProgUI: Click Open en Capsula
    ProgUI->>Gacha: TryOpen(gacha, out reward)
    Gacha->>Gacha: Pool() + Fisher-Yates + EffectiveWeight(Luck)
    Gacha->>ProgSys: TrySpendTickets(cost)
    Gacha->>GM: ApplyCollectionReward(reward)
    GM->>Inv: Grant(modifier) [si era modulo]
    ProgUI->>ProgUI: StartCoroutine(AnimateCapsuleOpening)

    User->>Ray: Click en Pin del tablero
    Ray->>WS: Select(pin) [con modulo armado]
    WS->>Inv: Equip(pin, modifier) -> pin.SetModifier(modifier)
```

---

## 6. Prestigio (Ascensión), Autoguardado y Reset Total

### 6.1 Ascensión (`GameManager.TryPrestige`)
- Disponible cuando se cumplen los **4 requisitos simultáneos** (`CanPrestige == true`):
  1. `RunEarned >= PrestigeRunThreshold` (desde `$50,000` en la 1.ª Ascensión, escalando por `PrestigeMultiplier^1.90` y `3.5^min(c,5)`).
  2. `RunSkillLevelsPurchased >= PrestigeMinSkillLevels` (`min(220, 35 + c * 20)`).
  3. `UnlockedBallCount >= PrestigeMinUnlockedBalls` (`min(10, 3 + (c + 1) / 2)`).
  4. `CurrentBoardRows >= PrestigeMinBoardRows` (`min(7, 5 + c / 4)`).
- `GamePresentation.DoPrestige()` invoca `GameManager.TryPrestige()`:
  1. Calcula `PendingPrestigeShards` (`RawMoneyShards + RowBonusShards + runSkillLevelsPurchased / 20`, escalado por `PrestigeUpgradeLevels[3]`) y `PendingPrestigeCores` (`2 + min(6, PrestigeCount)`).
  2. Incrementa `PrestigeCount`, suma `PrestigeShards` y `TotalPrestigeShardsEarned`, y ejecuta `ResetRunState(true)`:
     - Cancela bolas en vuelo (`spawner.CancelAllActiveBalls()`).
     - Reinicia `money` (`startingMoney + PrestigeStartCash`), limpia `globalUpgrades`, `ballUpgrades`, `unlockedBalls`, `unlockedEffects`, `autoBatch*` y restablece desbloqueos permanentes por hitos (`Workshop` en 1, `2 Batches` en 2, `AutoBatch` en 3, `+1 Row` en 4, `PinTweaker` en 5).
     - Resetea `BallPlans.Reset()`, `inventory.ResetAll()`, `progression.ResetAll()`, `collection.ResetAll()`, `board.ResetRun(extraRows)`, `tree.ResetLevels()` y `spawner.ResetForPrestige(true)`.
  3. Acredita `progression.AddBonusTickets(cores)` para la nueva *run*.

### 6.2 Persistencia y Reset Total (`SaveSystem`)
- **Guardado (`SaveNow`):** Recopila el estado de 7 fuentes (`GameManager`, `BallPlans`, `PinModuleInventory`, `GaltonBoard`, `SkillTreeController`, `BallSpawner`, `ProgressionSystem`, `RewardCollection`) en `GameSaveData`, lo escribe en `bouncybally_save.json.tmp` y reemplaza `bouncybally_save.json` automáticamente cada `30s`, tras `3s` de calma luego de cualquier evento sucio, al pausar la app o al salir.
- **Reset Total (`DeleteSaveAndReset`):** Requiere doble confirmación en `Settings` (`"Confirm?"` dentro de `4s`), borra los archivos de guardado y ejecuta `GameManager.ResetFullSaveState()`, que limpia incluso el progreso permanente (`PrestigeCount`, Shards, `PrestigeUpgradeLevels`, `Tickets`, `claimed`, módulos y recompensas Gacha).

```mermaid
sequenceDiagram
    participant Pres as "GamePresentation"
    participant GM as "GameManager"
    participant Save as "SaveSystem"
    participant Systems as "Board / Tree / Spawner / Inv / Prog / Coll"

    alt Flujo de Prestigio (Ascension)
        Pres->>GM: TryPrestige() [si MeetsPrestigeRequirements]
        GM->>Systems: CancelAllActiveBalls()
        GM->>GM: PrestigeCount++, Shards += Pending, ResetRunState(true)
        GM->>Systems: ResetAll (Inv, Prog, Coll) + ResetRun (Board) + ResetLevels (Tree) + ResetForPrestige (Spawner)
        GM->>Systems: Progression.AddBonusTickets(cores)
        GM-->>Save: MoneyChanged / ProgressChanged -> OnStateDirty()
    end

    alt Flujo de Autoguardado (Debounce 3s o Timer 30s o Quit)
        Save->>GM: ExportSaveState(data)
        Save->>Systems: ExportSaveState(data) en Inv, Board, Tree, Spawner, Prog, Coll
        Save->>Save: JsonUtility.ToJson -> escribir .tmp -> reemplazar bouncybally_save.json
    end
```
