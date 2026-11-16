import type { ChangeType, CommitStatus, Criticality } from '@/api/types'

// textos da classificacao: usados pelos badges, pela legenda e pelos filtros

export const commitStatusLabels: Record<CommitStatus, string> = {
  Pending: 'Na fila',
  Processing: 'Analisando',
  Analyzed: 'Analisado',
  Skipped: 'Ignorado',
  Failed: 'Falhou',
  NotAnalyzed: 'Não analisado',
}

export const criticalityLabels: Record<Criticality, string> = {
  Low: 'Baixa',
  Medium: 'Média',
  High: 'Alta',
  Critical: 'Crítica',
}

export const criticalityDescriptions: Record<Criticality, string> = {
  Low: 'Sem efeito perceptível para o usuário, ou com risco mínimo de causar problema.',
  Medium: 'Muda o comportamento em um ponto localizado do sistema, com risco controlado.',
  High: 'Afeta um fluxo importante ou muitos usuários; vale atenção no deploy.',
  Critical: 'Pode causar perda de dados, parada do sistema ou erro em um fluxo principal.',
}

export const changeTypeDescriptions: Record<ChangeType, string> = {
  Feature: 'Funcionalidade que não existia.',
  Improvement: 'Melhoria em algo que já existia, mudando o comportamento visível.',
  Fix: 'Correção de defeito.',
  Refactor: 'Reorganização do código sem mudar o comportamento.',
  Performance: 'Mesma funcionalidade, mais rápida ou mais leve.',
  Security: 'Correção ou reforço de segurança.',
  Chore: 'Build, dependências, CI, formatação, testes ou documentação.',
}
