# 🌸 Cozy Greenhouse

Jogo cooperativo online de cultivo e venda de flores, para 1 a 4 jogadores. Cada jogador assume um papel (semeador, regador, colhedor ou vendedor) e a equipe cuida de uma estufa junto: planta, rega, colhe e vende flores para atender pedidos, desbloquear novas espécies e decorar o espaço.

[**▶ Jogue agora**](https://play.unity.com/en/games/80c6eadc-0908-4a49-a119-b3055cef908d/cozygreenhouse) 

![Tela de jogo](docs/jogo.png)

## Sumário

- [Sobre o jogo](#sobre-o-jogo)
- [Como jogar](#como-jogar)
- [Controles](#controles)
- [Tecnologias](#tecnologias)
- [Rodando o projeto localmente](#rodando-o-projeto-localmente)
- [Estrutura do projeto](#estrutura-do-projeto)
- [Como a rede funciona](#como-a-rede-funciona)
- [Créditos](#créditos)

## Sobre o jogo

Não há história linear: a cena é uma estufa cercada de arbustos e árvores, cuidada por uma equipe de gatos. A equipe começa com $20 e três sementes de margarida. Sempre existe um **pedido ativo** (por exemplo, duas margaridas por um bônus de $28). Ao completar o pedido, o grupo recebe o bônus e um novo pedido aparece. O dinheiro vira novos vasos, sementes mais valiosas e decoração.

- **De 1 a 4 jogadores**, online por código de sala. Também há modo offline para um jogador.
- **Economia compartilhada:** dinheiro, sementes, flores e itens desbloqueados pertencem à sala inteira.
- **Papéis cooperativos:** cada papel libera só algumas ações, então o grupo precisa conversar. Os papéis se redistribuem sozinhos quando alguém entra ou sai.
- **PC e celular:** teclado e mouse, controle (gamepad) e touch com joystick virtual.

| Lobby | Sala de espera |
|---|---|
| ![Lobby](docs/lobby.png) | ![Sala](docs/sala.png) |

## Como jogar

1. Na tela inicial, digite seu apelido e o código da sala (todos os amigos usam o mesmo código) e clique em **Entrar na sala**.
2. O anfitrião clica em **Iniciar jogo**.
3. Escolha uma semente na hotbar e **plante** em um canteiro vazio.
4. **Regue** a planta. Ela só começa a crescer depois de regada, e o tempo restante aparece acima do canteiro.
5. Quando estiver pronta, **colha** a flor e **deposite** na caixa de venda para virar dinheiro. A caixa dá prioridade à flor do pedido atual.
6. Use o dinheiro na **loja** (balcão): desbloqueie e compre sementes, vasos e decoração.
7. No **modo construção** (tecla `G`), posicione vasos e decorações. A prévia fica verde quando o local é válido e vermelha quando está ocupado.

### Papéis por número de jogadores

| Jogadores | Jogador 1 | Jogador 2 | Jogador 3 | Jogador 4 |
|---|---|---|---|---|
| 1 | Todas as ações | - | - | - |
| 2 | Semeador e Colhedor | Regador e Vendedor | - | - |
| 3 | Semeador | Regador | Colhedor e Vendedor | - |
| 4 | Semeador | Regador | Colhedor | Vendedor |

O Vendedor também faz as compras na loja. Colocar itens no modo construção é permitido a todos.

### Flores

| Semente | Compra | Desbloqueio | Venda da flor | Crescimento | Suporte |
|---|---|---|---|---|---|
| Margarida | $10 | $0 | $15 | 10 s | Qualquer |
| Tulipa | $14 | $35 | $25 | 12 s | Qualquer |
| Girassol | $16 | $80 | $32 | 14 s | Chão |
| Rosa | $22 | $150 | $45 | 16 s | Vaso pequeno |
| Orquídea | $35 | $300 | $90 | 20 s | Vaso grande |

![Loja da estufa](docs/loja.png)

## Controles

| Ação | Teclado e mouse | Controle | Touch |
|---|---|---|---|
| Mover | `W` `A` `S` `D` ou setas | Analógico esquerdo | Joystick virtual |
| Correr | `Shift` | Gatilho direito ou `X` (oeste) | Joystick no limite |
| Pular | `Espaço` | `A` (sul) | Botão Pular |
| Interagir (plantar, regar, colher, vender, loja) | `E` | `A` (sul) | Botão Usar |
| Remover suporte vazio | `R` | `B` (leste) | Botão de remover |
| Escolher semente | `1` a `9` | - | Toque na hotbar |
| Modo construção | `G` | - | Botão Construir |
| Colocar item | Clique esquerdo | - | Botão Colocar |
| Girar item | `R` | `LB` ou `RB` | Botão Girar |
| Sair da construção | `Esc` ou clique direito | - | - |
| Pausar / fechar loja | `Esc` | - | Botão do menu |

![Controles touch](docs/touch.png)

## Tecnologias

| Componente | Tecnologia |
|---|---|
| Motor | Unity `6000.4.2f1` |
| Linguagem | C# |
| Renderização | Universal Render Pipeline (URP), com shaders de grama próprios |
| Entrada | Input System (novo): teclado, mouse, gamepad e touch no mesmo código |
| Interface | uGUI e TextMeshPro |
| Rede | Photon PUN 2 (Photon Realtime) |

## Rodando o projeto localmente

### Pré-requisitos

- [Git](https://git-scm.com/)
- [Unity Hub](https://unity.com/download) com o editor **Unity 6000.4.2f1** instalado (inclua o módulo **WebGL Build Support** se quiser gerar a versão web)

### Passo a passo

1. No Unity Hub, clique em **Add > Add project from disk** e selecione a pasta clonada.
2. Abra o projeto com a versão `6000.4.2f1`. Na primeira vez, a Unity importa os assets e pode demorar alguns minutos.
3. Abra a cena `Assets/_Project/Scenes/00_Lobby.unity` e clique em **Play**. O projeto já vem com um App ID do Photon configurado em `PhotonServerSettings`, então não é preciso configurar a rede para testar.
4. Para testar com mais de um jogador, gere uma build (**File > Build Settings**) e abra a build junto com o Editor, ou use o jogo publicado. Todos entram com o mesmo código de sala.

> Para usar o **seu próprio App ID**, crie um app do tipo *Realtime* no [painel da Photon](https://dashboard.photonengine.com/) e cole o ID em **Window > Photon Unity Networking > Highlight Server Settings**.

### Modo offline

Abra a cena `01_Estufa` diretamente e clique em **Play**. O jogo entra em modo offline e você controla todos os papéis.

### Gerando a build WebGL

**File > Build Settings > WebGL > Build**. Desmarque **Development Build** para a versão final. O painel de testes (tecla `C`) só funciona no Editor e em builds de desenvolvimento.

## Estrutura do projeto

```text
Assets/_Project/
├── Scenes/            00_Lobby, 01_Estufa
├── Resources/Dados/   Sementes, suportes e decorações (ScriptableObjects)
└── Scripts/
    ├── Economy/       Dinheiro, estoque e pedidos da sala
    ├── Gameplay/      Canteiro, balcão, caixa de venda, itens colocados
    ├── Network/       Lobby, entrada no jogo e catálogo da loja
    ├── Player/        Movimento, interação, papéis e modo construção
    ├── UI/            HUD, loja, menu de pausa e hotbar
    ├── Utils/         Som, câmera, animações de interface e grama
    └── Editor/        Ferramentas que só existem no Editor
```

| Pasta | Principais classes |
|---|---|
| `Economy` | `Economia`, `EstoqueEstufa`, `PedidosEstufa` |
| `Gameplay` | `Canteiro`, `Balcao`, `CaixaVenda`, `ObjetoColocado`, `SementeItem` |
| `Network` | `LobbyManager`, `GameBootstrap`, `CatalogoLoja` |
| `Player` | `PlayerController`, `PlayerInteraction`, `RoleManager`, `ModoConstrucao` |
| `UI` | `HUDManager`, `MenuLoja`, `MenuPausa`, `HotbarSementes` |
| `Utils` | `SomManager`, `CameraFixa`, `Fofura`, `GramaCampo` |

## Como a rede funciona

O **Master Client** da sala é a autoridade do jogo. Os outros jogadores nunca alteram dinheiro, estoque ou o estado de um canteiro diretamente:

```text
Jogador (qualquer cliente) ──RPC de pedido──▶ Master Client ──RPC de estado──▶ Todos atualizam a tela
                                              (valida papel e recursos)
```

- **Estado único:** toda alteração passa pelo Master (`Economia.RPC_Acao`), que confere o papel de quem enviou (`Roles.JogadorPode`) e os recursos antes de publicar.
- **Tempo sincronizado:** o canteiro guarda o horário em que ficará pronto, medido com `PhotonNetwork.Time`, em vez de contar segundos localmente.
- **Entrada no meio da partida:** o estado de cada canteiro é enviado como RPC armazenada, e as antigas são apagadas antes (`PhotonNetwork.RemoveRPCs`). A economia vive nas propriedades da sala.
- **Troca de Master:** se o Master sai, outro jogador assume e a economia se reconstrói a partir das propriedades da sala (`OnMasterClientSwitched`).
- **Objetos em rede:** itens colocados são criados como objetos de sala (`InstantiateRoomObject`) e continuam existindo se quem os colocou sair.
- **Conexão instável:** tempo de desconexão maior, conexão ativa em segundo plano e até três tentativas de reconexão.

## Créditos

Arte e áudio de terceiros, usados conforme as licenças de cada pacote: AkdumanDev, AmazingSFX, DearMousey (Stylized Fruits Pack), Kevin Iglesias, Level13, LowPolyBoy, MamkinEnthusiast, Neko Cat Free Edition, Selcuk Gerceker e SFXPack.
