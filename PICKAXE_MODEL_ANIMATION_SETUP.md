# 🔨 Tutorial: Configurar Modelo Picareta.fbx e Animação de Ataque

Este tutorial mostra como usar o modelo 3D `Picareta.fbx` como arma funcional e adicionar uma animação de ataque.

---

## 📋 PARTE 1: Configurar o Modelo FBX

### Passo 1: Configurar Import Settings do Picareta.fbx

1. **No Unity, selecione** `Assets/Items/Picareta.fbx` no Project Window
2. **No Inspector, configure:**

   **Tab Rig:**
   - Animation Type: `None` (se for usar como item estático)
   - OU `Generic` (se quiser animar a picareta)
   
   **Tab Animation (se existir):**
   - Import Animation: ✅ (marque se o .fbx tiver animações)
   - Animation Clips: verifique se tem clips de animação
   
   **Tab Model:**
   - Scale Factor: `1` (ou ajuste conforme necessário)
   - Mesh Compression: `Off` (para melhor qualidade)
   - Read/Write Enabled: ✅ (necessário para alguns efeitos)
   - Generate Colliders: ❌ (vamos criar manualmente)
   
   **Tab Materials:**
   - Material Creation Mode: `Import via MaterialDescription (Recommended)`
   - Location: `Use External Materials (Legacy)`

3. **Clique em `Apply`** no fundo do Inspector

---

## 🎯 PARTE 2: Criar o Prefab da Picareta

### Passo 2: Criar a Hierarquia

1. **No Hierarchy**, crie esta estrutura:
   ```
   Pickaxe (GameObject vazio)
   ├── PickaxeModel (arraste Picareta.fbx aqui)
   ├── AttackOrigin (GameObject vazio)
   └── (Opcional) VFX/Sounds
   ```

2. **Configurar cada GameObject:**

   **A) Pickaxe (Root):**
   - Adicione Component: `PickaxeWeapon` (script)
   - Adicione Component: `Animator` (se for usar animação)
   
   **B) PickaxeModel:**
   - Arraste `Picareta.fbx` da pasta Items para dentro de `Pickaxe`
   - Renomeie para `PickaxeModel`
   - Ajuste Position/Rotation/Scale conforme necessário:
     - Position: `(0, 0, 0)`
     - Rotation: ajuste até ficar na posição correta
     - Scale: `(1, 1, 1)` ou menor se estiver muito grande
   
   **C) AttackOrigin:**
   - No Hierarchy, clique direito em `Pickaxe` → Create Empty
   - Renomeie para `AttackOrigin`
   - Posicione na **ponta/cabeça da picareta** (onde o hit deve detectar)
   - Position aproximada: `(0, 0, 0.5)` (ajuste conforme seu modelo)
   - Use a ferramenta de gizmo para visualizar onde está o origem

### Passo 3: Configurar o Script PickaxeWeapon

1. **Selecione o GameObject `Pickaxe` (root)**
2. **No Inspector, configure o script `PickaxeWeapon`:**

   ```
   Pickaxe Settings:
   - Origin: Arraste o GameObject "AttackOrigin" aqui
   - Range: 2.5
   - Damage: 25
   - Hit Mask: Selecione a layer "Enemy" (ou "Default")
   - Hit Sphere Radius: 0.2
   
   Visual Feedback:
   - Use Animation: ✅ (marque para ativar animação)
   - Attack Trigger: "Attack"
   
   Weapon (classe base):
   - Weapon Name: "Pickaxe"
   - Cooldown: 0.6
   ```

### Passo 4: Salvar como Prefab

1. **Arraste o GameObject `Pickaxe`** da Hierarchy para a pasta `Assets/Prefabs/`
2. **Renomeie** o prefab para `Pickaxe` (se necessário)
3. **Delete** o GameObject Pickaxe da Hierarchy (vamos usar no Player)

---

## 🎬 PARTE 3: Criar Animação de Ataque

### Opção A: Criar Animação Manualmente (Sem Animation Clip)

Se o seu `Picareta.fbx` **NÃO tem animação**, vamos criar:

#### Passo 5A: Criar Animation Clip

1. **No Project Window**, crie uma pasta: `Assets/Animations/Pickaxe/`

2. **Clique direito na pasta** → Create → Animation
   - Nome: `Pickaxe_Attack`

3. **Abra a Animation Window:**
   - Menu: `Window` → `Animation` → `Animation`

4. **Selecione o prefab `Pickaxe`** (ou crie temporariamente na cena)

5. **Clique em `Create`** na Animation Window
   - Selecione `Pickaxe_Attack.anim` que criamos

#### Passo 6A: Animar a Picareta

Vamos criar uma animação simples de ataque (0.6 segundos):

1. **Na Animation Window:**
   - Duração: `0:36` (0.6 segundos a 60fps)

2. **Adicione propriedades para animar:**
   - Clique em `Add Property`
   - Selecione `PickaxeModel` → `Transform` → `Position`
   - Selecione `PickaxeModel` → `Transform` → `Rotation`

3. **Crie os keyframes:**

   **Frame 0:00 (início):**
   - Position: `(0, 0, 0)` - posição normal
   - Rotation: `(0, 0, 0)` - rotação normal
   
   **Frame 0:10 (prepare):**
   - Position: `(-0.1, 0.1, -0.1)` - recua para trás
   - Rotation: `(30, 0, 0)` - inclina para trás
   
   **Frame 0:20 (impacto):**
   - Position: `(0.1, -0.2, 0.3)` - avança forte
   - Rotation: `(-45, 0, 0)` - inclina para frente
   
   **Frame 0:36 (fim):**
   - Position: `(0, 0, 0)` - volta ao normal
   - Rotation: `(0, 0, 0)` - volta ao normal

4. **Ajuste a curva:**
   - Selecione todos os keyframes
   - Clique direito → `Both Tangents` → `Auto`

#### Passo 7A: Criar Animator Controller

1. **Na pasta `Assets/Animations/Pickaxe/`:**
   - Clique direito → Create → Animator Controller
   - Nome: `Pickaxe_Animator`

2. **Abra o Animator:**
   - Duplo clique em `Pickaxe_Animator`

3. **Configure os States:**

   **State: Idle**
   - Já existe por padrão (Entry → Idle)
   - Clique direito em `Idle` → Set as Layer Default State
   
   **State: Attack**
   - Clique direito no grid → Create State → Empty
   - Nome: `Attack`
   - Arraste `Pickaxe_Attack.anim` para o campo Motion

4. **Criar Transitions:**

   **De Idle para Attack:**
   - Clique direito em `Idle` → Make Transition → clique em `Attack`
   - Selecione a transition (linha branca)
   - No Inspector:
     - Has Exit Time: ❌ (desmarcado)
     - Transition Duration: `0`
   
   **De Attack para Idle:**
   - Clique direito em `Attack` → Make Transition → clique em `Idle`
   - No Inspector:
     - Has Exit Time: ✅ (marcado)
     - Exit Time: `1`
     - Transition Duration: `0.1`

5. **Criar Parameter:**

   - Na aba `Parameters` (canto esquerdo superior)
   - Clique em `+` → Trigger
   - Nome: `Attack` (mesmo nome que está no script)

6. **Adicionar Condition:**

   - Selecione a transition `Idle → Attack`
   - Em `Conditions`, clique em `+`
   - Selecione: `Attack` (o trigger que criamos)

#### Passo 8A: Aplicar Animator ao Prefab

1. **Selecione o prefab `Pickaxe`**
2. **No componente `Animator`:**
   - Controller: Arraste `Pickaxe_Animator` aqui
   - Avatar: None
   - Apply Root Motion: ❌
3. **Save o prefab**

---

### Opção B: Usar Animação do FBX (Se já tiver)

Se o `Picareta.fbx` **JÁ tem animações** embutidas:

#### Passo 5B: Extrair Animation Clips

1. **Selecione `Picareta.fbx`** no Project
2. **No Inspector, aba `Animation`:**
   - Veja quais clips existem
   - Se tiver um clip de ataque, anote o nome

3. **Se precisar editar o clip:**
   - Clique em `Clips` para expandir
   - Configure Start/End frames
   - Configure Loop Time (❌ para ataque)
   - Clique `Apply`

#### Passo 6B: Criar Animator (igual ao 7A acima)

- Use o clip de animação do FBX no state Attack
- Siga os mesmos passos do Passo 7A

---

## 🎮 PARTE 4: Integrar no Player

### Passo 9: Adicionar ao Player

1. **Selecione o GameObject `Player`** na Hierarchy

2. **Verifique a hierarquia do Player:**
   ```
   Player
   ├── Camera Holder
   │   └── Main Camera
   │       └── WeaponHolder (aqui vai a picareta)
   └── (outros componentes)
   ```

3. **Se não tiver `WeaponHolder`:**
   - Selecione `Main Camera`
   - Clique direito → Create Empty
   - Renomeie para `WeaponHolder`
   - Position: `(0, 0, 0)` (relative to Camera)

4. **Arraste o prefab `Pickaxe`** para dentro de `WeaponHolder`

5. **Ajuste a posição da picareta:**
   - Use o componente `WeaponPositioner` (se tiver)
   - OU ajuste manualmente:
     - Position: `(0.3, -0.3, 0.6)` - canto inferior direito da tela
     - Rotation: `(0, 0, 0)` ou ajuste conforme necessário
     - Scale: `(1, 1, 1)` ou menor se estiver grande

### Passo 10: Configurar PlayerCombat

1. **Selecione o GameObject `Player`**
2. **No componente `PlayerCombat`:**
   - Current Weapon: Arraste o GameObject `Pickaxe` (filho da camera) aqui

### Passo 11: Testar

1. **Play no Unity**
2. **Pressione o botão de ataque** (Mouse esquerdo por padrão)
3. **Verifique:**
   - ✅ Picareta aparece na tela
   - ✅ Animação de ataque executa
   - ✅ Consegue acertar inimigos
   - ✅ Debug line vermelha aparece (se Gizmos estiver ligado)

---

## 🎨 PARTE 5: Melhorias Visuais (Opcional)

### Adicionar Efeitos de Partículas

1. **No GameObject `Pickaxe`**, adicione:
   - Clique direito → Effects → Particle System
   - Renomeie para `HitEffect`
   - Configure:
     - Play On Awake: ❌
     - Duration: 0.2
     - Start Lifetime: 0.1-0.3
     - Start Speed: 2-5
     - Emission: 10-20 particles
     - Shape: Sphere, Radius: 0.2

2. **Modificar PickaxeWeapon.cs** para ativar o efeito:

```csharp
[Header("Visual Effects")]
public ParticleSystem hitEffect;

// No método Use(), após detectar hit:
if (Physics.SphereCast(...))
{
    IDamageable damageable = hit.collider.GetComponent<IDamageable>();
    if (damageable != null)
    {
        damageable.TakeDamage(damage);
        
        // Toca efeito visual
        if (hitEffect != null)
        {
            hitEffect.transform.position = hit.point;
            hitEffect.Play();
        }
    }
}
```

### Adicionar Som de Ataque

1. **Crie uma pasta:** `Assets/Audio/Weapons/`

2. **Adicione os sons:**
   - `pickaxe_swing.wav` - som do movimento
   - `pickaxe_hit.wav` - som do impacto

3. **No GameObject `Pickaxe`:**
   - Add Component → Audio Source
   - Configure:
     - Play On Awake: ❌
     - Spatial Blend: 0 (2D)

4. **Modificar PickaxeWeapon.cs:**

```csharp
[Header("Audio")]
public AudioSource audioSource;
public AudioClip swingSound;
public AudioClip hitSound;

// No método Use():
public override void Use()
{
    if (!CanUse()) return;
    MarkUsed();
    
    // Som de swing
    if (audioSource != null && swingSound != null)
    {
        audioSource.PlayOneShot(swingSound);
    }
    
    // ... resto do código de detecção
    
    if (Physics.SphereCast(...))
    {
        // Som de hit
        if (audioSource != null && hitSound != null)
        {
            audioSource.PlayOneShot(hitSound);
        }
        
        // ... aplicar dano
    }
}
```

---

## 🐛 Troubleshooting

### Problema: Picareta não aparece na tela

**Solução:**
- Verifique se o modelo está dentro da Main Camera
- Ajuste a posição Z para mais perto (ex: 0.6)
- Verifique se o MeshRenderer está ativo

### Problema: Animação não toca

**Solução:**
- Verifique se `useAnimation = true` no PickaxeWeapon
- Confirme que o Animator Controller está atribuído
- Verifique se o parameter "Attack" existe e é um Trigger
- No Animator Window, veja se a transition tem o condition correto

### Problema: Não acerta inimigos

**Solução:**
- Verifique se o AttackOrigin está na ponta da picareta
- Aumente o Range e Hit Sphere Radius para testar
- Verifique se a Layer Mask inclui "Enemy"
- No Scene View, ative Gizmos para ver a linha vermelha de debug

### Problema: Picareta muito grande/pequena

**Solução:**
- Ajuste o Scale do PickaxeModel (ex: 0.5 para metade do tamanho)
- OU no Picareta.fbx, altere Scale Factor nas Import Settings

### Problema: Animação muito rápida/lenta

**Solução:**
- Na Animation Window, ajuste a duração do clip
- Ajuste o Cooldown no script para corresponder
- No Animator, ajuste Speed do state Attack (1 = normal, 2 = 2x mais rápido)

---

## 📚 Estrutura Final

```
Assets/
├── Items/
│   └── Picareta.fbx
├── Prefabs/
│   └── Pickaxe.prefab
├── Animations/
│   └── Pickaxe/
│       ├── Pickaxe_Attack.anim
│       └── Pickaxe_Animator.controller
├── Scripts/
│   ├── Weapon.cs
│   ├── PickaxeWeapon.cs
│   └── PlayerCombat.cs
└── (Audio/VFX opcionais)
```

## ✅ Checklist Final

- [ ] Picareta.fbx configurado corretamente
- [ ] Prefab Pickaxe criado com hierarquia correta
- [ ] AttackOrigin posicionado na ponta da picareta
- [ ] PickaxeWeapon configurado (origin, range, damage, mask)
- [ ] Animation clip Pickaxe_Attack criada
- [ ] Animator Controller configurado com states e transitions
- [ ] Parameter "Attack" (Trigger) criado
- [ ] Animator atribuído ao prefab Pickaxe
- [ ] Pickaxe adicionado como filho da Main Camera
- [ ] PlayerCombat referenciando a picareta
- [ ] Testado no Play Mode - animação funciona
- [ ] Testado no Play Mode - acerta inimigos

---

🎉 **Pronto!** Agora você tem uma picareta 3D funcional com animação de ataque!
