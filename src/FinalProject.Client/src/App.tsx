import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { CluesByCaseScreen } from './screens/CluesByCaseScreen'
import { CreateInvestigationScreen } from './screens/CreateInvestigationScreen'
import { EvidenceByCaseScreen } from './screens/EvidenceByCaseScreen'
import { InvestigationDetailScreen } from './screens/InvestigationDetailScreen'
import { MyInvestigationsScreen } from './screens/MyInvestigationsScreen'

function App() {
  return (
    <BrowserRouter>
      <main className="app">
        <header>
          <h1>FinalProject</h1>
        </header>
        <Routes>
          <Route path="/" element={<MyInvestigationsScreen />} />
          <Route path="/investigations/new" element={<CreateInvestigationScreen />} />
          <Route path="/evidence" element={<EvidenceByCaseScreen />} />
          <Route path="/clues" element={<CluesByCaseScreen />} />
          <Route path="/investigations/:investigationId" element={<InvestigationDetailScreen />} />
        </Routes>
      </main>
    </BrowserRouter>
  )
}

export default App
