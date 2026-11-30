export type InfoLink = { text: string; href: string }

export type InfoSectionContent = {
  id: string
  title: string
  paragraphs: string[]
  links?: InfoLink[]
  details?: { summary: string; paragraphs: string[] }
}

export default function InfoSection({ section }: { section: InfoSectionContent }) {
  const titleId = `${section.id}-title`

  return (
    <section id={section.id} aria-labelledby={titleId} className="mt-6">
      <h2 id={titleId} className="mb-2 text-xl font-semibold">
        {section.title}
      </h2>
      {section.paragraphs.map((text) => (
        <p key={text} className="mb-2">
          {text}
        </p>
      ))}
      {section.details && (
        <details className="mb-2">
          <summary className="cursor-pointer font-semibold">{section.details.summary}</summary>
          {section.details.paragraphs.map((text) => (
            <p key={text} className="mt-2">
              {text}
            </p>
          ))}
        </details>
      )}
      {section.links && (
        <ul className="mb-2 list-disc pl-6">
          {section.links.map((link) => (
            <li key={link.href}>
              <a href={link.href} className="underline">
                {link.text}
              </a>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
