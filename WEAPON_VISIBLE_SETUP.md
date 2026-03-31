# 🔨 CONFIGURAÇÃO DE ARMA VISÍVEL - Picareta

## 📋 ESTRUTURA RECOMENDADA

```
Player
├── Main Camera
└── WeaponHolder (posição: 0.6, -0.4, 0.5)
    └── Pickaxe (GameObject principal)
        ├── PickaxeWeapon (script)
        ├── VisualModel (modelo 3D)
        │   └── Cube ou seu modelo 3D
        └── AttackOrigin (Empty - ponto de ataque) ⭐
```

---

## 🎯 PASSO A PASSO

### **1. Criar a Estrutura de Pastas**

Na pasta `Assets/`, organize assim:
```
Assets/
├── Models/
│   └── Weapons/
│       └── Pickaxe.fbx (seu modelo 3D)
├── Prefabs/
│   ├── Player.prefab
│   └── Weapons/
│       └── Pickaxe.prefab
└── Scripts/
    └── PickaxeWeapon.cs (já existe)
```

---

### **2. Configurar o GameObject Pickaxe**

#### **2.1: Estrutura Base**
1. Selecione `Player → WeaponHolder → Pickaxe`
2. Configure a Transform:
   - Position: (0, 0, 0)
   - Rotation: (0, 0, 0)
   - Scale: (1, 1, 1)

#### **2.2: Criar Modelo Visual (Temporário - Cube)**
1. Clique com botão direito em **Pickaxe** → **3D Object → Cube**
2. Renomeie para **"VisualModel"**
3. Configure:
   - Position: (0, 0, 0.5) - fica na frente
   - Rotation: (0, 45, 0) - rotação diagonal
   - Scale: (0.1, 0.1, 0.6) - formato de picareta
4. (Opcional) Adicione um Material para mudar a cor

#### **2.3: Criar Attack Origin**
1. Clique com botão direito em **Pickaxe** → **Create Empty**
2. Renomeie para **"AttackOrigin"**
3. Configure:
   - Position: (0, 0, 1.2) - na ponta da picareta
   - Rotation: (0, 0, 0)
   - Scale: (1, 1, 1)

Este será o ponto de onde sai o ataque!

---

### **3. Configurar o Script PickaxeWeapon**

1. Selecione o GameObject **Pickaxe** (o pai)
2. No Inspector, no script **PickaxeWeapon**:
   - **Origin:** Arraste **AttackOrigin** aqui ⭐
   - Range: 2.5
   - Damage: 25
   - Hit Mask: Everything (ou só Enemy)
   - Hit Sphere Radius: 0.2

---

### **4. Posicionar Arma na Visão do Jogador**

Para a arma aparecer na frente da câmera (estilo FPS):

#### **4.1: Ajustar WeaponHolder**
1. Selecione **Player → WeaponHolder**
2. Configure:
   - Position: (0.3, -0.3, 0.6)
     - X: 0.3 = direita (mão direita)
     - Y: -0.3 = abaixo (não bloqueia visão)
     - Z: 0.6 = à frente da câmera
   - Rotation: (0, 0, 0)
   - Scale: (1, 1, 1)

#### **4.2: Ajustar Pickaxe Visual**
Teste e ajuste a posição para ficar confortável na tela.

---

## 🎨 USANDO MODELO 3D REAL

Se você tiver um modelo 3D de picareta (.fbx, .obj):

### **Opção A: Importar Modelo**

1. **Importar:**
   - Arraste seu modelo 3D para `Assets/Models/Weapons/`
   - Selecione o modelo no Project
   - Configure Import Settings:
     - Scale Factor: 1 (ou ajuste conforme necessário)
     - Generate Colliders: ❌ (não precisa)
     - Apply

2. **Substituir Cube:**
   - Delete o **VisualModel** (Cube temporário)
   - Arraste o modelo 3D para dentro do **Pickaxe**
   - Renomeie para **VisualModel**
   - Ajuste Position/Rotation/Scale

3. **Ajustar AttackOrigin:**
   - Mova **AttackOrigin** para a **ponta do modelo 3D**
   - Use o Gizmo para visualizar onde o ataque sai

### **Opção B: Asset da Unity Asset Store**

1. Baixe um pacote de armas medievais/ferramentas
2. Importe no projeto
3. Substitua o VisualModel pelo modelo importado

---

## 🔧 CONFIGURAÇÃO AVANÇADA

### **Múltiplos Pontos de Ataque**

Se quiser ataques mais realistas:

```
Pickaxe
├── PickaxeWeapon (script)
├── VisualModel
├── AttackOrigin_Tip (ponta)
└── AttackOrigin_Side (lateral)
```

E alterne entre eles em diferentes ataques.

### **Animação da Arma**

Para adicionar balanço ao atacar:

1. Adicione **Animator** ao Pickaxe
2. Crie animações de:
   - Idle (parado)
   - Attack (balanço)
   - Hit (impacto)
3. No script, dispare a animação:

```csharp
Animator animator;

void Awake() {
    animator = GetComponent<Animator>();
}

public override void Use() {
    if (!CanUse()) return;
    MarkUsed();
    
    // Anima o ataque
    animator?.SetTrigger("Attack");
    
    // ... resto do código
}
```

---

## 🎯 DIFERENÇAS: Camera vs AttackOrigin

### **Camera Origin (Opção 1):**
```
✅ Ataque sempre mira para o centro da tela
✅ Mais preciso para FPS
✅ Não depende de posição da arma
❌ Menos realista visualmente
```

### **AttackOrigin (Opção 2):**
```
✅ Ataque sai da arma visível
✅ Mais realista
✅ Pode ter múltiplos pontos de ataque
❌ Precisa ajustar com animações
❌ Pode errar se a arma está longe do centro
```

---

## 🐛 TROUBLESHOOTING

### **Arma não aparece na tela**
- Ajuste a posição do WeaponHolder
- Verifique se a câmera está vendo (Z > 0.3)
- Ajuste o tamanho do modelo

### **Ataque não acerta nada**
- Verifique se AttackOrigin está na ponta da arma
- Aumente o Range
- Aumente o Hit Sphere Radius
- Verifique o Hit Mask

### **Arma está torta/estranha**
- Ajuste a Rotation do VisualModel
- Alguns modelos 3D vêm rotacionados (ajuste -90° em X)

### **Gizmo não aparece**
- Selecione o Pickaxe
- No Scene view, ative Gizmos (botão no topo)
- O Gizmo vermelho mostra direção do ataque

---

## 📊 COMPARAÇÃO FINAL

| Aspecto | Camera Origin | AttackOrigin |
|---------|--------------|--------------|
| Precisão | ⭐⭐⭐⭐⭐ | ⭐⭐⭐ |
| Realismo | ⭐⭐ | ⭐⭐⭐⭐⭐ |
| Facilidade | ⭐⭐⭐⭐⭐ | ⭐⭐⭐ |
| Performance | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐⭐ |
| Animação | ⭐⭐ | ⭐⭐⭐⭐⭐ |

---

## ✅ CHECKLIST

- [ ] WeaponHolder posicionado (0.3, -0.3, 0.6)
- [ ] VisualModel criado (Cube ou modelo 3D)
- [ ] AttackOrigin criado na ponta da arma
- [ ] AttackOrigin atribuído ao campo Origin do script
- [ ] Range e Damage configurados
- [ ] Hit Mask configurado
- [ ] Testado no Play mode
- [ ] Gizmo visível e correto

---

Boa sorte! 🔨⚔️
