type Props = {
  caption: string
  value: string | null
}

export default function CardRow({ caption, value }: Props) {
  if (!value) return null

  return (
    <div className="flex flex-wrap gap-x-2">
      <dt className="font-semibold">{caption}</dt>
      <dd>{value}</dd>
    </div>
  )
}
