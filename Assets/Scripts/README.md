# 🔮 AR Unity — Guia de Configuração Completo

## 📁 Estrutura dos Scripts

```
AR_Unity_Scripts/
├── Core/
│   ├── ARManager.cs             ← Gestão central (singleton)
│   ├── ARObject3D.cs            ← Base de cada objeto 3D
│   └── WebGLBridge.cs           ← Ponte Unity ↔ Browser (WebGL)
├── Markers/
│   ├── MarkerEventHandler.cs    ← Deteção de cada marker
│   └── MultiTargetManager.cs    ← Deteção simultânea de markers
├── Animation/
│   └── ObjectAnimationController.cs  ← Controlo de animações avançado
├── UI/
│   └── ARUIManager.cs           ← Interface de utilizador
└── Interaction/
    └── TouchInteractionManager.cs    ← Gestos (toque/rato)
```

---

## 🚀 Passo a Passo — Configuração no Unity

### PRÉ-REQUISITOS

- Unity **2022.3 LTS** ou superior
- **Vuforia Engine** instalado (Package Manager → Add → "com.ptc.vuforia.engine")
- **TextMeshPro** instalado (já incluído no Unity)
- Conta em [developer.vuforia.com](https://developer.vuforia.com) (gratuita)
- Modelos 3D da tarefa nº3 (`.fbx`, `.obj`, ou `.glb`)

---

### PASSO 1 — Criar o Projeto

1. Unity Hub → **New Project** → Template: **3D (URP)** ou **3D Core**
2. Nome sugerido: `AR_TP4`
3. Abrir o projeto

---

### PASSO 2 — Instalar o Vuforia

1. **Window → Package Manager**
2. Clica `+` → **Add package by name**
3. Escreve: `com.ptc.vuforia.engine`
4. **Install** e aguarda

---

### PASSO 3 — Configurar a Licença Vuforia

1. Vai a [developer.vuforia.com/license-manager](https://developer.vuforia.com/license-manager)
2. **Get Development Key** (gratuito)
3. Copia a License Key
4. No Unity: **Edit → Project Settings → Vuforia Configuration**
5. Cola a chave no campo **App License Key**

---

### PASSO 4 — Criar a Database de Markers

1. Em [developer.vuforia.com/target-manager](https://developer.vuforia.com/target-manager):
   - **Add Database** → Nome: `AR_TP4_DB` → Type: **Device**
   - Para cada elemento do grupo:
     - **Add Target** → Type: **Image**
     - Upload de uma imagem com bom contraste (ex: foto, logo, padrão)
     - **Width**: 0.1 (metros)
     - Aguardar Rating ≥ 3 estrelas
2. **Download Database (All)** → Formato: **Unity Editor**
3. No Unity: duplo clique no `.unitypackage` → **Import**

---

### PASSO 5 — Montar a Cena

#### 5a. Câmera AR
1. Apaga a Main Camera padrão
2. **GameObject → Vuforia Engine → AR Camera**
3. Seleciona a AR Camera → Inspector → **Open Vuforia Configuration**
4. Confirma que a licença está correta

#### 5b. Adicionar ImageTargets (um por elemento do grupo)
Para cada marker:
1. **GameObject → Vuforia Engine → Image Target**
2. No Inspector do ImageTarget:
   - **Type**: From Database
   - **Database**: AR_TP4_DB
   - **Image Target**: escolhe o teu marker
3. Renomeia o GameObject para algo claro (ex: `ImageTarget_Marker_Ana`)

#### 5c. Adicionar o Modelo 3D
1. Arrastar o modelo `.fbx`/`.obj` para dentro do ImageTarget (como filho)
2. Ajustar posição: Y deve estar ligeiramente acima de 0 (ex: Y = 0.05)
3. Ajustar escala conforme necessário
4. Adicionar componente **ARObject3D** ao objeto raiz do modelo:
   - `objectName` = nome do objeto
   - `objectDescription` = descrição para o relatório
   - `autoRotate` = true (opcional, fica a rodar automaticamente)
   - `dragMode` = `Move` se quiseres arrastar a posição do objeto no marcador
   - `interactionCamera` = AR Camera, se quiseres forçar a câmara usada no drag

#### 5d. Animações
Se o teu modelo tem animações:
1. Seleciona o modelo → **Animations** na importação → configura clips
2. Adiciona um **Animator Controller** (Create → Animator Controller)
3. No Animator Controller, cria os estados e os parâmetros:
   - Trigger: `Idle`
   - Trigger: `Interact`
4. Arrasta o Animator Controller para o componente Animator do modelo
5. Adiciona **ObjectAnimationController** ao modelo

---

### PASSO 6 — Adicionar Scripts de Gestão

1. Cria um GameObject vazio: **GameObject → Create Empty** → nome: `ARManager`
2. Adiciona o script **ARManager** a este GameObject
3. No Inspector, arrasta todos os ImageTargets para a lista `imageTargets`

4. Cria outro GameObject vazio: `MultiTargetManager`
5. Adiciona o script **MultiTargetManager**
6. Configura os `combos` (opcional):
   - Em `Required Markers`: nomes dos ImageTargets que têm de estar visíveis
   - Em `Combo Object`: objeto que aparece quando ambos estão visíveis

7. Cria outro GameObject vazio: `InputManager`
8. Adiciona **TouchInteractionManager**
9. Arrasta a AR Camera para o campo `arCamera`

---

### PASSO 7 — Interface UI (Canvas)

1. **GameObject → UI → Canvas**
2. No Canvas: **Render Mode** = **Screen Space - Overlay**
3. Adiciona **ARUIManager** ao Canvas
4. Cria os elementos UI filhos do Canvas:

```
Canvas
├── HUD Panel (GameObject vazio com Image)
│   ├── MarkerCountText (TextMeshPro)
│   └── StatusText (TextMeshPro)
├── Info Panel (Panel)
│   ├── TitleText (TextMeshPro)
│   ├── BodyText (TextMeshPro)
│   └── CloseButton (Button)
├── ObjectControlPanel (Panel)
│   ├── AnimButton1 (Button) — "Animação"
│   ├── AnimButton2 (Button) — "Rodar"
│   ├── AnimButton3 (Button) — "Saltar"
│   └── ResetScaleButton (Button) — "Reset"
└── SplashPanel (Panel com imagem de boas-vindas)
```

5. Arrasta os elementos para os campos do ARUIManager no Inspector
6. Nos botões, liga os eventos `onClick`:
   - AnimButton1 → ARUIManager → `TriggerAnimation1()`
   - AnimButton2 → ARUIManager → `TriggerAnimation2()`
   - AnimButton3 → ARUIManager → `TriggerAnimation3()`
   - CloseButton → ARUIManager → `HideInfoPanel()`

---

### PASSO 8 — Testar no Editor

1. **Play** no Unity
2. A câmera do computador ativa automaticamente
3. Mostra o marker à câmera
4. O objeto 3D deve aparecer animado ✅

---

## 📱 Build v2 — Mobile (Android/iOS)

### Android
1. **File → Build Settings** → seleciona **Android**
2. **Switch Platform**
3. **Player Settings**:
   - Company Name / Product Name
   - Minimum API Level: **24** (Android 7.0)
   - Scripting Backend: **IL2CPP**
   - Target Architecture: **ARM64** (obrigatório para Vuforia)
4. Permissões automáticas do Vuforia (câmera)
5. **Build and Run** com o telemóvel ligado por USB (modo Developer ativo)

### iOS
1. Seleciona **iOS** → Switch Platform
2. Player Settings → Camera Usage Description: "AR Experience"
3. Build → abre no Xcode → assina com Apple ID → Run no dispositivo

---

## 🌐 Build v1 — WebGL

1. **File → Build Settings** → seleciona **WebGL**
2. **Switch Platform**
3. **Player Settings → WebGL**:
   - Compression Format: **Disabled** (para compatibilidade)
   - Memory: **512MB**
4. **Build** → gera uma pasta com `index.html`
5. Para testar localmente, precisas de um servidor HTTP:
   ```bash
   # Com Python (na pasta do build):
   python -m http.server 8080
   # Abre: http://localhost:8080
   ```
6. O browser pede acesso à câmera → **Permitir**

> ⚠️ **NOTA WebGL:** O Vuforia tem suporte WebGL limitado. Para produção web, considera usar **MindAR.js** como alternativa. O WebGLBridge.cs permite integração com JavaScript se necessário.

---

## 🗂 Hierarquia Final da Cena

```
Scene
├── AR Camera (Vuforia)
├── ARManager (vazio) ← ARManager.cs
├── MultiTargetManager (vazio) ← MultiTargetManager.cs
├── InputManager (vazio) ← TouchInteractionManager.cs
├── WebGLBridge (vazio) ← WebGLBridge.cs [opcional]
├── Canvas ← ARUIManager.cs
│   └── [elementos UI...]
├── ImageTarget_Marker_Ana ← MarkerEventHandler.cs
│   └── Modelo3D_Ana ← ARObject3D.cs + ObjectAnimationController.cs (+ dragMode = Move, opcional)
├── ImageTarget_Marker_Bruno ← MarkerEventHandler.cs
│   └── Modelo3D_Bruno ← ARObject3D.cs + ObjectAnimationController.cs (+ dragMode = Move, opcional)
└── ImageTarget_Marker_Carlos ← MarkerEventHandler.cs
   └── Modelo3D_Carlos ← ARObject3D.cs + ObjectAnimationController.cs (+ dragMode = Move, opcional)
```

---

## ✅ Checklist Final

- [ ] Vuforia instalado e licenciado
- [ ] Database com markers criada e importada
- [ ] 1 ImageTarget por elemento do grupo
- [ ] Cada ImageTarget com modelo 3D animado
- [ ] ARManager com todos os targets na lista
- [ ] MultiTargetManager configurado
- [ ] UI funcional (info panel, HUD)
- [ ] Gestos a funcionar (rotar, escalar)
- [ ] Build Android testada no telemóvel
- [ ] Build WebGL acessível num servidor

---

## 🐛 Problemas Comuns

| Problema | Solução |
|----------|---------|
| Câmera não abre | Confirmar permissão de câmera nas definições do telemóvel |
| Marker não reconhece | Rating < 3 estrelas → usar imagem com mais contraste/detalhe |
| Objeto aparece virado | Rodar no eixo X em -90° no Transform |
| Script não compila | Confirmar que TMPro está instalado (Window → TextMeshPro → Import Essentials) |
| WebGL não funciona | Usar servidor HTTP local, não abrir `index.html` diretamente |
| Modelo sem animação | Confirmar que o FBX tem clips de animação e Animator Controller configurado |
