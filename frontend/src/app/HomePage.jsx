import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { apiClient } from '../services/apiClient';

const highlights = [
  {
    title: 'Destinations',
    description: 'Explore historical, cultural, natural, and adventure sites across Ethiopia.',
    to: '/destinations'
  },
  {
    title: 'Interactive Map',
    description: 'Browse attractions, lodging, and restaurants nearby on an OpenStreetMap view.',
    to: '/map'
  },
  {
    title: 'Accommodations',
    description: 'Compare hotels, resorts, and guest houses near each destination.',
    to: '/accommodations'
  },
  {
    title: 'Traditional Foods',
    description: 'Learn about authentic Ethiopian dishes and find restaurants that serve them.',
    to: '/foods'
  }
];

export default function HomePage() {
  const { data, isLoading, isError, error, refetch, isFetching } = useQuery({
    queryKey: ['health'],
    queryFn: apiClient.getHealth,
    retry: false
  });

  const isHealthy = data?.status === 'Healthy';

  return (
    <div className="mx-auto max-w-6xl px-4 py-10">
      <section className="rounded-xl bg-brand-green p-8 text-white sm:p-12">
        <p className="text-sm font-semibold uppercase tracking-wider text-brand-gold">
          Plan Your Journey
        </p>
        <h1 className="mt-2 text-3xl font-bold sm:text-4xl">
          Explore Ethiopia with Geez Tour
        </h1>
        <p className="mt-4 max-w-2xl text-base text-stone-200">
          Discover destinations, local cuisine, trusted stays, and custom itineraries in one place.
        </p>
        <div className="mt-6 flex flex-wrap gap-3">
          <Link
            to="/destinations"
            className="rounded-lg bg-brand-gold px-5 py-2.5 text-sm font-semibold text-stone-950 hover:opacity-90"
          >
            Browse Destinations
          </Link>
          <Link
            to="/map"
            className="rounded-lg border border-white/30 px-5 py-2.5 text-sm font-semibold text-white hover:bg-white/10"
          >
            Open Map
          </Link>
        </div>
      </section>

      <section className="mt-8 rounded-xl border border-stone-200 bg-white p-6">
        <div className="flex flex-wrap items-center justify-between gap-4">
          <div>
            <h2 className="text-lg font-semibold text-stone-900">Backend Health Status</h2>
            <p className="text-sm text-stone-600">
              Live check against the API /health endpoint.
            </p>
          </div>
          <button
            type="button"
            onClick={() => refetch()}
            disabled={isFetching}
            className="rounded-lg bg-brand-green px-4 py-2 text-sm font-medium text-white hover:opacity-90 disabled:opacity-50"
          >
            {isFetching ? 'Checking...' : 'Check /health'}
          </button>
        </div>

        <div className="mt-4 rounded-lg bg-stone-50 p-4 text-sm">
          {isLoading && <p className="text-stone-600">Checking backend health...</p>}

          {isError && (
            <p className="font-medium text-red-700">
              Unable to reach backend API: {error.message}
            </p>
          )}

          {data && (
            <div className="grid gap-2 sm:grid-cols-3">
              <div>
                <span className="text-stone-500">API Status: </span>
                <span className={isHealthy ? 'font-semibold text-emerald-700' : 'font-semibold text-amber-700'}>
                  {data.status} (HTTP {data.httpStatus})
                </span>
              </div>
              <div>
                <span className="text-stone-500">Database: </span>
                <span className="font-semibold text-stone-900">{data.database}</span>
              </div>
              <div>
                <span className="text-stone-500">Timestamp: </span>
                <span className="font-mono text-xs text-stone-700">{data.timestamp}</span>
              </div>
            </div>
          )}
        </div>
      </section>

      <section className="mt-8 grid gap-6 sm:grid-cols-2 lg:grid-cols-4">
        {highlights.map((item) => (
          <Link
            key={item.to}
            to={item.to}
            className="rounded-xl border border-stone-200 bg-white p-6 transition hover:border-brand-gold"
          >
            <h3 className="text-base font-semibold text-brand-green">{item.title}</h3>
            <p className="mt-2 text-sm text-stone-600">{item.description}</p>
          </Link>
        ))}
      </section>
    </div>
  );
}
