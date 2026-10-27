/**
 * Chamada à API. O caminho é relativo (/api/...), então o proxy do Vite
 * repassa para o backend em desenvolvimento.
 */
export async function apiGet<T>(
  path: string,
  params?: Record<string, string | number | undefined>,
  signal?: AbortSignal,
): Promise<T> {
  const query = new URLSearchParams()

  for (const [chave, valor] of Object.entries(params ?? {})) {
    // parâmetro não preenchido simplesmente não vai na URL
    if (valor !== undefined && valor !== '') {
      query.set(chave, String(valor))
    }
  }

  const url = query.size > 0 ? `${path}?${query}` : path
  const response = await fetch(url, { signal })

  if (!response.ok) {
    throw new Error(`Falha ao chamar ${url}: ${response.status}`)
  }

  return (await response.json()) as T
}

/**
 * Texto do erro da API: { error } das validações do controller, title do ProblemDetails
 * ou o corpo cru quando não é JSON.
 */
async function errorMessage(response: Response, fallback: string) {
  const texto = await response.text()

  try {
    const corpo = JSON.parse(texto) as { error?: string; title?: string }
    return corpo.error ?? corpo.title ?? texto
  } catch {
    return texto || fallback
  }
}

/** POST, PUT ou DELETE. Retorna undefined quando a resposta é 204. */
export async function apiSend<T>(
  method: 'POST' | 'PUT' | 'DELETE',
  path: string,
  body?: unknown,
): Promise<T> {
  const response = await fetch(path, {
    method,
    headers: body === undefined ? undefined : { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  })

  if (!response.ok) {
    throw new Error(await errorMessage(response, `${method} ${path} falhou: ${response.status}`))
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

/** Upload de arquivo. O navegador monta o Content-Type com o boundary sozinho. */
export async function apiUpload<T>(path: string, file: File, campo = 'file'): Promise<T> {
  const formData = new FormData()
  formData.append(campo, file)

  const response = await fetch(path, { method: 'POST', body: formData })

  if (!response.ok) {
    throw new Error(await errorMessage(response, `Upload para ${path} falhou: ${response.status}`))
  }

  return (await response.json()) as T
}
