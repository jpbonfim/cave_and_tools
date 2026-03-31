# Sistema de Spawn de Inimigos Baseado em Mapa

## 📋 Visão Geral

O novo sistema de spawn de inimigos gera inimigos aleatoriamente pelo mapa logo no início do jogo, baseado no mapa procedural gerado pelo `MapGenerator`. Os inimigos:

- ✅ Spawnaam apenas em espaços livres (onde `map[x,y] == 0`)
- ✅ Evitam spawnar em paredes (onde `map[x,y] == 1`)
- ✅ Mantêm distância mínima do spawn do player
- ✅ São agrupados por tipo, formando grupos naturais
- ✅ Suportam múltiplos tipos de inimigos com pesos diferentes
- ✅ Validam NavMesh antes de spawnar (opcional)

---

## 🎯 Funcionalidades Principais

### 1. **Múltiplos Tipos de Inimigos**
- Configure uma lista de diferentes prefabs de inimigos
- Cada tipo tem peso próprio para controlar frequência de spawn
- Defina tamanho mínimo e máximo de grupo por tipo

### 2. **Sistema de Agrupamento Inteligente**
- Inimigos do mesmo tipo spawnam próximos uns dos outros
- Controle a força do agrupamento (clustering)
- Raio configurável para determinar proximidade do grupo

### 3. **Validação de Posição**
- Verifica se a posição é espaço livre no mapa
- Mantém distância mínima do player
- Opcionalmente valida NavMesh antes de spawnar
- Separação mínima entre diferentes grupos

### 4. **Parâmetros Configuráveis**
- Total de inimigos a spawnar
- Distância mínima do player
- Raio e força de agrupamento
- Delay antes de iniciar spawn
- Validação de NavMesh on/off
- Debug logs e gizmos

---

## 🔧 Configuração

### **Passo 1: Configurar Enemy Types**

No Inspector do `EnemySpawner`:

1. **Enemy Types** (Lista):
   - Clique em `+` para adicionar um novo tipo
   - **Enemy Prefab**: Arraste o prefab do inimigo (ex: `Enemy.prefab`)
   - **Spawn Weight**: Probabilidade relativa (0-1)
     - `1.0` = spawn frequente
     - `0.3` = spawn raro
   - **Min Group Size**: Quantidade mínima de inimigos no grupo (1-10)
   - **Max Group Size**: Quantidade máxima de inimigos no grupo (1-10)

**Exemplo de Configuração:**
```
Enemy Types:
  [0]
    Enemy Prefab: Enemy_Zombie
    Spawn Weight: 0.7
    Min Group Size: 2
    Max Group Size: 4
  [1]
    Enemy Prefab: Enemy_Spider
    Spawn Weight: 0.4
    Min Group Size: 3
    Max Group Size: 6
  [2]
    Enemy Prefab: Enemy_Boss
    Spawn Weight: 0.1
    Min Group Size: 1
    Max Group Size: 1
```

### **Passo 2: Configurar Spawn Settings**

- **Total Enemies To Spawn**: `20` (total de inimigos no mapa)
- **Min Distance From Player**: `15.0` (distância mínima do spawn do player)
- **Spawn Height Offset**: `1.0` (altura do spawn - ajuste conforme necessário)
- **Spawn Delay**: `1.5` (segundos de espera antes de spawnar - para NavMesh baking)

### **Passo 3: Configurar Grouping Settings**

- **Group Radius**: `3.0` (distância máxima entre inimigos do mesmo grupo)
- **Grouping Strength**: `0.7` (0=aleatório, 1=máximo agrupamento)
- **Max Spawn Attempts**: `50` (tentativas para encontrar posição válida)

### **Passo 4: Configurar Validation**

- **Validate NavMesh**: ✅ (recomendado - valida antes de spawnar)
- **Min Group Separation**: `5.0` (distância mínima entre grupos diferentes)

### **Passo 5: Debug**

- **Show Debug Logs**: ✅ (exibe logs de spawn no Console)
- **Show Gizmos**: ✅ (visualiza posições de spawn e zona de exclusão do player)

---

## 🔗 Integração com MapGenerator

O `EnemySpawner` já está integrado com o `MapGenerator`. Certifique-se de:

1. **No GameObject MapGenerator**:
   - Adicione referência ao `EnemySpawner` no campo **Enemy Spawner**

2. **Hierarchy**:
```
Scene
├── MapGenerator
│   ├── MapGenerator (Component)
│   ├── MeshGenerator (Component)
│   ├── ProceduralMapManager (Component)
│   └── NavMeshBaker (Component)
├── PlayerSpawner
│   └── PlayerSpawner (Component)
└── EnemySpawner ⭐ (GameObject)
    └── EnemySpawner (Component)
```

---

## 📊 Fluxo de Execução

```
1. [0.0s] MapGenerator.Start()
   └── Gera o mapa procedural (map[x,y])
   └── Spawna o Player
   └── Spawna o Goal

2. [0.5s] NavMeshBaker
   └── Bake da NavMesh (assíncrono)

3. [1.5s] EnemySpawner.Start()
   └── Aguarda spawn delay
   └── Obtém posição do Player
   └── Inicia spawn de inimigos

4. [1.5s+] SpawnAllEnemies()
   Loop:
     └── Seleciona tipo de inimigo (por peso)
     └── Define tamanho do grupo
     └── Spawna grupo de inimigos
        └── Primeiro inimigo: posição aleatória válida
        └── Demais inimigos: próximos ao primeiro (groupRadius)
        └── Valida cada posição:
            ✓ Espaço livre no mapa (map[x,y] == 0)
            ✓ Distância mínima do player
            ✓ NavMesh válido (se habilitado)
            ✓ Separação entre grupos
     └── Registra no HealthBarManager
   └── Repete até atingir totalEnemiesToSpawn

5. Enemies ativos no mapa!
```

---

## 🎨 Visualização (Gizmos)

Quando **Show Gizmos** está ativo:

- 🔴 **Esferas vermelhas**: Posições de spawn dos inimigos
- 🟡 **Círculo amarelo**: Zona de exclusão ao redor do spawn do player

---

## ⚙️ Parâmetros Detalhados

### **Enemy Types**
| Parâmetro | Tipo | Descrição |
|-----------|------|-----------|
| Enemy Prefab | GameObject | Prefab do inimigo a spawnar |
| Spawn Weight | float (0-1) | Probabilidade de spawn (maior = mais frequente) |
| Min Group Size | int (1-10) | Mínimo de inimigos por grupo |
| Max Group Size | int (1-10) | Máximo de inimigos por grupo |

### **Spawn Settings**
| Parâmetro | Tipo | Padrão | Descrição |
|-----------|------|--------|-----------|
| Total Enemies To Spawn | int | 20 | Total de inimigos a spawnar |
| Min Distance From Player | float | 15.0 | Distância mínima do player (unidades) |
| Spawn Height Offset | float | 1.0 | Altura Y do spawn |
| Spawn Delay | float | 1.5 | Delay antes de iniciar spawn (segundos) |

### **Grouping Settings**
| Parâmetro | Tipo | Padrão | Descrição |
|-----------|------|--------|-----------|
| Group Radius | float (1-10) | 3.0 | Distância máxima entre membros do grupo |
| Grouping Strength | float (0-1) | 0.7 | Força do agrupamento (0=aleatório, 1=máximo) |
| Max Spawn Attempts | int | 50 | Tentativas para encontrar posição válida |

### **Validation**
| Parâmetro | Tipo | Padrão | Descrição |
|-----------|------|--------|-----------|
| Validate NavMesh | bool | true | Valida NavMesh antes de spawnar |
| Min Group Separation | float | 5.0 | Distância mínima entre grupos diferentes |

### **Debug**
| Parâmetro | Tipo | Padrão | Descrição |
|-----------|------|--------|-----------|
| Show Debug Logs | bool | true | Exibe logs no Console |
| Show Gizmos | bool | true | Desenha gizmos na Scene View |

---

## 🔍 Como Funciona o Agrupamento

O sistema usa duas estratégias para posicionar inimigos:

### **1. Primeiro Inimigo do Grupo (Group Leader)**
- Posição completamente aleatória no mapa
- Deve passar por todas as validações

### **2. Membros do Grupo**
- Spawnaam próximos ao líder do grupo
- Distância controlada por `groupRadius`
- Direção aleatória ao redor do líder
- **Grouping Strength** controla o comportamento:
  - `0.0`: Distribuição uniforme dentro do raio
  - `1.0`: Preferência por spawnar bem próximo ao líder
  - `0.7` (padrão): Equilíbrio entre proximidade e variação

---

## 🐛 Troubleshooting

### **Problema: Poucos inimigos spawnaam**

**Possíveis causas:**
- ✓ Mapa muito cheio de paredes
- ✓ `minDistanceFromPlayer` muito grande
- ✓ `minGroupSeparation` muito grande
- ✓ NavMesh mal configurado (se `validateNavMesh = true`)

**Soluções:**
- Reduza `minDistanceFromPlayer` (ex: `10.0`)
- Reduza `minGroupSeparation` (ex: `3.0`)
- Aumente `maxSpawnAttempts` (ex: `100`)
- Desabilite temporariamente `validateNavMesh`

### **Problema: Inimigos spawnaam dentro de paredes**

**Causa:** Bug no sistema de validação

**Solução:**
- Verifique se `mapGenerator.map` está populado
- Ative `showDebugLogs` e verifique o Console
- Verifique se `squareSize` no MapGenerator está correto

### **Problema: Inimigos não se agrupam**

**Causa:** `groupingStrength` muito baixo ou `groupRadius` muito grande

**Solução:**
- Aumente `groupingStrength` para `0.8` ou `0.9`
- Reduza `groupRadius` para `2.0` ou `2.5`

### **Problema: Erro "MapGenerator not found"**

**Solução:**
- Certifique-se que o GameObject com `MapGenerator` está na cena
- O `EnemySpawner` usa `FindFirstObjectByType<MapGenerator>()`

---

## 📈 Exemplo de Configuração Balanceada

### **Mapa Pequeno (50x50)**
```
Total Enemies: 15
Min Distance From Player: 10.0
Group Radius: 2.5
Grouping Strength: 0.8
Min Group Separation: 4.0
```

### **Mapa Médio (100x100)**
```
Total Enemies: 30
Min Distance From Player: 15.0
Group Radius: 3.0
Grouping Strength: 0.7
Min Group Separation: 5.0
```

### **Mapa Grande (150x150)**
```
Total Enemies: 50
Min Distance From Player: 20.0
Group Radius: 4.0
Grouping Strength: 0.6
Min Group Separation: 6.0
```

---

## 🎯 Dicas de Design

1. **Variedade de Inimigos**
   - Use 2-3 tipos diferentes para variedade
   - Inimigos comuns: `weight = 0.7-1.0`
   - Inimigos raros/boss: `weight = 0.1-0.3`

2. **Tamanho de Grupos**
   - Inimigos fracos: grupos grandes (4-6)
   - Inimigos fortes: grupos pequenos (1-3)
   - Boss: sempre sozinho (1-1)

3. **Distribuição no Mapa**
   - `groupingStrength` alto (0.8-0.9): Combates focados
   - `groupingStrength` médio (0.6-0.7): Equilíbrio
   - `groupingStrength` baixo (0.3-0.5): Distribuição ampla

4. **Distância do Player**
   - Mínimo de `10.0` para evitar spawn imediato
   - Máximo de `20.0` para mapas médios
   - Ajuste conforme tamanho do mapa

---

## ✅ Checklist de Setup

- [ ] GameObject `EnemySpawner` criado na cena
- [ ] Component `EnemySpawner` adicionado
- [ ] Pelo menos 1 Enemy Prefab configurado em **Enemy Types**
- [ ] **Total Enemies To Spawn** configurado
- [ ] **Min Distance From Player** configurado
- [ ] **Group Radius** e **Grouping Strength** ajustados
- [ ] Referência ao `EnemySpawner` no `MapGenerator` (campo Enemy Spawner)
- [ ] `HealthBarManager` presente na cena (opcional)
- [ ] Testado em Play Mode

---

## 🚀 Resultado Final

Após a configuração, você terá:
- ✅ Inimigos spawnando automaticamente ao iniciar o jogo
- ✅ Distribuição baseada no mapa procedural gerado
- ✅ Grupos naturais de inimigos do mesmo tipo
- ✅ Respeitando distância mínima do player
- ✅ Validação de NavMesh para garantir navegação
- ✅ Sistema totalmente configurável via Inspector

---

**Autor:** GitHub Copilot  
**Data:** 15/11/2025  
**Versão:** 1.0
