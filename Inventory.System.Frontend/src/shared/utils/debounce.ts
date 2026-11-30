export function debounce<Args extends unknown[]>(
  callback: (...args: Args) => void,
  delay = 300,
) {
  let timer: ReturnType<typeof setTimeout> | undefined

  const run = (...args: Args) => {
    clearTimeout(timer)

    timer = setTimeout(() => {
      callback(...args)
    }, delay)
  }

  return Object.assign(run, { cancel: () => clearTimeout(timer) })
}
