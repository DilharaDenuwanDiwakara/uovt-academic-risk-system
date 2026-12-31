import { number } from '../../shared/format.js'

/** Bars to the right raise the estimated risk, bars to the left lower it. */
export default function ContributionChart({ contributions }) {
  const shown = contributions.filter((c) => Math.abs(c.contribution) >= 0.005)
  const largest = Math.max(...shown.map((c) => Math.abs(c.contribution)))
  return (
    <div>
      <div className="mb-3 flex justify-between text-xs text-muted">
        <span>
          <span className="mr-1 inline-block size-2.5 rounded-sm bg-lowers" />← Lowers risk
        </span>
        <span>
          Raises risk →<span className="ml-1 inline-block size-2.5 rounded-sm bg-raises" />
        </span>
      </div>
      <ul className="space-y-3">
        {shown.map((c) => {
          const raises = c.contribution > 0
          const text = `${raises ? 'Raises' : 'Lowers'} the score by ${Math.abs(c.contribution).toFixed(2)}`
          return (
            <li key={c.feature} title={`${c.label}: ${number(c.value)}. ${text}`} className="text-sm">
              <div className="flex justify-between gap-3">
                <span>
                  {c.label}: <span className="text-muted">{number(c.value)}</span>
                </span>
                <span className="tabular-nums" aria-label={text}>
                  {raises ? '+' : '−'}
                  {Math.abs(c.contribution).toFixed(2)}
                </span>
              </div>
              <div className="relative mt-1 h-2.5" aria-hidden="true">
                <div className="absolute inset-y-0 left-1/2 w-px bg-slate-400" />
                <div
                  className={`absolute inset-y-0 ${raises ? 'left-1/2 rounded-r bg-raises' : 'right-1/2 rounded-l bg-lowers'}`}
                  style={{ width: `${(Math.abs(c.contribution) / largest) * 50}%` }}
                />
              </div>
            </li>
          )
        })}
      </ul>
    </div>
  )
}
