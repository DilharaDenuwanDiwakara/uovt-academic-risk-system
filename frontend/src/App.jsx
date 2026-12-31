import { Navigate, Route, Routes } from 'react-router-dom'
import DataPage from './features/data/DataPage.jsx'
import InterventionsPage from './features/interventions/InterventionsPage.jsx'
import PredictionsPage from './features/predictions/PredictionsPage.jsx'
import StudentRiskPage from './features/predictions/StudentRiskPage.jsx'
import Layout from './shared/Layout.jsx'
import LoginPage from './shared/LoginPage.jsx'
import { useAuth } from './shared/auth.js'

export default function App() {
  const { user } = useAuth()
  if (!user) return <LoginPage />
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route path="/predictions" element={<PredictionsPage />} />
        <Route path="/predictions/:id" element={<StudentRiskPage />} />
        <Route path="/interventions" element={<InterventionsPage />} />
        <Route path="/data" element={<DataPage />} />
        <Route path="*" element={<Navigate to="/predictions" replace />} />
      </Route>
    </Routes>
  )
}
