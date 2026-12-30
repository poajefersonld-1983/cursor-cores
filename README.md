# Cursor Cores para Windows (v2.0)

Aplicativo portátil para escolher **formato, cor e tamanho do cursor**, com prévia em tempo real, monitor na bandeja, efeito de **nuvem azul sobre todas as janelas** e restauração da configuração anterior.

## Baixar o programa atualizado

Abra a [versão mais recente](https://github.com/poajefersonld-1983/cursor-cores/releases/latest) e baixe **Cursor.Cores.exe** ou o pacote ZIP completo. Dentro do ZIP, o arquivo se chama `Cursor Cores.exe`. O executável contém todos os cursores, o ícone e o monitor incorporados — não precisa da pasta `Base` para funcionar. Requer .NET Framework 4.x no Windows.

Para KDE Plasma ou GNOME, baixe o [pacote Linux para Debian e Fedora](https://github.com/poajefersonld-1983/cursor-cores/releases/latest/download/Cursor-Cores-Fedora-KDE.zip).

Para atualizar a versão que você já usa:

1. Feche a janela antiga e encerre o monitor pelo ícone Cursor Cores na bandeja.
2. Substitua seu `Cursor Cores.exe` pelo novo arquivo baixado.
3. Abra o novo programa, escolha o tamanho desejado e clique em **Aplicar e salvar**.

O pacote também inclui `Instalar-Atualizacao.txt` para instalação no usuário atual. Ele atualiza o atalho do menu Iniciar e preserva preferências e backups. Extraia o ZIP completo e execute no PowerShell a partir da pasta extraída:

```powershell
$tokens = $null; $erros = $null
$instalador = [Management.Automation.Language.Parser]::ParseFile((Resolve-Path 'Instalar-Atualizacao.txt').Path, [ref]$tokens, [ref]$erros)
if ($erros.Count) { throw ($erros | Out-String) }
& $instalador.GetScriptBlock()
```

## Novidades da v2.0

- **Nuvem azul sempre no topo:** o halo azul agora é criado com `WS_EX_TOPMOST` e reforçado periodicamente (`EnsureTopMost`), acompanhando o ponteiro acima de todos os aplicativos abertos e da barra de tarefas.
- **Tamanhos calibrados:** **Pequeno (24 px)**, **Intermediário (32 px · Windows padrão)**, **Médio (40 px)** e **Grande (48 px)**, com proporção visual calibrada e preservação automática de tamanhos personalizados antigos.
- **Menu rápido na bandeja:** troque o tamanho, reaplique o cursor imediatamente ou ligue/desligue a nuvem azul direto pelo ícone na bandeja.
- **Persistência reforçada:** inicialização via tarefa agendada no logon, backup de preferências, sincronização com `Custom.theme`, proteção contra sobrescrita por tema/acessibilidade e suporte a Per-Monitor DPI v2.

![Interface do aplicativo no Windows](docs/imagens/interface-windows-teste.png)

![Comparação dos tamanhos calibrados](docs/imagens/comparacao-tamanhos.png)

As imagens são geradas pelo próprio programa durante os testes nativos Windows. A aparência das bordas da janela pode variar conforme o tema do sistema.

## Recursos

- Treze formatos: Clássica, Moderna, Compacta, Alongada, Larga, Contorno, Chevron, Triângulo, Diamante, Mira, Círculo, Gota e Computer Use (original).
- Dez cores predefinidas e escolha de cor personalizada.
- Prévia pelo mesmo renderizador usado para gerar o ponteiro aplicado.
- Persistência da cor, formato e tamanho escolhidos (em `%LOCALAPPDATA%\CursorCores`).
- **Mostrar nuvem azul no ponteiro** ativa imediatamente o halo medido no Computer Use, sempre sobre as janelas, mesmo com a janela de configuração fechada.
- Monitor na bandeja com instância única por usuário e inicialização automática no login após aplicar.
- Respeito a cursores temporariamente ocultos (como durante capturas do Computer Use).
- **Restaurar anterior** recupera a configuração salva antes da primeira aplicação e desativa o monitor.

## Compilar e testar

A pasta `Base` é necessária apenas para compilar:

```powershell
$tokens = $null; $erros = $null
$teste = [Management.Automation.Language.Parser]::ParseFile((Resolve-Path 'tests/Testar.txt').Path, [ref]$tokens, [ref]$erros)
if ($erros.Count) { throw ($erros | Out-String) }
& $teste.GetScriptBlock()
```

Os testes verificam a interface, os tamanhos calibrados, preferências antigas, os 13 desenhos em três cores, quadros animados, dimensões efetivamente carregadas pelo Windows, o leitor de preferências do monitor e a configuração `TopMost` da nuvem azul.

O teste automatizado não altera o cursor ativo. Os resultados ficam em [verificacao](verificacao) e no [GitHub Actions](https://github.com/poajefersonld-1983/cursor-cores/actions).

Comandos de diagnóstico, sem aplicar cursores:

```powershell
& '.\Cursor Cores.exe' --verify
& '.\Cursor Cores.exe' --test-persistence
```

`--verify` valida 68 arquivos usando o carregador nativo. `--test-persistence` valida os tamanhos no leitor do monitor. `--stop-guard` encerra o monitor e desativa sua inicialização automática.

## Base visual

Bibata Modern Amber v2.0.6, de [ful1e5](https://github.com/ful1e5/Bibata_Cursor), com licença em [LICENSE-Bibata](LICENSE-Bibata). Os desenhos personalizados foram preservados do projeto Cursor Cores do usuário.
