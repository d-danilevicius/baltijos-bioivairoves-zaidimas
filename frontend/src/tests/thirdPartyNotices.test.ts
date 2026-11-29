import { existsSync, readFileSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

const noticesPath = fileURLToPath(new URL('../../public/THIRD_PARTY_NOTICES.txt', import.meta.url))

describe('THIRD_PARTY_NOTICES.txt', () => {
  it('exists in the public folder so that the build copies it to the site root', () => {
    expect(existsSync(noticesPath)).toBe(true)
  })

  it.each(['Leaflet', 'React'])('names the library %s', (library) => {
    expect(readFileSync(noticesPath, 'utf8')).toContain(library)
  })

  it('holds the name of a licence', () => {
    expect(readFileSync(noticesPath, 'utf8')).toMatch(/MIT|BSD|Apache/)
  })
})
