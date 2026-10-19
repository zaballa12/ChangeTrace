import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { listCommits } from '../api/commits'
import type { CommitListItem, PagedResult } from '../api/types'
import './CommitsPage.css'

export function CommitsPage() {
  const navigate = useNavigate()
  // o componente "lembra" dessas três coisas entre renderizações
  const [resultado, setResultado] = useState<PagedResult<CommitListItem> | null>(null)
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)
  const [pagina, setPagina] = useState(1)

  // roda depois do render; de novo sempre que "pagina" mudar
  useEffect(() => {
    // se a página mudar antes da resposta chegar, cancela a requisição anterior
    const controller = new AbortController()

    setCarregando(true)
    setErro(null)

    listCommits({ page: pagina, pageSize: 20 }, controller.signal)
      .then(setResultado)
      .catch((e: Error) => {
        if (e.name !== 'AbortError') setErro(e.message)
      })
      .finally(() => setCarregando(false))

    return () => controller.abort()
  }, [pagina])

  if (carregando) return <p>Carregando...</p>
  if (erro) return <p className="erro">Erro ao carregar commits: {erro}</p>
  if (!resultado || resultado.items.length === 0) return <p>Nenhum commit encontrado.</p>

  return (
    <>
      <h2>Commits</h2>

      <table className="tabela">
        <thead>
          <tr>
            <th>SHA</th>
            <th>Mensagem</th>
            <th>Autor</th>
            <th>Data</th>
            <th>Alteracoes</th>
            <th>Tipo</th>
            <th>Criticidade</th>
            <th>Status</th>
          </tr>
        </thead>
        <tbody>
          {resultado.items.map((commit) => (
            <tr
              key={commit.id}
              className="linha-clicavel"
              onClick={() => navigate(`/commits/${commit.id}`)}
            >
              <td className="mono">{commit.commitSha.slice(0, 7)}</td>
              <td>{commit.message.split('\n')[0]}</td>
              <td>{commit.authorName ?? '-'}</td>
              <td>{new Date(commit.commitTimestamp).toLocaleString('pt-BR')}</td>
              <td className="mono">
                <span className="adicoes">+{commit.additions}</span>{' '}
                <span className="remocoes">-{commit.deletions}</span>
              </td>
              {/* análise ainda não existe enquanto o commit não foi processado */}
              <td>{commit.changeType ?? '-'}</td>
              <td>{commit.criticality ?? '-'}</td>
              <td>{commit.status}</td>
            </tr>
          ))}
        </tbody>
      </table>

      <div className="paginacao">
        <button onClick={() => setPagina((p) => p - 1)} disabled={pagina <= 1}>
          Anterior
        </button>

        <span>
          Pagina {resultado.page} de {resultado.totalPages} ({resultado.totalItems} commits)
        </span>

        <button
          onClick={() => setPagina((p) => p + 1)}
          disabled={pagina >= resultado.totalPages}
        >
          Proxima
        </button>
      </div>
    </>
  )
}
