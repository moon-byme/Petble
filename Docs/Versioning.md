# Versionamento e recuperação

O projeto Unity usa Git e Git LFS. Versionar Assets (incluindo todos os .meta), Packages, ProjectSettings, AGENTS.md e a documentação. Library, Temp, Logs, Obj, builds, saídas de validação, credenciais e dados de participantes ficam fora do Git.

GLB, buffers binários externos, modelos, imagens e outros formatos binários configurados em .gitattributes usam LFS. Arquivos .meta permanecem texto no Git: seus GUIDs identificam referências do Unity e não devem ser recriados.

A base anterior às animações é identificada pela tag v0.1.0-pre-animacoes na main. As alterações de animação ficam em codex/shibi-animacoes.

## Cópia de segurança

Antes das alterações foi criado ../Petble-backups/20261130-093024-pre-animacoes/Petble-before-changes.zip, com manifest.json contendo SHA-256 de cada arquivo incluído. O ZIP inclui o estado original do índice Git e os arquivos de autoria; caches e builds regeneráveis foram excluídos. Todos os 222 arquivos do ZIP foram relidos e conferidos com o manifesto.

## Recuperação sem alterar o projeto aberto

Em uma nova pasta, clonar o repositório ou o repositório local, instalar os filtros com git lfs install --local, fazer checkout da tag v0.1.0-pre-animacoes e executar git lfs pull. Comparar os hashes dos GLBs e dos arquivos .meta com o manifesto. Não abrir duas cópias com o mesmo Editor nem substituir arquivos no projeto aberto para testar recuperação.

A publicação remota depende das verificações registradas em AssetLicenses.md. Credenciais e os caches do Editor não são necessários para recuperar o código e os assets.
