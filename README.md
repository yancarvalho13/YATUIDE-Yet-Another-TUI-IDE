# YATUIDE

IDE de terminal para desenvolvimento com agentes de código.

Eu usava as IDEs da JetBrains no dia a dia. Quando passei a desenvolver com
agentes, experimentei ferramentas como Orca e Herdr em busca de um ambiente
que se encaixasse no meu fluxo. Criei o YATUIDE para reunir, em uma interface
enxuta, o que uso nesse trabalho. O terminal ocupa o painel principal, e a
lateral, inspirada nas IDEs da JetBrains, dá acesso aos arquivos do projeto
e às mudanças no Git.

## Recursos

- Até nove abas de terminal, com novas abas abertas no diretório da sessão ativa.
- Execução do shell, do Codex CLI e do Claude Code.
- Explorador de arquivos com lateral redimensionável e editor modal com destaque de sintaxe para C#.
- Lista de arquivos alterados e não rastreados pelo Git.
- Prévia do diff e do arquivo atual, com destaque de sintaxe para C#.
- Paleta de comandos e navegação por teclado.

## Como rodar

Use um terminal interativo com o SDK do .NET 10 instalado. O Git e os CLIs que
você pretende usar devem estar disponíveis no `PATH`.

```sh
git clone https://github.com/yancarvalho13/YATUIDE.git
cd YATUIDE
dotnet run --project YATUIDE
```

Para iniciar direto no Codex ou no Claude Code, use `dotnet run --project YATUIDE -- codex`
ou `dotnet run --project YATUIDE -- claude`.

## Comandos

- `Ctrl+Y` (ou `Alt+Y`) abre a paleta. Digite para filtrar e pressione `Enter` para executar o comando selecionado.
  - **Show Explorer** alterna o explorador de arquivos na lateral.
  - **Show Git Diff** mostra na lateral os arquivos alterados e não rastreados.
  - **New Terminal** abre uma aba no diretório do terminal ativo.

## Atalhos

| Atalho | Ação |
| --- | --- |
| `Ctrl+J` e `Ctrl+L` | Move o foco para a lateral e para o painel principal, respectivamente |
| `j` e `k` | Navega para baixo e para cima na lateral e na prévia |
| `Espaço` | Abre um arquivo no editor pelo Explorer ou abre a prévia no Git Diff |
| `Ctrl+]` | Alterna entre o diff e o arquivo atual |
| `Ctrl+X` | Fecha a prévia |
| `F12` | Fecha a IDE, com confirmação se houver alterações pendentes |

## Editor

No Explorer, pressione `Espaço` sobre um arquivo de texto para abrir o editor
no modo Normal. O título mostra o modo atual e um `*` quando há alterações
pendentes. O editor aceita UTF-8 com ou sem BOM e UTF-16 com BOM.
Arquivos com quebras de linha mistas ou texto que o editor alteraria ao
carregar são recusados para preservar o conteúdo em disco.

| Modo | Comandos |
| --- | --- |
| Normal | `h`, `j`, `k`, `l` ou setas movem o cursor. `e` vai ao fim da palavra e `b` volta ao início de uma palavra. `gg` e `G` vão à primeira e à última linha. `i` insere na posição atual, `a` insere após o cursor, e `o` abre uma linha abaixo. `x` apaga um caractere, `dd` apaga a linha e `dw` apaga até o início da próxima palavra ou até o fim da linha. `u` desfaz e `Ctrl+R` refaz. |
| Inserção | Digite, cole ou edite o texto. `Esc` volta ao modo Normal. |
| Comando | Digite `:` no modo Normal. `Enter` executa e `Esc` cancela. `:w` salva, `:q` fecha sem alterações pendentes, `:wq` salva e fecha, e `:q!` descarta as alterações e fecha. |

Use `Ctrl+J` para navegar na lateral e `Ctrl+L` para voltar ao editor.
Feche o editor para abrir outro arquivo, ver uma prévia do Git Diff ou trocar
de terminal. Ao fechar o editor, a aba de terminal ativa reaparece.

## Licença

O YATUIDE é distribuído sob a [GNU General Public License v3.0](LICENSE)
(`GPL-3.0-only`). Quem distribuir uma versão modificada deve manter a mesma
licença e disponibilizar o código-fonte correspondente a quem receber a versão.
