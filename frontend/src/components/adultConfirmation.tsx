type Props = {
  checked: boolean
  onChange: (checked: boolean) => void
  error?: string | undefined
}

export default function AdultConfirmation({ checked, onChange, error }: Props) {
  return (
    <div className="mb-4">
      <label className="block">
        <input
          type="checkbox"
          checked={checked}
          aria-invalid={!!error}
          aria-describedby={error ? 'adultConfirmed-error' : undefined}
          onChange={(e) => onChange(e.target.checked)}
        />{' '}
        Patvirtinu, kad esu pilnametis
      </label>
      <p className="text-sm">
        Prieš registruodamiesi perskaitykite:{' '}
        <a href="/about#testing-conditions" className="underline">
          Testavimo sąlygos
        </a>
        .
      </p>
      {error && (
        <div id="adultConfirmed-error" role="alert" className="mt-1 text-error">
          {error}
        </div>
      )}
    </div>
  )
}
