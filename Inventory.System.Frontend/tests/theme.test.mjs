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
