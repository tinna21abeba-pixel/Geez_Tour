import { Link, NavLink } from 'react-router-dom';

const navItems = [
  { to: '/', label: 'Home' },
  { to: '/destinations', label: 'Destinations' },
  { to: '/map', label: 'Map' },
  { to: '/accommodations', label: 'Accommodations' },
  { to: '/foods', label: 'Foods' }
];

export default function Header() {
  return (
    <header className="border-b border-stone-200 bg-white">
      <div className="mx-auto flex max-w-6xl flex-wrap items-center justify-between gap-4 px-4 py-4">
        <Link to="/" className="text-xl font-bold tracking-tight text-brand-green">
          Geez Tour
        </Link>

        <nav className="flex flex-wrap items-center gap-6 text-sm font-medium">
          {navItems.map((item) => (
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
        </nav>
      </div>
    </header>
  );
}
