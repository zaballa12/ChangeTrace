import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router'
import { Eye, Rocket, Save } from 'lucide-react'
import { toast } from 'sonner'
import {
  createRelease,
  getRelease,
  listReleases,
  listTags,
  previewRelease,
  publishRelease,
  updateRelease,
  type ReleaseDetail,
  type ReleaseListItem,
  type ReleasePreview,
  type SaveReleaseRequest,
} from '@/api/releases'
import { BackButton } from '@/components/BackButton'
import { ChangeTypeBadge } from '@/components/CommitBadges'
import { FieldHint } from '@/components/FieldHint'
import { ReleaseStatusBadge, ReleaseTagBadge } from '@/components/ReleaseBadges'
import { ReleaseSummaryPanel } from '@/components/ReleaseSummaryPanel'
import { Button } from '@/components/ui/button'
import {
  Card,
  CardAction,
  CardContent,
  CardDescription,
  CardHeader,
  CardTitle,
} from '@/components/ui/card'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select'
import { Skeleton } from '@/components/ui/skeleton'
import { Textarea } from '@/components/ui/textarea'
import { useConfirm } from '@/context/confirm'
import { useCurrentRepository } from '@/context/current-repository'

const hints = {
  tag: 'O nome da versão, como 2.26.9.1 ou v2.4.0. Escolha uma tag que já existe no GitHub ou digite uma nova: a tag nova é criada no target quando a release for publicada.',
  target:
    'Branch onde a tag nova nasce, no último commit dela no momento de publicar. Em branco: a branch de desenvolvimento. Se a tag já existe, ela já aponta pra um commit e o target é ignorado.',
  prerelease: 'Versão de teste, que não é de produção, como 2.0.0-beta.1.',
  parent:
    'Preencha quando esta release é um hotfix: escolha a versão que ela corrige. As correções dela passam a contar para a versão principal. Isso fica só no ChangeTrace, não vai pro GitHub.',
}

const SEM_PRINCIPAL = 'nenhuma'

// "v2.26.11.2" -> "2.26.11": a numeracao sem a ultima casa, pra sugerir a versao principal
function baseDaVersao(tag: string) {
  const partes = tag.trim().replace(/^v/i, '').split('.')

  if (partes.length < 2) {
    return null
  }

  return partes.slice(0, -1).join('.')
}

export function NewReleasePage() {
  const { current } = useCurrentRepository()

  if (!current) {
    return <p className="text-sm text-muted-foreground">Nenhum repositório selecionado.</p>
  }

  return (
    <FormRelease
      key={current.id}
      repositoryId={current.id}
      defaultBranch={current.settings?.branch ?? 'main'}
      release={null}
    />
  )
}

export function EditReleasePage() {
  const { id } = useParams()

  // key: abrir outra release remonta a tela e busca de novo
  return <CarregarRelease key={id} id={Number(id)} />
}

function CarregarRelease({ id }: { id: number }) {
  const { current } = useCurrentRepository()
  const [release, setRelease] = useState<ReleaseDetail | null>(null)
  const [erro, setErro] = useState<string | null>(null)

  useEffect(() => {
    // so ignora a resposta se a tela ja mudou; cancelar gerava excecao no backend
    let ignorar = false

    getRelease(id)
      .then((resposta) => {
        if (!ignorar) setRelease(resposta)
      })
      .catch((e: Error) => {
        if (!ignorar) setErro(e.message)
      })

    return () => {
      ignorar = true
    }
  }, [id])

  if (erro) {
    return (
      <div className="flex items-center gap-3">
        <BackButton to="/releases" label="Releases" />
        <p className="text-sm text-destructive">Erro ao carregar a release: {erro}</p>
      </div>
    )
  }

  if (!release || !current) {
    return <Skeleton className="h-96 w-full rounded-xl" />
  }

  return (
    <FormRelease
      repositoryId={current.id}
      defaultBranch={current.settings?.branch ?? 'main'}
      release={release}
      onAtualizada={setRelease}
    />
  )
}

type FormReleaseProps = {
  repositoryId: number
  defaultBranch: string
  release: ReleaseDetail | null
  onAtualizada?: (release: ReleaseDetail) => void
}

function FormRelease({ repositoryId, defaultBranch, release, onAtualizada }: FormReleaseProps) {
  const navigate = useNavigate()
  const confirmar = useConfirm()

  const publicada = release !== null && release.status === 'Published'

  const [tagName, setTagName] = useState(release?.tagName ?? '')
  const [target, setTarget] = useState(release?.target ?? '')
  const [title, setTitle] = useState(release?.title ?? '')
  const [notes, setNotes] = useState(release?.notes ?? '')
  const [isPrerelease, setIsPrerelease] = useState(release?.isPrerelease ?? false)
  const [tags, setTags] = useState<string[]>([])
  const [principais, setPrincipais] = useState<ReleaseListItem[]>([])
  // null = a pessoa ainda nao mexeu no campo: vale o que esta gravado ou a sugestao
  const [principalEscolhida, setPrincipalEscolhida] = useState<string | null>(null)
  const [salvando, setSalvando] = useState(false)
  const [erro, setErro] = useState<string | null>(null)

  // tags do GitHub, pro campo sugerir as que existem
  useEffect(() => {
    let ignorar = false

    listTags(repositoryId)
      .then((resposta) => {
        if (!ignorar) setTags(resposta)
      })
      .catch(() => {
        // sem a lista, o campo continua aceitando digitar a tag
      })

    return () => {
      ignorar = true
    }
  }, [repositoryId])

  // versoes que podem ser a principal: as que nao sao hotfix de ninguem
  useEffect(() => {
    let ignorar = false

    listReleases({ repositoryId, pageSize: 100 })
      .then((resposta) => {
        if (!ignorar) setPrincipais(resposta.items.filter((x) => x.parentReleaseId === null))
      })
      .catch(() => {
        // sem a lista, o campo fica so com "Nenhuma"
      })

    return () => {
      ignorar = true
    }
  }, [repositoryId])

  const tagExiste = tags.includes(tagName.trim())

  const opcoesDePrincipal = principais.filter((x) => x.id !== release?.id)
  const temHotfixes = release !== null && release.hotfixes.length > 0

  let principal = SEM_PRINCIPAL

  if (principalEscolhida !== null) {
    principal = principalEscolhida
  } else if (release !== null) {
    if (release.parentReleaseId !== null) principal = String(release.parentReleaseId)
  } else {
    // release nova: sugere a versao de mesma numeracao base, se existir
    const baseDigitada = baseDaVersao(tagName)
    const sugerida = opcoesDePrincipal.find(
      (x) => baseDigitada !== null && baseDaVersao(x.tagName) === baseDigitada,
    )

    if (sugerida) principal = String(sugerida.id)
  }

  function montarPedido(): SaveReleaseRequest {
    return {
      tagName: tagName.trim(),
      target: target.trim() || null,
      title: title.trim() || null,
      notes: notes.trim() || null,
      isPrerelease,
      parentReleaseId: principal === SEM_PRINCIPAL ? null : Number(principal),
    }
  }

  async function gravar() {
    if (release === null) {
      const criada = await createRelease(repositoryId, montarPedido())
      return criada.id
    }

    await updateRelease(release.id, montarPedido())
    return release.id
  }

  async function salvar(evento: React.FormEvent) {
    evento.preventDefault()

    setSalvando(true)
    setErro(null)

    try {
      await gravar()

      if (publicada) {
        toast.success('Release atualizada no GitHub.')
      } else {
        toast.success('Rascunho salvo.')
      }

      navigate('/releases')
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setSalvando(false)
    }
  }

  async function publicar() {
    const confirmado = await confirmar({
      title: `Publicar a versão ${tagName.trim()} no GitHub?`,
      description: tagExiste
        ? 'A release é criada no GitHub usando a tag que já existe.'
        : `A tag ${tagName.trim()} é criada no GitHub, no último commit de ${target.trim() || defaultBranch}.`,
      confirmLabel: 'Publicar',
    })

    if (!confirmado) {
      return
    }

    setSalvando(true)
    setErro(null)

    try {
      // grava antes: o que esta na tela e o que vai pro GitHub
      const id = await gravar()
      await publishRelease(id)
      toast.success('Release publicada no GitHub.')
      navigate(`/releases/${id}`)
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setSalvando(false)
    }
  }

  // uma tela so pra editar e ver: os campos em cima e, na release ja criada, os numeros embaixo
  return (
    <div className="space-y-5">
      <form className="space-y-5" onSubmit={(e) => void salvar(e)}>
      <div className="flex items-center justify-between gap-4">
        <div className="flex min-w-0 items-center gap-3">
          <BackButton to="/releases" label="Releases" />
          <h2 className="text-xl font-semibold tracking-tight">
            {release === null ? 'Nova release' : <span className="font-mono">{release.tagName}</span>}
          </h2>
          {release !== null && <ReleaseStatusBadge value={release.status} />}
        </div>

        <div className="flex gap-2">
          <Button type="submit" variant={publicada ? 'default' : 'outline'} disabled={salvando}>
            <Save />
            {publicada ? 'Salvar' : 'Salvar rascunho'}
          </Button>

          {!publicada && (
            <Button
              type="button"
              disabled={salvando || tagName.trim().length === 0}
              onClick={() => void publicar()}
            >
              <Rocket />
              Publicar
            </Button>
          )}
        </div>
      </div>

      {erro && <p className="text-sm text-destructive">{erro}</p>}

      <Card>
        <CardHeader>
          <CardTitle className="text-base">Versão</CardTitle>
          <CardDescription>
            {publicada
              ? 'A tag já foi publicada e aponta pra um commit fixo: aqui só mudam título, notas e pré-release.'
              : 'A tag que marca a versão e onde ela nasce, se ainda não existir.'}
          </CardDescription>
        </CardHeader>

        <CardContent>
          <div className="grid gap-5 sm:grid-cols-2">
            <div className="space-y-1.5">
              <Label htmlFor="tagName">
                Tag <FieldHint>{hints.tag}</FieldHint>
              </Label>
              <Input
                id="tagName"
                required
                list="tagsExistentes"
                className="font-mono"
                placeholder="ex.: 2.26.9.1"
                disabled={publicada}
                value={tagName}
                onChange={(e) => setTagName(e.target.value)}
              />
              {/* sugestoes do navegador com as tags que ja existem no GitHub */}
              <datalist id="tagsExistentes">
                {tags.map((tag) => (
                  <option key={tag} value={tag} />
                ))}
              </datalist>
              {!publicada && tagName.trim().length > 0 && (
                <p className="text-xs text-muted-foreground">
                  {tagExiste
                    ? 'Tag que já existe no GitHub: a release usa o commit dela.'
                    : 'Tag nova: é criada no target quando a release for publicada.'}
                </p>
              )}
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="target">
                Target <FieldHint>{hints.target}</FieldHint>
              </Label>
              <Input
                id="target"
                className="font-mono"
                placeholder={defaultBranch}
                // depois de criada o target nao muda: os commits ja foram vinculados por ele
                disabled={release !== null || tagExiste}
                value={target}
                onChange={(e) => setTarget(e.target.value)}
              />
            </div>

            <div className="space-y-1.5 sm:col-span-2">
              <Label htmlFor="title">Título</Label>
              <Input
                id="title"
                placeholder="ex.: Versão Setembro-26"
                value={title}
                onChange={(e) => setTitle(e.target.value)}
              />
            </div>

            <div className="space-y-1.5 sm:col-span-2">
              <Label htmlFor="principal">
                Versão principal <FieldHint>{hints.parent}</FieldHint>
              </Label>
              <Select
                value={principal}
                disabled={temHotfixes}
                onValueChange={(v) => setPrincipalEscolhida(v as string)}
              >
                <SelectTrigger id="principal" className="w-full">
                  <SelectValue>
                    {(v: string) => {
                      if (v === SEM_PRINCIPAL) return 'Nenhuma (esta é uma versão principal)'
                      const escolhida = opcoesDePrincipal.find((x) => String(x.id) === v)
                      return escolhida ? `Hotfix da ${escolhida.tagName}` : v
                    }}
                  </SelectValue>
                </SelectTrigger>
                <SelectContent>
                  <SelectItem value={SEM_PRINCIPAL}>Nenhuma (esta é uma versão principal)</SelectItem>
                  {opcoesDePrincipal.map((x) => (
                    <SelectItem key={x.id} value={String(x.id)}>
                      {x.tagName}
                    </SelectItem>
                  ))}
                </SelectContent>
              </Select>
              {temHotfixes && (
                <p className="text-xs text-muted-foreground">
                  Esta versão tem hotfixes vinculados, então não pode virar hotfix de outra.
                </p>
              )}
            </div>

            <label className="flex items-center gap-2 text-sm">
              <input
                type="checkbox"
                className="size-4 accent-primary"
                checked={isPrerelease}
                onChange={(e) => setIsPrerelease(e.target.checked)}
              />
              Pré-release <FieldHint>{hints.prerelease}</FieldHint>
            </label>
          </div>
        </CardContent>
      </Card>

      <Card>
        <CardHeader>
          <CardTitle className="text-base">Notas da versão</CardTitle>
          <CardDescription>O texto da release no GitHub. Aceita Markdown.</CardDescription>
        </CardHeader>
        <CardContent>
          <Textarea
            className="min-h-48"
            placeholder="O que mudou nesta versão"
            value={notes}
            onChange={(e) => setNotes(e.target.value)}
          />
        </CardContent>
      </Card>

      {/* a previa so faz sentido antes de criar: depois os commits ja estao na release */}
      {release === null && (
        <PreviaCommits repositoryId={repositoryId} tagName={tagName.trim()} target={target.trim()} />
      )}
      </form>

      {release !== null && onAtualizada && (
        <ReleaseSummaryPanel release={release} onAtualizada={onAtualizada} />
      )}
    </div>
  )
}

type PreviaCommitsProps = {
  repositoryId: number
  tagName: string
  target: string
}

/** Quais commits entrariam na versao, calculado sob demanda (consulta o GitHub). */
function PreviaCommits({ repositoryId, tagName, target }: PreviaCommitsProps) {
  const [previa, setPrevia] = useState<ReleasePreview | null>(null)
  const [calculando, setCalculando] = useState(false)
  const [erro, setErro] = useState<string | null>(null)

  async function calcular() {
    setCalculando(true)
    setErro(null)

    try {
      setPrevia(await previewRelease(repositoryId, tagName, target || null))
    } catch (e) {
      setErro((e as Error).message)
    } finally {
      setCalculando(false)
    }
  }

  let entram = 0
  let jaEmOutra = 0

  if (previa) {
    for (const commit of previa.commits) {
      if (commit.alreadyInReleaseTag) {
        jaEmOutra++
      } else {
        entram++
      }
    }
  }

  return (
    <Card className="gap-0">
      <CardHeader className="pb-4">
        <CardTitle className="text-base">Prévia dos commits</CardTitle>
        <CardDescription>
          Os commits entre a versão anterior e esta, calculados agora no GitHub.
        </CardDescription>
        <CardAction>
          <Button
            type="button"
            variant="outline"
            size="sm"
            disabled={calculando || tagName.length === 0}
            onClick={() => void calcular()}
          >
            <Eye />
            {calculando ? 'Calculando...' : 'Calcular prévia'}
          </Button>
        </CardAction>
      </CardHeader>

      <CardContent className="space-y-3">
        {erro && <p className="text-sm text-destructive">{erro}</p>}

        {!previa && !erro && (
          <p className="text-sm text-muted-foreground">
            Informe a tag e clique em Calcular prévia.
          </p>
        )}

        {previa && (
          <>
            <p className="text-sm">
              <span className="font-medium">{entram} commit(s)</span> entram nesta versão, até{' '}
              <span className="font-mono">{previa.headRef}</span>.
              {jaEmOutra > 0 && (
                <span className="text-muted-foreground">
                  {' '}
                  {jaEmOutra} já estão em outra release e não mudam.
                </span>
              )}
            </p>

            {previa.commits.length > 0 && (
              <ul className="max-h-96 divide-y overflow-y-auto rounded-lg border">
                {previa.commits.map((commit) => (
                  <li
                    key={commit.commitSha}
                    className={
                      commit.alreadyInReleaseTag
                        ? 'flex items-start gap-3 px-4 py-2.5 opacity-50'
                        : 'flex items-start gap-3 px-4 py-2.5'
                    }
                  >
                    <div className="shrink-0 pt-0.5">
                      {commit.changeType ? (
                        <ChangeTypeBadge value={commit.changeType} />
                      ) : (
                        <span className="text-xs text-muted-foreground">não analisado</span>
                      )}
                    </div>

                    <div className="min-w-0 flex-1">
                      <p className="truncate text-sm">{commit.message.split('\n')[0]}</p>
                      <p className="text-xs text-muted-foreground">
                        <span className="font-mono">{commit.commitSha.slice(0, 7)}</span>
                        {commit.authorName && ` · ${commit.authorName}`}
                        {` · ${new Date(commit.commitTimestamp).toLocaleDateString('pt-BR')}`}
                      </p>
                    </div>

                    {commit.alreadyInReleaseTag && (
                      <div className="flex shrink-0 items-center gap-1.5 text-xs text-muted-foreground">
                        já está em <ReleaseTagBadge tag={commit.alreadyInReleaseTag} />
                      </div>
                    )}
                  </li>
                ))}
              </ul>
            )}
          </>
        )}
      </CardContent>
    </Card>
  )
}
