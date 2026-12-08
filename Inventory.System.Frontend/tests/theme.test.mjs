import assert from 'node:assert/strict'
import { readdirSync, readFileSync } from 'node:fs'
import test from 'node:test'
import { colors, cssVariable } from '../src/theme.ts'

const read = path => readFileSync(new URL(`../${path}`, import.meta.url), 'utf8')
const sources = readdirSync(new URL('../src', import.meta.url), { recursive: true })
  .map(file => `src/${file.replaceAll('\\', '/')}`)
  .filter(file => /\.(css|tsx?)$/.test(file) && file !== 'src/theme.ts')

test('colors are written only in theme.ts', () => {
  for (const file of sources) {
    assert.doesNotMatch(read(file), /#[0-9a-f]{3,8}\b|\b(rgb|hsl)a?\(|:\s*(white|black)\b/i, file)
  }
})

test('every color variable used in the styles exists, and every color is used', () => {
  const used = new Set(sources.flatMap(file => read(file).match(/--color-[a-z-]+/g) ?? []))
  const defined = Object.keys(colors).map(cssVariable)
  assert.deepEqual([...used].filter(name => !defined.includes(name)), [])
  const theme = read('src/theme.ts')
  assert.deepEqual(Object.keys(colors).filter(name => !used.has(cssVariable(name)) && !theme.includes(`colors.${name},`)), [])
})

test('the browser bar and the installed app use the colors of the theme', () => {
  const manifest = JSON.parse(read('public/manifest.webmanifest'))
  assert.equal(manifest.theme_color, colors.primary)
  assert.equal(manifest.background_color, colors.background)
  assert.ok(read('index.html').includes(`<meta name="theme-color" content="${colors.primary}" />`))
})

// WCAG contrast between two #rrggbb colors
function contrast(...pair) {
  const [dark, light] = pair.map(color => {
    const [r, g, b] = color.match(/[0-9a-f]{2}/gi).map(hex => {
      const value = parseInt(hex, 16) / 255
      return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4
    })
    return 0.2126 * r + 0.7152 * g + 0.0722 * b
  }).sort((a, b) => a - b)
  return (light + 0.05) / (dark + 0.05)
}

test('the text of every state can be read on its background', () => {
  for (const [text, background] of [
    ['text', 'warning'], ['text', 'warningHover'], ['warningText', 'warning'], ['warningText', 'surface'],
    ['success', 'successSoft'], ['success', 'tableRowHover'], ['textInverse', 'success'],
    ['error', 'errorSoft'], ['error', 'tableRowHover'], ['textInverse', 'error'],
  ]) {
    assert.ok(contrast(colors[text], colors[background]) >= 4.5, `${text} on ${background}`)
  }
})
