import { existsSync, readFileSync } from 'node:fs'
import { resolve } from 'node:path'

// The tests run from the frontend folder (npm test)
const noticesPath = resolve(process.cwd(), 'public/THIRD_PARTY_NOTICES.txt')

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
