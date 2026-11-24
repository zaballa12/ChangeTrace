import type {
  ReleaseContent,
  ReleaseContentAudience,
  ReleaseContentSection,
} from '@/api/releases'

export const sectionTitles: Record<ReleaseContentSection, string> = {
  Feature: 'Novidades',
  Improvement: 'Melhorias',
  Fix: 'Correções',
  Internal: 'Interno',
}

const audienceTitles: Record<ReleaseContentAudience, string> = {
  Customer: 'Cliente',
  Internal: 'Time',
}

// ; e BOM: o Excel em portugues abre direto, com acentos e colunas certas
const SEPARADOR = ';'

function celula(valor: string) {
  return `"${valor.replace(/"/g, '""')}"`
}

// a planilha leva tudo, dos dois publicos: quem abre filtra pela coluna Publico
export function exportSpreadsheet(conteudo: ReleaseContent) {
  const cabecalho = [
    'Nº',
    'Seção',
    'Público',
    'Módulo',
    'Título',
    'Destaque',
    'Descrição',
    'Detalhes para o time',
    'Commits',
    'Testado',
    'Observação do teste',
  ]

  const itens = [...conteudo.items].sort((a, b) => a.number - b.number)

  const linhas = itens.map((item) =>
    [
      String(item.number),
      sectionTitles[item.section],
      audienceTitles[item.audience],
      item.module ?? '',
      item.title,
      item.isHighlight ? 'Sim' : 'Não',
      item.customerText ?? '',
      item.technicalText,
      item.commits.map((commit) => commit.commitSha.slice(0, 7)).join(', '),
      // em branco: quem testa preenche na planilha
      '',
      '',
    ]
      .map(celula)
      .join(SEPARADOR),
  )

  const csv = '﻿' + [cabecalho.map(celula).join(SEPARADOR), ...linhas].join('\r\n')
  const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }))

  const link = document.createElement('a')
  link.href = url
  link.download = `conteudo-${conteudo.tagName}.csv`
  link.click()

  URL.revokeObjectURL(url)
}

// o PDF sai da impressao do navegador ("Salvar como PDF"); o titulo vira o nome do arquivo
export function exportPdf(conteudo: ReleaseContent, visao: string) {
  const tituloAnterior = document.title
  document.title = `conteudo-${conteudo.tagName}-${visao}`

  window.print()

  document.title = tituloAnterior
}
