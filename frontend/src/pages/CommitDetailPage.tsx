import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router'
import { getCommit } from '../api/commits'
import type { CommitDetail } from '../api/types'
import './CommitDetailPage.css'

export function CommitDetailPage() {
  // :id da rota /commits/:id — vem sempre como string
  const { id } = useParams()

  const [commit, setCommit] = useState<CommitDetail | null>(null)
  const [carregando, setCarregando] = useState(true)
  const [erro, setErro] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()

    setCarregando(true)
    setErro(null)

    getCommit(Number(id), controller.signal)
      .then(setCommit)
      .catch((e: Error) => {
        if (e.name !== 'AbortError') setErro(e.message)
      })
      .finally(() => setCarregando(false))

    return () => controller.abort()
  }, [id])

  if (carregando) return <p>Carregando...</p>
  if (erro) return <p className="erro">Erro ao carregar o commit: {erro}</p>
  if (!commit) return <p>Commit nao encontrado.</p>

  return (
    <>
      <Link to="/commits" className="voltar">
        &larr; Commits
      </Link>

      <h2>{commit.message.split('\n')[0]}</h2>

      <dl className="dados">
        <dt>SHA</dt>
        <dd className="mono">{commit.commitSha}</dd>

        <dt>Repositorio</dt>
        <dd>{commit.repositoryFullName}</dd>

        <dt>Autor</dt>
        <dd>
          {commit.authorName ?? '-'}
          {commit.authorEmail && ` (${commit.authorEmail})`}
        </dd>

        <dt>Data</dt>
        <dd>{new Date(commit.commitTimestamp).toLocaleString('pt-BR')}</dd>

        <dt>Alteracoes</dt>
        <dd className="mono">
          <span className="adicoes">+{commit.additions}</span>{' '}
          <span className="remocoes">-{commit.deletions}</span> em {commit.changedFilesCount}{' '}
          arquivo(s)
        </dd>

        <dt>Status</dt>
        <dd>{commit.status}</dd>
      </dl>

      {commit.errorMessage && (
        <section className="bloco">
          <h3>Erro no processamento</h3>
          <pre className="erro">{commit.errorMessage}</pre>
        </section>
      )}

      <section className="bloco">
        <h3>Analise</h3>

        {/* commit ainda nao processado nao tem analise */}
        {commit.analysis === null ? (
          <p className="vazio">Este commit ainda nao foi analisado.</p>
        ) : (
          <>
            <p>{commit.analysis.summary}</p>

            <dl className="dados">
              <dt>Tipo</dt>
              <dd>{commit.analysis.changeType}</dd>

              <dt>Criticidade</dt>
              <dd>{commit.analysis.criticality}</dd>

              <dt>Breaking change</dt>
              <dd>{commit.analysis.isBreakingChange ? 'Sim' : 'Nao'}</dd>

              <dt>Confianca</dt>
              <dd>{Math.round(commit.analysis.confidence * 100)}%</dd>

              <dt>Modulos</dt>
              <dd>
                {commit.analysis.modules.length === 0
                  ? '-'
                  : commit.analysis.modules.join(', ')}
              </dd>

              <dt>Impacto funcional</dt>
              <dd>{commit.analysis.functionalImpact ?? '-'}</dd>

              <dt>Impacto tecnico</dt>
              <dd>{commit.analysis.technicalImpact ?? '-'}</dd>

              <dt>Analisado por</dt>
              <dd>
                {commit.analysis.provider}
                {commit.analysis.model && ` / ${commit.analysis.model}`} em{' '}
                {new Date(commit.analysis.analyzedAt).toLocaleString('pt-BR')}
              </dd>
            </dl>
          </>
        )}
      </section>

      <section className="bloco">
        <h3>Arquivos alterados ({commit.files.length})</h3>

        {commit.files.length === 0 ? (
          <p className="vazio">Nenhum arquivo registrado.</p>
        ) : (
          <table className="tabela">
            <thead>
              <tr>
                <th>Arquivo</th>
                <th>Status</th>
                <th>Alteracoes</th>
              </tr>
            </thead>
            <tbody>
              {commit.files.map((file) => (
                <tr key={file.fileName}>
                  <td className="mono">{file.fileName}</td>
                  <td>{file.status}</td>
                  <td className="mono">
                    <span className="adicoes">+{file.additions}</span>{' '}
                    <span className="remocoes">-{file.deletions}</span>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </section>

      <section className="bloco">
        <h3>Anotacoes ({commit.annotations.length})</h3>

        {commit.annotations.length === 0 ? (
          <p className="vazio">Nenhuma anotacao.</p>
        ) : (
          <ul className="anotacoes">
            {commit.annotations.map((anotacao) => (
              <li key={anotacao.id}>
                <p>{anotacao.content}</p>
                <small>
                  {anotacao.author ?? 'sem autor'} &middot;{' '}
                  {new Date(anotacao.createdAt).toLocaleString('pt-BR')}
                </small>
              </li>
            ))}
          </ul>
        )}
      </section>
    </>
  )
}
