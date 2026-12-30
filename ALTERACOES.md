# Versão 2.0

- **Nuvem azul sempre no topo:** a janela do halo agora é criada com `WS_EX_TOPMOST`, detecta perda da prioridade Z-order e reforça `HWND_TOPMOST` periodicamente (`EnsureTopMost`), acompanhando o cursor acima de todos os aplicativos abertos e da barra de tarefas.
- **Tamanhos calibrados:** quatro opções calibradas para o Windows (**Pequeno · 24 px**, **Intermediário · 32 px (Windows padrão)**, **Médio · 40 px** e **Grande · 48 px**) com proporção visual ajustada (`ContentSize` e escala 0,85 nos cursores base) e preservação automática de tamanhos personalizados antigos.
- **Monitor aprimorado na bandeja:** menu rápido na bandeja para alternar tamanhos, reaplicar imediatamente, ligar/desligar a nuvem azul e abrir ou encerrar o monitor.
- **Persistência reforçada:** inicialização via tarefa agendada no logon (`CursorCores`), backup de preferências (`preferencias.bak.txt` + registro), proteção contra sobrescrita por tema (`Custom.theme`), remoção de override de acessibilidade e suporte a Per-Monitor DPI v2.
- Ícone oficial (`CursorCores.ico`) incorporado ao executável.

# Versão 1.2.0

- Opção **Mostrar nuvem azul no ponteiro** com o halo medido no Computer Use.
- O halo acompanha o ponteiro e a opção fica salva de forma independente da cor, do formato e do tamanho.
- Scripts de instalação, compilação e testes distribuídos em arquivos `.txt`.

# Versão de 1º de novembro de 2026

- Tamanhos 24, 32, 40, 48, 56 e 64 px; padrão de 32 px em configurações novas.
- Lista única para interface, prévia, aplicação, preferências e verificação.
- Preferências antigas de 24, 48 e 64 px preservadas pelo valor em pixels.
- Executável portátil com recursos de cursores e monitor incorporados.
- Monitor de persistência implementado e incluído integralmente no repositório. A nova implementação mantém os formatos de backup/preferências originais, evita instâncias duplicadas por usuário, oferece controle pela bandeja e respeita cursores ocultos.
- Instalador opcional por usuário, que encerra as instâncias antigas da própria conta e atualiza o atalho.
- Testes nativos Windows da interface, imagens, hotspots, dimensões carregadas, leitor do monitor e executável isolado de arquivos externos.

O módulo original do monitor estava indisponível; ele não foi apresentado como se tivesse sido recuperado. A implementação nova está em `CursorPersistence.cs` para revisão.
