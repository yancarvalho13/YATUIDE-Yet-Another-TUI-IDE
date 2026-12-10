# YATUIDE

IDE de terminal em .NET 10. O Porta.Pty inicia o processo e transporta os bytes.
O XTerm.NET interpreta o terminal. A interface Terminal.Gui desenha as células
dentro da janela da IDE e encaminha a entrada do usuário.

## Estrutura

- `YATUIDE/Backend/Porta` contém a sessão PTY e a leitura do diretório do processo.
- `YATUIDE/Backend/XTerm` configura o emulador.
- `YATUIDE/Backend/Git` consulta o status do Git e lê as prévias dos arquivos.
- `YATUIDE/Components/Commands` agrupa a paleta e os componentes dos comandos
  Explorer e Git Diff.
- `YATUIDE/Components/Workspace` contém a janela e a lateral compartilhada.
- `YATUIDE/Components/Terminal` contém a interface do terminal e o mapeamento
  de teclas do Terminal.Gui.

## Regras de código

- Aplique Object Calisthenics. Prefira retornos antecipados, um nível de
  indentação por método, nomes completos e objetos pequenos que executem suas
  próprias operações.
- Limite cada arquivo de código escrito no projeto a 150 linhas.
- Use tipos e APIs existentes. Adicione uma abstração quando ela resolver uma
  necessidade concreta. Mantenha o backend enxuto e independente da interface.
- Preserve entrada e saída do PTY como bytes e mantenha o tamanho do PTY alinhado
  ao tamanho do painel. Faça as alterações da interface na thread do Terminal.Gui.

## Executar

- `dotnet run --project YATUIDE` abre o shell do sistema.
- `dotnet run --project YATUIDE -- codex` abre o Codex CLI.
- `dotnet run --project YATUIDE -- claude` abre o Claude CLI.
- `dotnet run --project YATUIDE -- shell` abre `$SHELL` no Linux e macOS ou
  `%COMSPEC%` no Windows. Use esse modo para navegar e rodar comandos.
- Alt+Y abre a paleta de comandos. Selecione **Show Explorer** para alternar
  a árvore lateral do diretório do shell.
- **New Terminal** abre um shell no diretório do terminal ativo, em uma nova
  aba. O painel comporta até nove abas. Clique no título de uma aba ou use
  Ctrl+Shift+1 a Ctrl+Shift+9 quando o terminal hospedeiro distinguir esses
  atalhos.
- Ctrl+Y também abre a paleta. **Show Git Diff** substitui o Explorer na
  lateral e lista arquivos alterados em **Tracked** e **Untracked**, usando o
  repositório do diretório atual do shell.
- Espaço abre a prévia do arquivo selecionado. Ctrl+] alterna entre o conteúdo
  atual e o diff em relação ao último commit, com adições e remoções coloridas.
  Com a prévia em foco, use `j` para descer e `k` para subir.
- Ctrl+J move o foco para a lateral esquerda e abre o Explorer se a lateral
  estiver oculta. No Explorer e no Git Diff, use `j` para descer, `k` para subir
  ou as setas para navegar. Arraste a borda direita da lateral para ajustar sua
  largura.
- Ctrl+L move o foco para o painel direito, onde fica a prévia aberta ou o
  terminal.
- Ctrl+X fecha a prévia do Git Diff e devolve o foco ao terminal.
- Os CLIs devem estar instalados e acessíveis pelo `PATH`. F12 fecha a IDE.
- Valide o build com `dotnet build YATUIDE.sln` e teste a interface em um terminal
  interativo, incluindo entrada, cores, redimensionamento e fechamento da sessão.
