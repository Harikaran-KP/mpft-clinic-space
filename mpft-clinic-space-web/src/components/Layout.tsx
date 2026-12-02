import { useState } from 'react'
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../context/AuthContext'

// One page width for every page, so the header and tabs never move between pages.
// NHS pages are 960px by default but may be wider when the content needs it: the audit
// table has six columns and does not fit in 960px.
const width = 'max-w-[75rem]'

// Tabs have no underline by default; they are underlined on hover and keyboard focus.
// NavLink marks the current tab with aria-current="page". It is shown with a white bar under it
// (not bold text, which is wider and would push the other tabs sideways when the page changes).
const tabClass = ({ isActive }: { isActive: boolean }) =>
    `border-b-4 pb-2 no-underline hover:underline focus-visible:underline ${isActive ? 'border-white' : 'border-transparent'}`

function Layout() {
    const { user, signOut } = useAuth()
    const navigate = useNavigate()

    const [signingOut, setSigningOut] = useState(false)

    async function handleSignOut() {
        setSigningOut(true)
        await signOut()
        setSigningOut(false)
        navigate('/login')
    }

    return (
        <div className="min-h-screen">
            <a href="#maincontent" className="sr-only focus:not-sr-only focus:absolute focus:bg-nhs-yellow focus:p-2 focus:text-black">
                Skip to main content
            </a>
            <header className="bg-nhs-blue text-white">
                <div className={`mx-auto flex ${width} items-center justify-between px-4 py-3`}>
                    <Link to="/requests" className="text-3xl font-bold no-underline">
                        MPFT Clinic Space
                    </Link>
                    {user && (
                        <div className="flex items-center gap-6">
                            <span>{user.fullName}{user.role === 'Admin' && ' (Administrator)'}</span>
                            <button type="button" onClick={handleSignOut} disabled={signingOut} className="cursor-pointer underline disabled:cursor-wait disabled:text-nhs-yellow">
                                {signingOut ? 'Signing out…' : 'Sign out'}
                            </button>
                        </div>
                    )}
                </div>
                {user && (
                    <div className={`mx-auto ${width} px-4`}>
                        <nav aria-label="Main" className="flex flex-wrap gap-x-8 gap-y-2 border-t border-white/30 pt-3">
                            <NavLink to="/requests" end className={tabClass}>
                                {user.role === 'Admin' ? 'All requests' : 'My requests'}
                            </NavLink>
                            {user.role === 'Requester' && (
                                <NavLink to="/requests/new" className={tabClass}>New request</NavLink>
                            )}
                            {user.role === 'Admin' && (
                                <NavLink to="/audit" className={tabClass}>Audit trail</NavLink>
                            )}
                        </nav>
                    </div>
                )}
            </header>
            <main id="maincontent" className={`mx-auto ${width} px-4 py-8`}>
                <Outlet />
            </main>
        </div>
    )
}

export default Layout
