# 04. Flujos Troncales de Funcionamiento

> **Versión:** Ejecutiva + Técnica | [Ver los 6 flujos exhaustivos paso a paso](../04-flujos-funcionamiento.md) | [Volver al Índice](README.md)

---

## 1. Core Loop de Jugabilidad (Lanzamiento → Tablero Cinemático → Pago)

1. **Entrada y Validación:** El jugador (o el temporizador de `Auto Batch` / `Overclock` en `BallSpawner.Update()`) solicita lanzar una tanda (`0..4`). `BallBatchState` transiciona de `Ready` a `Dropping`.
2. **Spawn e Imprevistos:** `BallSpawner` aplica posible sustitución sorpresa (`RandomOnly`: `Constructor`, `Gambler`, `Golden`) escalada por `Luck` e instancia los prefabs sobre el borde superior de cámara (`GaltonBoard.GetSpawnPosition()`).
3. **Descenso Cinemático:** `BallController.Traverse()` ejecuta una corrutina por cada bola usando `MoveTo()` (caída acelerada al pin `0` y arcos Bézier entre filas):
   - Aplica sesgos del pin (`PinTuning`, `Magnet`) y modificaciones de velocidad (`Accelerator`, `Gravity`).
   - Ejecuta 1 o más contactos por pin (`Sticky` + `Bouncy Rage`), evaluando los 16 efectos de módulo (`Pin.ResolveContactBonus`), `Chemical`, `Mirror`, `Dupliball` y acumulando `MultiplierBonus` en `BallBase`.
4. **Resolución, Pago y Cierre:** Al llegar al slot inferior, `BallBehaviour.ResolveLanding()` resuelve multiplicadores diferidos (`Constructor` → `BallPlans`, `Marble` → `2x`, `Gambler` → ruleta manual `GamblingPanel`), acredita `GameManager.AddMoney()`, actualiza histograma/metas y, al aterrizar la última bola de la tanda, ejecuta expansiones pendientes de filas en `GaltonBoard`.

```mermaid
flowchart LR
    A["Lanzamiento (HUD / Teclas 1..4 / Auto / Overclock)"] --> B["BallSpawner.TryLaunch + sustitucion RandomOnly"]
    B --> C["BallController.Traverse (caida + arcos Bezier por filas)"]
    C --> D["Pin.ResolveContactBonus (16 modulos) + Dupliball / Mirror / Rage / Chemical"]
    D --> E["Slot inferior: ResolveLanding (Gambler / Constructor / Marble)"]
    E --> F["GameManager.AddMoney + Progression.NotifyBatch + Histograma"]
    F --> G["Ultima bola: GaltonBoard.ApplyPendingExpansion si pendingBalls == 0"]
```

---

## 2. Ciclo de Progresión, Prestigio y Persistencia

1. **Economía inmediata:** El dinero financia los **109 nodos** de `SkillTreeController` (desbloqueo de bolas, `SplitBatch`, `AutoBatch`, `BoardRows`, `Workshop`, `PinTweaker` y efectos de tanda) y las mejoras directas de pines en el tablero o `PinWorkshopUI` (`SmartFive`, `SinglePin`, `WholeRow`, `MaxBoard`).
2. **Progresión cruzada (Workshop / Metas / Gacha):** Las bolas `Constructor` generan `BallPlans` para potenciar módulos equipados en `PinModuleInventory`; las **37 metas** de `ProgressionSystem` otorgan *Cores* que abren las **6 cápsulas** de `RewardCollection` (sorteo sin reemplazo ponderado por `Luck`).
3. **Ascensión (Prestigio):** Exige **4 requisitos simultáneos** (`RunEarned >= PrestigeRunThreshold` desde `$50,000`, `RunSkillLevelsPurchased >= 35..220`, `UnlockedBallCount >= 3..10` y `CurrentBoardRows >= 5..7`). `GameManager.TryPrestige()` otorga *Shards* y *Bonus Cores*, actualiza rango/multiplicadores (`GlobalMult` y `PrestigeCostMultiplier`), conserva mejoras permanentes de Prestigio e hitos (`1..5+`) y reinicia run, árbol, pines, inventario, metas y gachas para la nueva ascensión.
4. **Persistencia automática:** `SaveSystem` escucha 8 eventos de dominio para guardar en JSON a los `3s` de inactividad, cada `30s`, o al pausar/salir, restaurando todos los módulos en orden estricto al reiniciar en `GamePresentation.Start()`.

```mermaid
sequenceDiagram
    participant Loop as "Ingresos y Metas"
    participant Tree as "SkillTree / Workshop"
    participant Gacha as "Progression / RewardCollection"
    participant Pres as "GameManager.TryPrestige"
    participant Save as "SaveSystem (JSON)"

    Loop->>Tree: Dinero y BallPlans mejoran arbol, filas y pines
    Loop->>Gacha: Metas completadas otorgan Cores -> Capsulas Gacha
    Gacha->>Tree: Desbloquea modulos unicos y bonos de run
    Loop->>Pres: 4 requisitos cumplidos -> Shards + Bonus Cores + Hitos
    Pres->>Tree: Resetea run/arbol/pines/metas/gachas conservando Prestigio y Upgrades
    Tree-->>Save: Eventos de dominio -> Debounce 3s / Autosave 30s
```
