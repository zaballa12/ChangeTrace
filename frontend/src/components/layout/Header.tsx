import { RepositoryIcon } from '@/components/RepositoryIcon'
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from '@/components/ui/select'
import { Skeleton } from '@/components/ui/skeleton'
import { useCurrentRepository } from '@/context/current-repository'

/** Mostra o repositorio atual e deixa trocar de repositorio. */
export function Header() {
  const { repositories, current, loading, select } = useCurrentRepository()

  return (
    <header className="flex h-14 shrink-0 items-center border-b px-4">
      {loading && <Skeleton className="h-8 w-56" />}

      {!loading && !current && (
        <span className="px-2 text-sm text-muted-foreground">Nenhum repositorio cadastrado</span>
      )}

      {!loading && current && (
        <Select value={current.id} onValueChange={(id) => select(id as number)}>
          <SelectTrigger className="h-10 w-auto gap-2.5 border-none bg-transparent px-2 shadow-none hover:bg-accent dark:bg-transparent dark:hover:bg-accent">
            <SelectValue>
              {() => (
                <span className="flex items-center gap-2.5">
                  <RepositoryIcon repository={current} />
                  <span className="text-sm font-semibold">{current.fullName}</span>
                </span>
              )}
            </SelectValue>
          </SelectTrigger>

          <SelectContent>
            {repositories.map((repository) => (
              <SelectItem key={repository.id} value={repository.id}>
                <RepositoryIcon repository={repository} size="size-5" />
                {repository.fullName}
              </SelectItem>
            ))}
          </SelectContent>
        </Select>
      )}
    </header>
  )
}
