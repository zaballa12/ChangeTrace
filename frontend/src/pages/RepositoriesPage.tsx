import { useEffect, useState } from 'react'
import {
  createRepository,
  deleteRepository,
  listRepositories,
  updateRepositorySettings,
} from '../api/repositories'
import type { Repository } from '../api/types'
import './RepositoriesPage.css'

export function RepositoriesPage() {
  const [repositorios, setRepositorios] = useState<Repository[]>([])
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)

  const [criando, setCriando] = useState(false)
  const [editando, setEditando] = useState<Repository | null>(null)

  async function carregar() {
    setCarregando(true)
    setErro(null)

    try {
      setRepositorios(await listRepositories())
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setCarregando(false)
    }
  }

  useEffect(() => {
    void carregar()
  }, [])

  async function excluir(repositorio: Repository) {
    if (!confirm(`Excluir ${repositorio.fullName}? Os commits e analises vao junto.`)) return

    try {
      await deleteRepository(repositorio.id)
      await carregar()
    } catch (e) {
      setErro((e as Error).message)
    }
  }

  if (carregando) return <p>Carregando...</p>

  return (
    <>
      <div className="titulo-acoes">
        <h2>Repositorios</h2>
        <button onClick={() => setCriando(true)}>Novo repositorio</button>
      </div>

      {erro && <p className="erro">{erro}</p>}

      {repositorios.length === 0 ? (
        <p className="vazio">Nenhum repositorio cadastrado.</p>
      ) : (
        <table className="tabela">
          <thead>
            <tr>
              <th>Repositorio</th>
              <th>Branch</th>
              <th>Ativo</th>
              <th>Token</th>
              <th>Secret</th>
              <th>Clone local</th>
              <th>Provider</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {repositorios.map((repositorio) => (
              <tr key={repositorio.id}>
                <td>{repositorio.fullName}</td>
                <td className="mono">{repositorio.settings?.branch ?? '-'}</td>
                <td>{repositorio.settings?.isActive ? 'Sim' : 'Nao'}</td>
                {/* a API nunca devolve o segredo, so se esta preenchido */}
                <td>{repositorio.settings?.hasGitHubToken ? 'Configurado' : '-'}</td>
                <td>{repositorio.settings?.hasGitHubWebhookSecret ? 'Configurado' : '-'}</td>
                <td className="mono">{repositorio.settings?.localRepositoryPath ?? '-'}</td>
                <td>{repositorio.settings?.aiProvider ?? '-'}</td>
                <td className="acoes">
                  <button onClick={() => setEditando(repositorio)}>Configurar</button>
                  <button className="perigo" onClick={() => void excluir(repositorio)}>
                    Excluir
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}

      {criando && (
        <FormNovoRepositorio
          onCancelar={() => setCriando(false)}
          onSalvo={() => {
            setCriando(false)
            void carregar()
          }}
        />
      )}

      {editando && (
        <FormConfiguracoes
          repositorio={editando}
          onCancelar={() => setEditando(null)}
          onSalvo={() => {
            setEditando(null)
            void carregar()
          }}
        />
      )}
    </>
  )
}

type FormNovoProps = {
  onCancelar: () => void
  onSalvo: () => void
}

function FormNovoRepositorio({ onCancelar, onSalvo }: FormNovoProps) {
  const [gitHubRepositoryId, setGitHubRepositoryId] = useState('')
  const [owner, setOwner] = useState('')
  const [name, setName] = useState('')
  const [branch, setBranch] = useState('main')
  const [gitHubToken, setGitHubToken] = useState('')
  const [gitHubWebhookSecret, setGitHubWebhookSecret] = useState('')
  const [localRepositoryPath, setLocalRepositoryPath] = useState('')
  const [erro, setErro] = useState<string | null>(null)
  const [salvando, setSalvando] = useState(false)

  async function salvar(evento: React.FormEvent) {
    // sem isso o navegador recarrega a pagina ao enviar o formulario
    evento.preventDefault()

    setSalvando(true)
    setErro(null)

    try {
      await createRepository({
        gitHubRepositoryId: Number(gitHubRepositoryId),
        owner,
        name,
        branch,
        gitHubToken: gitHubToken || undefined,
        gitHubWebhookSecret: gitHubWebhookSecret || undefined,
        localRepositoryPath: localRepositoryPath || undefined,
      })
      onSalvo()
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setSalvando(false)
    }
  }

  return (
    <form className="formulario" onSubmit={(e) => void salvar(e)}>
      <h3>Novo repositorio</h3>

      <label>
        GitHub repository id
        <input
          required
          type="number"
          value={gitHubRepositoryId}
          onChange={(e) => setGitHubRepositoryId(e.target.value)}
        />
        <small>Em api.github.com/repos/owner/nome, campo "id".</small>
      </label>

      <label>
        Owner
        <input required value={owner} onChange={(e) => setOwner(e.target.value)} />
      </label>

      <label>
        Nome
        <input required value={name} onChange={(e) => setName(e.target.value)} />
      </label>

      <label>
        Branch
        <input value={branch} onChange={(e) => setBranch(e.target.value)} />
      </label>

      <label>
        Token do GitHub
        <input
          type="password"
          value={gitHubToken}
          onChange={(e) => setGitHubToken(e.target.value)}
        />
        <small>Opcional em repositorio publico.</small>
      </label>

      <label>
        Secret do webhook
        <input
          type="password"
          value={gitHubWebhookSecret}
          onChange={(e) => setGitHubWebhookSecret(e.target.value)}
        />
      </label>

      <label>
        Caminho do clone local
        <input
          value={localRepositoryPath}
          onChange={(e) => setLocalRepositoryPath(e.target.value)}
        />
        <small>Usado pelos providers de analise por CLI.</small>
      </label>

      {erro && <p className="erro">{erro}</p>}

      <div className="acoes">
        <button type="submit" disabled={salvando}>
          {salvando ? 'Salvando...' : 'Salvar'}
        </button>
        <button type="button" onClick={onCancelar}>
          Cancelar
        </button>
      </div>
    </form>
  )
}

type FormConfiguracoesProps = {
  repositorio: Repository
  onCancelar: () => void
  onSalvo: () => void
}

function FormConfiguracoes({ repositorio, onCancelar, onSalvo }: FormConfiguracoesProps) {
  const settings = repositorio.settings

  const [branch, setBranch] = useState(settings?.branch ?? 'main')
  const [isActive, setIsActive] = useState(settings?.isActive ?? true)
  const [localRepositoryPath, setLocalRepositoryPath] = useState(
    settings?.localRepositoryPath ?? '',
  )
  const [aiProvider, setAiProvider] = useState(settings?.aiProvider ?? 'claude-cli')
  const [gitHubToken, setGitHubToken] = useState('')
  const [gitHubWebhookSecret, setGitHubWebhookSecret] = useState('')
  const [erro, setErro] = useState<string | null>(null)
  const [salvando, setSalvando] = useState(false)

  async function salvar(evento: React.FormEvent) {
    evento.preventDefault()

    setSalvando(true)
    setErro(null)

    try {
      await updateRepositorySettings(repositorio.id, {
        branch,
        isActive,
        localRepositoryPath,
        aiProvider,
        // campo em branco nao e enviado: a API mantem o segredo atual
        gitHubToken: gitHubToken || undefined,
        gitHubWebhookSecret: gitHubWebhookSecret || undefined,
      })
      onSalvo()
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setSalvando(false)
    }
  }

  return (
    <form className="formulario" onSubmit={(e) => void salvar(e)}>
      <h3>Configuracoes de {repositorio.fullName}</h3>

      <label>
        Branch monitorada
        <input required value={branch} onChange={(e) => setBranch(e.target.value)} />
      </label>

      <label className="inline">
        <input
          type="checkbox"
          checked={isActive}
          onChange={(e) => setIsActive(e.target.checked)}
        />
        Ativo
      </label>

      <label>
        Caminho do clone local
        <input
          value={localRepositoryPath}
          onChange={(e) => setLocalRepositoryPath(e.target.value)}
        />
      </label>

      <label>
        Provider de analise
        <input required value={aiProvider} onChange={(e) => setAiProvider(e.target.value)} />
      </label>

      <label>
        Token do GitHub
        <input
          type="password"
          placeholder={settings?.hasGitHubToken ? 'Configurado — preencha para trocar' : ''}
          value={gitHubToken}
          onChange={(e) => setGitHubToken(e.target.value)}
        />
      </label>

      <label>
        Secret do webhook
        <input
          type="password"
          placeholder={
            settings?.hasGitHubWebhookSecret ? 'Configurado — preencha para trocar' : ''
          }
          value={gitHubWebhookSecret}
          onChange={(e) => setGitHubWebhookSecret(e.target.value)}
        />
      </label>

      {erro && <p className="erro">{erro}</p>}

      <div className="acoes">
        <button type="submit" disabled={salvando}>
          {salvando ? 'Salvando...' : 'Salvar'}
        </button>
        <button type="button" onClick={onCancelar}>
          Cancelar
        </button>
      </div>
    </form>
  )
}
