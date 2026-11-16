// ordenacao das listagens: null = ordem padrao da tela
export type Sort = { by: string; desc: boolean } | null

// cada clique na mesma coluna: crescente, decrescente e volta pra ordem padrao
export function nextSort(current: Sort, by: string): Sort {
  if (current === null || current.by !== by) return { by, desc: false }
  if (!current.desc) return { by, desc: true }
  return null
}

export function toSortQuery(sort: Sort): { sortBy?: string; sortDesc?: 'true' } {
  if (sort === null) return {}
  return { sortBy: sort.by, sortDesc: sort.desc ? 'true' : undefined }
}

type SortValue = string | number | null | undefined

// listas que ja vem inteiras do backend: ordena no navegador.
// vazio fica sempre no fim, nos dois sentidos
export function sortRows<T>(rows: T[], sort: Sort, valueOf: (row: T, by: string) => SortValue): T[] {
  if (sort === null) return rows

  return [...rows].sort((a, b) => {
    const va = valueOf(a, sort.by)
    const vb = valueOf(b, sort.by)

    if (va === vb) return 0
    if (va === null || va === undefined || va === '') return 1
    if (vb === null || vb === undefined || vb === '') return -1

    const result =
      typeof va === 'number' && typeof vb === 'number'
        ? va - vb
        : String(va).localeCompare(String(vb), 'pt-BR', { numeric: true, sensitivity: 'base' })

    return sort.desc ? -result : result
  })
}
