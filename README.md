# Cursor Cores para Windows

Aplicativo portátil para escolher **formato, cor e tamanho do cursor**, com prévia e restauração da configuração anterior.

## Baixar o programa atualizado

Abra a [versão mais recente](https://github.com/poajefersonld-1983/cursor-cores/releases/latest) e baixe **Cursor.Cores.exe** ou o pacote ZIP completo. Dentro do ZIP, o arquivo se chama `Cursor Cores.exe`. O executável contém os cursores e o monitor; não precisa da pasta `Base` para funcionar. Requer .NET Framework 4.x no Windows.

Para KDE Plasma ou GNOME, baixe o [pacote Linux para Debian e Fedora](https://github.com/poajefersonld-1983/cursor-cores/releases/latest/download/Cursor-Cores-Fedora-KDE.zip).

Para atualizar a versão que você já usa:

1. Feche a janela antiga e encerre o monitor pelo ícone Cursor Cores na bandeja.
2. Substitua seu `Cursor Cores.exe` pelo novo arquivo baixado.
3. Abra o novo programa, escolha **32 ou 40 px** e clique em **Aplicar**.

O pacote também inclui `Instalar-Atualizacao.txt` para instalação no usuário atual. Ele atualiza o atalho do menu Iniciar e preserva preferências e backups. Extraia o ZIP completo e execute no PowerShell a partir da pasta extraída:

```powershell
$tokens = $null; $erros = $null
$instalador = [Management.Automation.Language.Parser]::ParseFile((Resolve-Path 'Instalar-Atualizacao.txt').Path, [ref]$tokens, [ref]$erros)
if ($erros.Count) { throw ($erros | Out-String) }
& $instalador.GetScriptBlock()
```

## O ajuste dos tamanhos

A versão anterior oferecia 24, 48 e 64 px: o primeiro salto dobrava o tamanho. Agora há **24, 32, 40, 48, 56 e 64 px**, em passos de 8 px.

Configurações novas começam em 32 px. Preferências antigas mantêm o valor escolhido, por isso quem já usava 24 px deve selecionar 32 ou 40 px para aumentar o cursor.

![Interface do aplicativo no Windows](docs/imagens/interface-windows-teste.png)

![Comparação dos seis tamanhos](docs/imagens/comparacao-tamanhos.png)

As imagens são geradas pelo próprio programa durante os testes nativos Windows. A aparência das bordas da janela pode variar conforme o tema do sistema.

## Recursos

- Treze formatos: Clássica, Moderna, Compacta, Alongada, Larga, Contorno, Chevron, Triângulo, Diamante, Mira, Círculo, Gota e Computer Use.
- Dez cores predefinidas e escolha de cor personalizada.
- Prévia pelo mesmo renderizador usado para gerar o ponteiro aplicado.
- Persistência da cor, formato e tamanho escolhidos.
- **Mostrar nuvem azul no ponteiro** ativa imediatamente o halo medido no Computer Use. A opção funciona com a janela fechada e fica salva para os próximos logins.
- Monitor na bandeja para reaplicar o tamanho quando o Windows recarregar os cursores.
- Monitor com instância única por usuário e inicialização no próximo login após aplicar.
- Respeito a cursores temporariamente ocultos: o monitor não chama ShowCursor nem tenta revelá-los.
- **Restaurar anterior** recupera a configuração salva antes da primeira aplicação e desativa o monitor.

Dados e temas gerados ficam em `%LOCALAPPDATA%\CursorCores`. Os formatos dos arquivos de preferências e backups da versão anterior foram mantidos. O monitor desta versão é uma implementação nova, incluída no repositório completo; o módulo original não pôde ser recuperado do Drive.

A função de agitar para ampliar não faz parte deste aplicativo. Aplicativos e páginas que desenham um cursor próprio podem manter o próprio desenho.

## Compilar e testar

A pasta `Base` é necessária apenas para compilar:

```powershell
$tokens = $null; $erros = $null
$teste = [Management.Automation.Language.Parser]::ParseFile((Resolve-Path 'tests/Testar.txt').Path, [ref]$tokens, [ref]$erros)
if ($erros.Count) { throw ($erros | Out-String) }
& $teste.GetScriptBlock()
```

O script usa o compilador .NET Framework do Windows e incorpora os cursores ao executável. Os testes verificam a interface, o padrão de 32 px, preferências antigas, os 13 desenhos em três cores, quadros animados e dimensões efetivamente carregadas pelo Windows. Também verificam o leitor de preferências do monitor e executam as verificações do `.exe` completo em uma pasta temporária, sem arquivos externos.

O teste automatizado não altera o cursor ativo. Os resultados ficam em [verificacao](verificacao) e no [GitHub Actions](https://github.com/poajefersonld-1983/cursor-cores/actions).

Comandos de diagnóstico, sem aplicar cursores:

```powershell
& '.\Cursor Cores.exe' --verify
& '.\Cursor Cores.exe' --test-persistence
```

`--verify` valida 102 arquivos usando o carregador nativo. `--test-persistence` verifica os seis tamanhos no leitor do monitor. `--stop-guard` encerra o monitor e desativa sua inicialização automática.

O script `Atualizar.txt` aplica o ajuste histórico dos tamanhos em pastas de fontes antigas. A versão completa com o halo está nos arquivos da versão mais recente.

## Base visual

Bibata Modern Amber v2.0.6, de [ful1e5](https://github.com/ful1e5/Bibata_Cursor), com licença em [LICENSE-Bibata](LICENSE-Bibata). Os desenhos personalizados foram preservados do projeto Cursor Cores do usuário.
