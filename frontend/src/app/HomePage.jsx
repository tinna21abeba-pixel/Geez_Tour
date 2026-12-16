import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router-dom';
import { apiClient } from '../services/apiClient';
import { destinationsApi } from '../features/destinations/destinationsApi';
import DestinationCard from '../features/destinations/DestinationCard';

export default function HomePage() {
  const { data: health, isLoading: healthLoading, isError: healthIsError, error: healthError, refetch, isFetching } = useQuery({
    queryKey: ['health'],
    queryFn: apiClient.getHealth,
    retry: false
  });

  const { data: featured } = useQuery({
    queryKey: ['destinations', 'featured'],
    queryFn: () => destinationsApi.getDestinations({ sort: 'rating', page: 1, pageSize: 3 })
  });

  const isHealthy = health?.status === 'Healthy';
  const featuredItems = featured?.items || [];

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

      {featuredItems.length > 0 && (
        <section className="mt-10">
          <div className="flex items-center justify-between gap-4">
            <h2 className="text-2xl font-bold text-stone-900">Featured Destinations</h2>
            <Link to="/destinations" className="text-sm font-semibold text-brand-green hover:underline">
              View all destinations
            </Link>
          </div>
          <div className="mt-4 grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {featuredItems.map((destination) => (
              <DestinationCard key={destination.id} destination={destination} />
            ))}
          </div>
        </section>
      )}

      <section className="mt-10 rounded-xl border border-stone-200 bg-white p-6">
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
          {healthLoading && <p className="text-stone-600">Checking backend health...</p>}

          {healthIsError && (
            <p className="font-medium text-red-700">
              Unable to reach backend API: {healthError.message}
            </p>
          )}

          {health && (
            <div className="grid gap-2 sm:grid-cols-3">
              <div>
                <span className="text-stone-500">API Status: </span>
                <span className={isHealthy ? 'font-semibold text-emerald-700' : 'font-semibold text-amber-700'}>
                  {health.status} (HTTP {health.httpStatus})
                </span>
              </div>
              <div>
                <span className="text-stone-500">Database: </span>
                <span className="font-semibold text-stone-900">{health.database}</span>
              </div>
              <div>
                <span className="text-stone-500">Timestamp: </span>
                <span className="font-mono text-xs text-stone-700">{health.timestamp}</span>
              </div>
            </div>
          )}
        </div>
      </section>
    </div>
  );
}
