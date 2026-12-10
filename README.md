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
- Explorador de arquivos com lateral redimensionável.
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
| `j` e `l` | Navega para baixo e para cima na lateral e na prévia |
| `Espaço` | Abre a prévia do arquivo selecionado no Git Diff |
| `Ctrl+]` | Alterna entre o diff e o arquivo atual |
| `Ctrl+X` | Fecha a prévia |
| `F12` | Fecha a IDE |

## Licença

O YATUIDE é distribuído sob a [GNU General Public License v3.0](LICENSE)
(`GPL-3.0-only`). Quem distribuir uma versão modificada deve manter a mesma
licença e disponibilizar o código-fonte correspondente a quem receber a versão.
