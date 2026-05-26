# 🃏 AR Cards — Realidade Aumentada v1 (Web)

**Tecnologia:** A-Frame 1.4 + AR.js (NFT + Marker tracking)  
**Plataforma:** Browser Web (Chrome / Firefox / Safari iOS)

---

## Estrutura do Projeto

```
ar-cards/
├── index.html              ← Aplicação AR principal
├── marker-generator.html   ← Ferramenta para gerar os .patt
├── README.md
└── markers/
    ├── pattern-9.patt      ← 9 de Copas  → Cubo laranja
    ├── pattern-a.patt      ← Ás de Espadas → Esfera azul
    ├── pattern-2.patt      ← 2 de Copas  → Cilindro verde
    ├── pattern-q.patt      ← Q de Espadas → Toroide roxo
    └── pattern-joker.patt  ← Joker        → Cone amarelo
```

---

## Como Instalar e Correr

### 1. Gerar os ficheiros .patt
Abre `marker-generator.html` no browser e:
- Para cada carta, carrega a imagem correspondente (9.jpg, a.jpg, etc.)
- Clica em "Gerar pattern-X.patt" e guarda o ficheiro na pasta `markers/`

**OU** usa o gerador online oficial:  
https://jeromeetienne.github.io/AR.js/three.js/examples/marker-training/examples/generator.html

### 2. Servir o projeto localmente
A câmera do browser só funciona via HTTPS ou localhost.

```bash
# Opção A — Node.js
npx serve .

# Opção B — Python
python -m http.server 8080

# Opção C — VS Code
# Instala "Live Server" extension e clica "Go Live"
```

### 3. Abrir no browser
```
http://localhost:8080/index.html
```
Permite o acesso à câmera quando pedido.

---

## Markers e Objetos 3D

| Carta | Ficheiro | Objeto 3D | Cor | Animação base |
|-------|----------|-----------|-----|---------------|
| 9 ♥   | pattern-9.patt | Cubo | Laranja | Rotação Y contínua |
| A ♠   | pattern-a.patt | Esfera | Azul | Pulsar + rotação |
| 2 ♥   | pattern-2.patt | Cilindro | Verde | Balanço + rotação |
| Q ♠   | pattern-q.patt | Toroide | Roxo | Dupla rotação |
| 🃏    | pattern-joker.patt | Cone | Amarelo | Salto + giro |

---

## Interações do Utilizador

| Botão | Tecla | Ação |
|-------|-------|------|
| ⬆ **Saltar** | `Space` | Os objetos 3D saltam (animação de Y) |
| 🔄 **Rodar** | `R` | Ativa/desativa rotação acelerada |
| ⊞ **Escalar** | `S` | Aumenta/reduz o tamanho dos objetos |
| 🎨 **Cor** | `C` | Altera a cor dos objetos (4 variações) |
| ℹ **Info** | `I` | Painel com informação da carta detetada |

---

## Multi-marker (deteção simultânea)
A aplicação suporta deteção simultânea de todos os 5 markers. Coloca várias cartas no campo de visão da câmera em simultâneo — cada uma mostra o seu objeto 3D independentemente.

---

## Notas Técnicas
- Requer câmera (HTTPS ou localhost)
- Funciona em iOS Safari ≥ 11 e Chrome/Firefox desktop
- Os markers devem ter boa iluminação e não estar obstruídos
- Distância ideal da câmera ao marker: 20–60 cm
