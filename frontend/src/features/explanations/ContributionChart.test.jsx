import { render, screen } from '@testing-library/react'
import ContributionChart from './ContributionChart.jsx'

test('says in words whether each item raises or lowers the risk', () => {
  render(
    <ContributionChart
      contributions={[
        { feature: 'previous_cgpa', label: 'Previous GPA', value: 1.5, contribution: 1.4 },
        { feature: 'pass_rate', label: 'Pass rate', value: null, contribution: -0.7 },
        { feature: 'target_semester', label: 'Semester', value: 3, contribution: 0 },
      ]}
    />,
  )
  expect(screen.getByLabelText('Raises the score by 1.40')).toBeTruthy()
  expect(screen.getByLabelText('Lowers the score by 0.70')).toBeTruthy()
  expect(screen.getByText('not available')).toBeTruthy()
  expect(screen.queryByText(/Semester/)).toBeNull()
})
