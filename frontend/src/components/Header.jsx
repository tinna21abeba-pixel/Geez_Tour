import { Link, NavLink, useNavigate } from 'react-router-dom';
import { useAuth } from '../features/auth/AuthContext';

const publicNavItems = [
  { to: '/', label: 'Home' },
  { to: '/destinations', label: 'Destinations' },
  { to: '/map', label: 'Map' },
  { to: '/accommodations', label: 'Accommodations' },
  { to: '/restaurants', label: 'Restaurants' },
  { to: '/foods', label: 'Foods' }
];

export default function Header() {
  const { user, isAuthenticated, hasRole, logout } = useAuth();
  const navigate = useNavigate();

  async function handleLogout() {
    await logout();
    navigate('/login');
  }

  return (
    <header className="border-b border-stone-200 bg-white">
      <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-4 px-4 py-4">
        <Link to="/" className="text-xl font-bold tracking-tight text-brand-green">
          Geez Tour
        </Link>

        <nav className="flex flex-wrap items-center gap-5 text-sm font-medium">
          {publicNavItems.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.to === '/'}
              className={({ isActive }) =>
                isActive
                  ? 'text-brand-green underline decoration-brand-gold decoration-2 underline-offset-4'
                  : 'text-stone-600 hover:text-brand-green'
              }
            >
              {item.label}
            </NavLink>
          ))}

          {isAuthenticated && (
            <>
              <NavLink
                to="/favorites"
                className={({ isActive }) =>
                  isActive
                    ? 'text-brand-green underline decoration-brand-gold decoration-2 underline-offset-4'
                    : 'text-stone-600 hover:text-brand-green'
                }
              >
                Favorites
              </NavLink>
              <NavLink
                to="/trips"
                className={({ isActive }) =>
                  isActive
                    ? 'text-brand-green underline decoration-brand-gold decoration-2 underline-offset-4'
                    : 'text-stone-600 hover:text-brand-green'
                }
              >
                Trips
              </NavLink>
              <NavLink
                to="/profile"
                className={({ isActive }) =>
                  isActive
                    ? 'text-brand-green underline decoration-brand-gold decoration-2 underline-offset-4'
                    : 'text-stone-600 hover:text-brand-green'
                }
              >
                Profile
              </NavLink>
            </>
          )}

          {hasRole('ContentManager', 'Admin') && (
            <NavLink
              to="/manage"
              className={({ isActive }) =>
                isActive
                  ? 'text-brand-green underline decoration-brand-gold decoration-2 underline-offset-4'
                  : 'text-stone-600 hover:text-brand-green'
              }
            >
              Manage
            </NavLink>
          )}

          {hasRole('Admin') && (
            <NavLink
              to="/admin"
              className={({ isActive }) =>
                isActive
                  ? 'text-brand-green underline decoration-brand-gold decoration-2 underline-offset-4'
                  : 'text-stone-600 hover:text-brand-green'
              }
            >
              Admin
            </NavLink>
          )}
        </nav>

        <div className="flex items-center gap-3 text-sm">
          {isAuthenticated ? (
            <>
              <span className="rounded-md bg-stone-100 px-2.5 py-1 text-xs font-medium text-stone-700">
                {user.fullName} ({user.roles?.join(', ')})
              </span>
              <button
                type="button"
                onClick={handleLogout}
                className="rounded-lg border border-stone-300 px-3 py-1.5 font-medium text-stone-700 hover:bg-stone-50"
              >
                Logout
              </button>
            </>
          ) : (
            <>
              <Link
                to="/login"
                className="rounded-lg border border-stone-300 px-3 py-1.5 font-medium text-stone-700 hover:bg-stone-50"
              >
                Login
              </Link>
              <Link
                to="/register"
                className="rounded-lg bg-brand-green px-3 py-1.5 font-medium text-white hover:opacity-90"
              >
                Register
              </Link>
            </>
          )}
        </div>
      </div>
    </header>
  );
}
