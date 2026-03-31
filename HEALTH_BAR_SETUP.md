# 💚 SISTEMA DE BARRA DE VIDA - Inimigos

## 📋 O QUE FOI CRIADO

### **Scripts:**
1. ✅ **`HealthBar.cs`** - Script da barra de vida (vai no Canvas)
2. ✅ **`HealthBarManager.cs`** - Gerenciador global (liga/desliga todas as barras)
3. ✅ **`EnemyHealth.cs`** - Atualizado para integrar com a barra
4. ✅ **`EnemySpawner.cs`** - Atualizado para aplicar configurações ao spawnar

---

## 🎯 CONFIGURAÇÃO PASSO A PASSO

### **PARTE 1: Criar a UI da Barra de Vida**

#### **Passo 1.1: Criar Canvas no Enemy Prefab**

1. Abra o prefab **Enemy** (duplo clique em `Assets/Prefabs/Enemy.prefab`)
2. Clique com botão direito no **Enemy** → **UI → Canvas**
3. Renomeie para **"HealthBarCanvas"**
4. Configure o Canvas:
   ```
   Canvas
   ├── Render Mode: World Space ⭐ IMPORTANTE
   ├── Dynamic Pixels Per Unit: 10
   └── Sorting Layer: Default
   ```
5. Configure o **RectTransform** do Canvas:
   ```
   Width: 1
   Height: 0.2
   Pos X: 0
   Pos Y: 2.5 (acima do inimigo)
   Pos Z: 0
   Scale: 0.01, 0.01, 0.01
   ```

#### **Passo 1.2: Criar o Background**

1. Clique direito no **HealthBarCanvas** → **UI → Image**
2. Renomeie para **"Background"**
3. Configure:
   - Color: Preto com transparência (R:0, G:0, B:0, A:180)
   - RectTransform: Anchor = Stretch/Stretch
   - Left: 0, Right: 0, Top: 0, Bottom: 0

#### **Passo 1.3: Criar o Slider (Barra)**

1. Clique direito no **HealthBarCanvas** → **UI → Slider**
2. Renomeie para **"HealthSlider"**
3. Configure o **Slider** (Component):
   - Min Value: 0
   - Max Value: 1
   - Value: 1 (cheio)
   - Transition: None
4. Configure o **RectTransform**:
   - Anchor: Stretch/Stretch
   - Left: 5, Right: 5, Top: 5, Bottom: 5

#### **Passo 1.4: Configurar Fill (Preenchimento)**

1. Expanda **HealthSlider** na Hierarchy:
   ```
   HealthSlider
   ├── Background (delete esse - já temos outro)
   ├── Fill Area
   │   └── Fill ⭐ (este é importante)
   └── Handle Slide Area (delete esse - não precisa)
   ```
2. Delete:
   - **Background** (dentro do Slider)
   - **Handle Slide Area** (não precisamos de handle)

3. Selecione **Fill Area → Fill**
4. Configure a **Image** do Fill:
   - Color: Verde (R:0, G:255, B:0, A:255)
   - Sprite: UI/Sprite (padrão)

#### **Passo 1.5: Adicionar o Script HealthBar**

1. Selecione o **HealthBarCanvas**
2. **Add Component** → **Health Bar**
3. Configure:
   - **Health Slider:** Arraste o **HealthSlider** aqui
   - **Fill Image:** Arraste o **Fill** (Fill Area → Fill) aqui
   - **Full Health Color:** Verde (0, 255, 0)
   - **Mid Health Color:** Amarelo (255, 255, 0)
   - **Low Health Color:** Vermelho (255, 0, 0)
   - **Always Face Camera:** ✅ (checked)
   - **Hide When Full:** ❌ (opcional - marque se quiser)
   - **Hide When Dead:** ✅ (checked)

4. **Add Component** → **Canvas Group** (se não foi adicionado automaticamente)

---

### **PARTE 2: Configurar o Enemy Prefab**

#### **Passo 2.1: Configurar EnemyHealth**

1. Ainda no prefab **Enemy**
2. Selecione o GameObject **Enemy** (raiz)
3. No componente **EnemyHealth**:
   - **Max Health:** 100
   - **Show Health Bar:** ✅ (checked)
   - **Health Bar:** Arraste o **HealthBarCanvas** aqui

4. Salve o prefab (Ctrl+S)

---

### **PARTE 3: Criar o Gerenciador Global**

#### **Passo 3.1: Criar GameObject HealthBarManager**

1. Na Hierarchy (cena principal), clique direito → **Create Empty**
2. Renomeie para **"HealthBarManager"**
3. **Add Component** → **Health Bar Manager**
4. Configure:
   - **Show All Health Bars:** ✅ (checked - mostra por padrão)
   - **Toggle Key:** H (tecla para ligar/desligar)
   - **Show Debug Info:** ✅ (opcional - para ver logs)

---

## 🎮 COMO USAR

### **Durante o Jogo:**

1. **Barras de vida aparecem automaticamente** acima dos inimigos
2. **Pressione H** para ligar/desligar todas as barras de vida
3. As cores mudam automaticamente:
   - 🟢 **Verde:** 75-100% de vida
   - 🟡 **Amarelo:** 25-75% de vida
   - 🔴 **Vermelho:** 0-25% de vida

### **Por Script:**

```csharp
// Pegar o gerenciador
HealthBarManager manager = FindFirstObjectByType<HealthBarManager>();

// Desligar todas as barras
manager.SetAllHealthBarsVisible(false);

// Ligar todas as barras
manager.SetAllHealthBarsVisible(true);

// Alternar
manager.ToggleAllHealthBars();
```

### **Para um inimigo específico:**

```csharp
EnemyHealth enemy = GetComponent<EnemyHealth>();

// Desligar a barra deste inimigo
enemy.SetHealthBarVisible(false);

// Ligar
enemy.SetHealthBarVisible(true);
```

---

## 🎨 PERSONALIZAÇÃO

### **Mudar Cores:**

No **HealthBarCanvas** → **HealthBar (Script)**:
```
Full Health Color: Verde brilhante
Mid Health Color: Laranja
Low Health Color: Vermelho escuro
```

### **Mudar Posição da Barra:**

No **HealthBarCanvas** → **RectTransform**:
```
Pos Y: 3.0 (mais alto)
Pos Y: 2.0 (mais baixo)
Pos Y: 1.5 (bem baixo, quase na cabeça)
```

### **Mudar Tamanho da Barra:**

No **HealthBarCanvas** → **RectTransform**:
```
Width: 1.5 (mais larga)
Width: 0.8 (mais estreita)
Height: 0.3 (mais alta)
Height: 0.15 (mais fina)
```

### **Esconder quando HP está cheio:**

No **HealthBarCanvas** → **HealthBar**:
```
Hide When Full: ✅ (checked)
```
A barra só aparece quando o inimigo tomar dano.

---

## 🎨 HIERARQUIA FINAL

### **Enemy Prefab:**
```
Enemy
├── Capsule Collider
├── NavMeshAgent
├── EnemyAI
├── EnemyHealth ⭐
│   ├── Max Health: 100
│   ├── Show Health Bar: true ✅
│   └── Health Bar: HealthBarCanvas
└── HealthBarCanvas ⭐ (Canvas - World Space)
    ├── HealthBar (Script)
    ├── Canvas Group
    ├── Background (Image - preta)
    └── HealthSlider (Slider)
        └── Fill Area
            └── Fill (Image - verde) ⭐
```

### **Cena:**
```
Scene
├── Player
├── MapGenerator
├── EnemySpawner
└── HealthBarManager ⭐ (novo)
    └── HealthBarManager (Script)
```

---

## 🐛 TROUBLESHOOTING

### **❌ Barra não aparece**
**Causas:**
- Canvas não está em World Space
- HealthBar não está atribuído no EnemyHealth
- Show Health Bar está desmarcado

**Solução:**
1. Verifique Canvas → Render Mode = **World Space**
2. Arraste HealthBarCanvas para EnemyHealth → Health Bar
3. Marque Show Health Bar

---

### **❌ Barra muito grande/pequena**
**Solução:**
Ajuste o **Scale** do Canvas:
- Muito grande: Scale = 0.005, 0.005, 0.005
- Muito pequena: Scale = 0.02, 0.02, 0.02
- Padrão: Scale = 0.01, 0.01, 0.01

---

### **❌ Barra não olha para a câmera**
**Solução:**
1. No HealthBar script, marque **Always Face Camera**
2. Certifique-se que tem uma Main Camera na cena

---

### **❌ Barra não muda de cor**
**Solução:**
1. Certifique-se que **Fill Image** está atribuído
2. Verifique as cores em Full/Mid/Low Health Color
3. O Fill precisa ser um Image component

---

### **❌ Tecla H não funciona**
**Solução:**
1. Verifique se o HealthBarManager está na cena
2. Mude a Toggle Key para outra tecla (ex: KeyCode.T)

---

## ✅ CHECKLIST DE CONFIGURAÇÃO

### **Enemy Prefab:**
- [ ] Canvas criado (World Space)
- [ ] Canvas Scale = 0.01, 0.01, 0.01
- [ ] Canvas Pos Y = 2.5
- [ ] Background (Image preta)
- [ ] HealthSlider criado
- [ ] Fill configurado (verde)
- [ ] HealthBar script adicionado ao Canvas
- [ ] Health Slider atribuído
- [ ] Fill Image atribuído
- [ ] EnemyHealth → Health Bar atribuído
- [ ] EnemyHealth → Show Health Bar ✅

### **Cena:**
- [ ] HealthBarManager GameObject criado
- [ ] HealthBarManager script adicionado
- [ ] Show All Health Bars ✅
- [ ] Toggle Key configurado (H)

### **Teste:**
- [ ] Play no jogo
- [ ] Inimigos spawnam com barra verde
- [ ] Atacar inimigo muda a barra
- [ ] Cor muda (verde → amarelo → vermelho)
- [ ] Pressionar H desliga/liga barras

---

## 📊 CONFIGURAÇÕES OPCIONAIS

### **Estilo Minimalista:**
```
Hide When Full: ✅
Background: Transparente (A:0)
Fill: Sem borda
```

### **Estilo Destacado:**
```
Background: Preto sólido (A:255)
Add Component: Outline (borda)
Canvas Scale: 0.015 (maior)
```

### **Estilo Arcade:**
```
Full Health: Verde neon (0, 255, 100)
Mid Health: Amarelo neon (255, 255, 0)
Low Health: Vermelho neon (255, 0, 100)
Background: Preto com borda
```

---

## 🎯 FUNCIONALIDADES

✅ **Barras aparecem automaticamente** nos inimigos
✅ **Cores mudam dinamicamente** baseado no HP
✅ **Sempre olham para a câmera** (billboard)
✅ **Podem ser ligadas/desligadas globalmente** (tecla H)
✅ **Podem ser ligadas/desligadas individualmente**
✅ **Esconde quando morrem** (opcional)
✅ **Esconde quando HP está cheio** (opcional)
✅ **Integração automática** com novos inimigos spawnados

---

Divirta-se! 💚🎮
