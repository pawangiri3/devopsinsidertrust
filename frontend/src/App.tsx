import { useState } from 'react'
import './App.css'

type User = {
  id: string
  fullName: string
  email: string
  phone: string
  group: string
  bloodGroup?: string
  address?: string
  role: string
}

const API = import.meta.env.VITE_API_BASE_URL || 'http://localhost:5000'

export default function App() {
  const [mode, setMode] = useState<'register' | 'login'>('register')
  const [message, setMessage] = useState('')
  const [token, setToken] = useState(localStorage.getItem('dit_token') || '')
  const [user, setUser] = useState<User | null>(null)
  const [form, setForm] = useState({
    fullName: '', email: '', phone: '', password: '', group: 'DevOps', bloodGroup: '', address: ''
  })

  const update = (key: string, value: string) => setForm(prev => ({ ...prev, [key]: value }))

  async function submit(e: React.FormEvent) {
    e.preventDefault()
    setMessage('')
    const path = mode === 'register' ? '/api/v1/users/register' : '/api/v1/users/login'
    const body = mode === 'register'
      ? form
      : { email: form.email, password: form.password }

    const res = await fetch(`${API}${path}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    })
    const data = await res.json()

    if (!res.ok) {
      setMessage(data.message || 'Request failed')
      return
    }

    if (mode === 'login') {
      localStorage.setItem('dit_token', data.accessToken)
      setToken(data.accessToken)
      setUser(data.user)
      setMessage('Login successful.')
    } else {
      setMessage('Registration successful. Now switch to Login.')
      setMode('login')
    }
  }

  async function loadProfile() {
    const res = await fetch(`${API}/api/v1/users/me`, {
      headers: { Authorization: `Bearer ${token}` }
    })
    const data = await res.json()
    if (!res.ok) { setMessage(data.message || 'Unable to load profile'); return }
    setUser(data)
  }

  function logout() {
    localStorage.removeItem('dit_token')
    setToken('')
    setUser(null)
  }

  return (
    <main className="page">
      <section className="hero">
        <div>
          <span className="eyebrow">DEVOPSINSIDER TRUST</span>
          <h1>Together We Help.<br />Together We Decide.</h1>
          <p>Community fundraising, transparent fund usage and blood donation — built as a secure microservice platform.</p>
        </div>
      </section>

      <section className="card">
        {!token ? (
          <>
            <div className="tabs">
              <button className={mode === 'register' ? 'active' : ''} onClick={() => setMode('register')}>Register</button>
              <button className={mode === 'login' ? 'active' : ''} onClick={() => setMode('login')}>Login</button>
            </div>
            <form onSubmit={submit}>
              {mode === 'register' && <input placeholder="Full name" value={form.fullName} onChange={e => update('fullName', e.target.value)} required />}
              <input type="email" placeholder="Email" value={form.email} onChange={e => update('email', e.target.value)} required />
              {mode === 'register' && <input placeholder="Phone" value={form.phone} onChange={e => update('phone', e.target.value)} required />}
              <input type="password" placeholder="Password (min 8 chars)" value={form.password} onChange={e => update('password', e.target.value)} required />
              {mode === 'register' && <input placeholder="Professional group" value={form.group} onChange={e => update('group', e.target.value)} required />}
              {mode === 'register' && <input placeholder="Blood group (optional)" value={form.bloodGroup} onChange={e => update('bloodGroup', e.target.value)} />}
              {mode === 'register' && <textarea placeholder="Address (optional)" value={form.address} onChange={e => update('address', e.target.value)} />}
              <button className="primary" type="submit">{mode === 'register' ? 'Create account' : 'Login'}</button>
            </form>
            {message && <div className="message">{message}</div>}
          </>
        ) : (
          <div>
            <h2>Welcome back</h2>
            <button className="primary" onClick={loadProfile}>Load my profile</button>
            <button className="secondary" onClick={logout}>Logout</button>
            {user && <pre className="profile">{JSON.stringify(user, null, 2)}</pre>}
            {message && <div className="message">{message}</div>}
          </div>
        )}
      </section>
    </main>
  )
}
