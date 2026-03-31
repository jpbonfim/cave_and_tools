# Orquestração do Mapa Procedural

## 📋 Visão Geral

O `ProceduralMapManager` é o componente central que orquestra toda a geração do mapa procedural, incluindo:
- ✅ Geração do mapa procedural
- ✅ Spawn do player e goal
- ✅ Baking da NavMesh
- ✅ Spawn dos inimigos

Todos os componentes trabalham em sequência coordenada para garantir que cada etapa seja concluída antes de iniciar a próxima.

---

## 🔄 Fluxo de Execução

```
[0.0s] ProceduralMapManager.Start()
  │
  ├─► [Step 1] GenerateMapStep()
  │   ├─► MapGenerator.GenerateMapExternal()
  │   │   └─► Gera o mapa procedural (map[x,y])
  │   │   └─► Calcula posições de spawn (player e goal)
  │   │
  │   └─► SpawnPlayerAndGoal()
  │       ├─► PlayerSpawner.SpawnPlayer(position)
  │       └─► PlayerSpawner.SpawnGoal(position)
  │
  ├─► [Step 2] BakeNavMeshStep()
  │   ├─► Aguarda navMeshBakeDelay (0.5s)
  │   └─► NavMeshBaker.BakeNavMesh()
  │
  └─► [Step 3] SpawnEnemiesStep()
      ├─► Aguarda enemySpawnDelay (1.0s)
      └─► EnemySpawner inicia automaticamente
          └─► Spawna inimigos baseado no mapa gerado
```

---

## 🎯 Componentes Envolvidos

### 1. **ProceduralMapManager** (Orquestrador)
- Controla o timing de todas as etapas
- Garante que cada passo seja concluído antes do próximo
- Spawna player e goal usando PlayerSpawner
- Fornece métodos para regenerar o mapa

### 2. **MapGenerator**
- Gera o mapa procedural
- Calcula posições de spawn (player e goal)
- Expõe propriedades `PlayerSpawnPosition` e `GoalSpawnPosition`
- Não spawna entidades diretamente
- `Start()` comentado para evitar execução automática

### 3. **PlayerSpawner**
- Spawna player e goal nas posições calculadas
- Chamado pelo ProceduralMapManager
- Gerencia respawn do player

### 4. **NavMeshBaker**
- Bake da NavMesh após geração do mapa
- Necessário para navegação dos inimigos

### 5. **EnemySpawner**
- Spawna inimigos após NavMesh estar pronto
- Usa o mapa gerado para validar posições
- Sistema de agrupamento inteligente

### 6. **HealthBarManager**
- Gerencia health bars dos inimigos
- Escuta eventos de spawn

---

## 🔧 Configuração no Unity

### **Passo 1: Setup do GameObject Principal**

Na hierarquia, você deve ter:

```
Scene
└── MapGenerator (GameObject)
    ├── MapGenerator (Component)
    ├── MeshGenerator (Component)
    ├── ProceduralMapManager (Component) ⭐
    └── NavMeshBaker (Component)
```

### **Passo 2: Configurar ProceduralMapManager**

No Inspector do GameObject `MapGenerator`:

**ProceduralMapManager (Component)**
```
References:
  Map Generator: [Auto-detected ou arraste MapGenerator]
  Player Spawner: [Auto-detected ou arraste PlayerSpawner]
  Enemy Spawner: [Auto-detected ou arraste EnemySpawner]
  Nav Mesh Baker: [Auto-detected ou arraste NavMeshBaker]

Timing Settings:
  Nav Mesh Bake Delay: 0.5
  Enemy Spawn Delay: 1.0

Debug:
  Show Debug Logs: ✅
```

### **Passo 3: Configurar MapGenerator**

**MapGenerator (Component)**
```
Spawn Configuration:
  Spawn Edges Min Distance: 2.0
  Goal Start Min Distance: 20.0
  Goal Edges Min Distance: 2.0

⚠️ IMPORTANTE: 
   - O Start() do MapGenerator está comentado!
   - O MapGenerator APENAS gera o mapa e calcula posições
   - Não precisa de referências ao PlayerSpawner
   - As posições são acessadas via propriedades públicas
```

### **Passo 4: Verificar EnemySpawner**

O EnemySpawner deve estar configurado conforme o documento `ENEMY_SPAWN_MAP_BASED.md`.

**Ajuste importante:**
- `Spawn Delay`: deve ser `0` (zero)
- O timing agora é controlado pelo ProceduralMapManager

---

## ⚙️ Configuração de Timing

### **Nav Mesh Bake Delay** (0.5s)
- Tempo de espera após geração do mapa antes de bake NavMesh
- **Quando aumentar:**
  - Mapas muito grandes
  - Performance baixa
- **Quando diminuir:**
  - Mapas pequenos
  - Performance alta

### **Enemy Spawn Delay** (1.0s)
- Tempo de espera após bake da NavMesh antes de spawnar inimigos
- **Quando aumentar:**
  - NavMesh muito complexa
  - Muitos inimigos para spawnar
  - Performance baixa
- **Quando diminuir:**
  - NavMesh simples
  - Poucos inimigos
  - Performance alta

---

## 🔍 Debug e Monitoramento

### **Console Logs**

Com `Show Debug Logs` ativado, você verá:

```
[ProceduralMapManager] Starting complete map generation sequence...
[ProceduralMapManager] Step 1/3: Generating procedural map and spawning player...
[ProceduralMapManager] Map generated and player spawned successfully!
[ProceduralMapManager] Step 2/3: Waiting 0.5s before baking NavMesh...
[ProceduralMapManager] Baking NavMesh...
[ProceduralMapManager] NavMesh baked successfully!
[ProceduralMapManager] Step 3/3: Waiting 1.0s before spawning enemies...
[ProceduralMapManager] Spawning enemies...
[ProceduralMapManager] Enemy spawning initiated!
[ProceduralMapManager] Complete map generation sequence finished!
```

### **Métodos Públicos para Monitoramento**

```csharp
// Verifica se a geração está completa
bool isComplete = proceduralMapManager.IsGenerationComplete();

// Obtém status atual
string status = proceduralMapManager.GetGenerationStatus();
// Retorna: "Generating map...", "Spawning player...", "Baking NavMesh...", 
//          "Spawning enemies...", ou "Complete!"
```

---

## 🔄 Regeneração do Mapa

### **Método: RegenerateMap()**

Você pode chamar este método para regenerar todo o mapa:

```csharp
proceduralMapManager.RegenerateMap();
```

**O que acontece:**
1. Para todas as coroutines em execução
2. Destrói todos os inimigos com tag "Enemy"
3. Destrói o player
4. Limpa a NavMesh
5. Reseta todos os flags de estado
6. Reinicia o processo completo de geração

**Exemplo de uso:**
```csharp
// Em um botão de UI ou script de gerenciamento
void OnRegenerateButtonClicked()
{
    ProceduralMapManager manager = FindFirstObjectByType<ProceduralMapManager>();
    if (manager != null)
    {
        manager.RegenerateMap();
    }
}
```

---

## 🐛 Troubleshooting

### **Problema: Inimigos não spawnaam**

**Verificações:**
1. ✓ ProceduralMapManager tem referência ao EnemySpawner?
2. ✓ EnemySpawner tem `spawnDelay = 0`?
3. ✓ EnemySpawner tem pelo menos 1 Enemy Prefab configurado?
4. ✓ Logs indicam "Enemy spawning initiated!"?

### **Problema: NavMesh não é gerada**

**Verificações:**
1. ✓ ProceduralMapManager tem referência ao NavMeshBaker?
2. ✓ NavMeshBaker está configurado corretamente?
3. ✓ Logs indicam "Baking NavMesh..."?

### **Problema: Player não spawna**

**Verificações:**
1. ✓ ProceduralMapManager tem referência ao PlayerSpawner?
2. ✓ PlayerSpawner tem Player Prefab configurado?
3. ✓ PlayerSpawner tem Goal Prefab configurado?
4. ✓ MapGenerator.shouldProcessMap = true?
5. ✓ Logs indicam "Player and goal spawned successfully!"?

### **Problema: "MapGenerator not assigned!"**

**Solução:**
- Arraste o componente MapGenerator para o campo "Map Generator" do ProceduralMapManager
- Ou certifique-se que ambos estão no mesmo GameObject (auto-detect)

### **Problema: Erros de timing**

**Sintomas:**
- Inimigos spawnaam em posições inválidas
- NavMesh não está pronta quando inimigos spawnaam
- Player não foi spawnado quando inimigos tentam spawnar

**Solução:**
- Aumente `navMeshBakeDelay` (ex: 1.0s)
- Aumente `enemySpawnDelay` (ex: 1.5s ou 2.0s)
- Verifique os logs para confirmar ordem de execução

---

## 📊 Estados da Geração

O ProceduralMapManager rastreia 4 estados:

| Estado | Flag | Descrição |
|--------|------|-----------|
| Mapa Gerado | `isMapGenerated` | MapGenerator concluiu geração |
| Player Spawnado | `isPlayerSpawned` | Player foi spawnado no mapa |
| NavMesh Baked | `isNavMeshBaked` | NavMesh foi gerada |
| Inimigos Spawnados | `areEnemiesSpawned` | Inimigos foram spawnados |

**Todos os 4 estados devem ser `true` para `IsGenerationComplete()` retornar `true`.**

---

## ⚡ Performance

### **Mapas Pequenos (50x50)**
```
Nav Mesh Bake Delay: 0.3s
Enemy Spawn Delay: 0.5s
```

### **Mapas Médios (100x100)**
```
Nav Mesh Bake Delay: 0.5s
Enemy Spawn Delay: 1.0s
```

### **Mapas Grandes (150x150+)**
```
Nav Mesh Bake Delay: 1.0s
Enemy Spawn Delay: 1.5s
```

---

## 🎯 Arquitetura do Sistema

```
ProceduralMapManager (Orquestrador Central)
    │
    ├─► MapGenerator
    │   ├─► Gera mapa procedural
    │   ├─► Calcula spawn positions
    │   └─► MeshGenerator
    │
    ├─► PlayerSpawner
    │   ├─► Spawna Player (posição do MapGenerator)
    │   └─► Spawna Goal (posição do MapGenerator)
    │
    ├─► NavMeshBaker
    │   └─► Gera NavMesh para navegação
    │
    └─► EnemySpawner
        ├─► Valida posições no mapa
        ├─► Valida NavMesh
        ├─► Agrupa inimigos
        └─► Spawna inimigos

HealthBarManager (Independente)
    └─► Escuta spawns e gerencia health bars
```

---

## ✅ Checklist Final

- [ ] ProceduralMapManager adicionado ao GameObject MapGenerator
- [ ] Todas as referências configuradas (ou auto-detectadas)
- [ ] MapGenerator.Start() está comentado
- [ ] EnemySpawner.spawnDelay = 0
- [ ] Timing delays ajustados para seu mapa
- [ ] Show Debug Logs ativado para primeira execução
- [ ] Testado em Play Mode
- [ ] Logs confirmam execução completa
- [ ] Inimigos aparecem no mapa após ~1.5s

---

## 🚀 Resultado Final

Após configuração completa:

1. ✅ Pressione Play
2. ✅ Mapa é gerado automaticamente
3. ✅ Player spawna em posição válida
4. ✅ Goal spawna longe do player
5. ✅ NavMesh é gerada após 0.5s
6. ✅ Inimigos spawnaam após 1.5s total
7. ✅ Inimigos agrupados em posições válidas
8. ✅ Sistema pronto para gameplay!

---

**Autor:** GitHub Copilot  
**Data:** 15/11/2025  
**Versão:** 1.0
