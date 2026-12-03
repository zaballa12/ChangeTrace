const formatDay = (isoDay: string) => isoDay.split('-').reverse().join('/')

// chip do periodo filtrado; vazio quando nao ha data
export function describePeriod(from: string, to: string) {
  if (from && to) return `${formatDay(from)} a ${formatDay(to)}`
  if (from) return `desde ${formatDay(from)}`
  if (to) return `até ${formatDay(to)}`
  return ''
}
