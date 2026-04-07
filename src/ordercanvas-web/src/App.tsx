import { BrowserRouter, Routes, Route, NavLink } from 'react-router-dom'
import CatalogPage from './pages/CatalogPage'
import OrdersPage from './pages/OrdersPage'
import './App.css'

export default function App() {
  return (
    <BrowserRouter>
      <div className="app">
        <header className="header">
          <div className="header-content">
            <h1 className="logo">🛒 OrderCanvas</h1>
            <p className="subtitle">Aspire-orchestrated distributed application demo</p>
            <nav className="nav">
              <NavLink to="/" end className={({ isActive }) => isActive ? 'nav-link active' : 'nav-link'}>
                Products
              </NavLink>
              <NavLink to="/orders" className={({ isActive }) => isActive ? 'nav-link active' : 'nav-link'}>
                Orders
              </NavLink>
            </nav>
          </div>
        </header>
        <main className="main">
          <Routes>
            <Route path="/" element={<CatalogPage />} />
            <Route path="/orders" element={<OrdersPage />} />
          </Routes>
        </main>
        <footer className="footer">
          <p>
            OrderCanvas - Built with .NET Aspire, React, Python & PostgreSQL.
            Open the <strong>Aspire Dashboard</strong> to see logs, traces, and health for all services.
          </p>
        </footer>
      </div>
    </BrowserRouter>
  )
}
