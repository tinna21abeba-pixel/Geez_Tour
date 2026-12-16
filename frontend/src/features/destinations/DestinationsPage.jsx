import { useQuery } from '@tanstack/react-query';
import { useSearchParams } from 'react-router-dom';
import DestinationCard from './DestinationCard';
import { destinationsApi } from './destinationsApi';

const SEASONS = [
  'October to March',
  'October to February',
  'November to March',
  'November to February',
  'September to January'
];

export default function DestinationsPage() {
  const [searchParams, setSearchParams] = useSearchParams();

  const search = searchParams.get('search') || '';
  const category = searchParams.get('category') || '';
  const region = searchParams.get('region') || '';
  const season = searchParams.get('season') || '';
  const sort = searchParams.get('sort') || 'name';
  const page = Math.max(1, Number(searchParams.get('page') || 1));
  const pageSize = 6;

  const { data: categories = [] } = useQuery({
    queryKey: ['categories'],
    queryFn: destinationsApi.getCategories
  });

  const { data: regions = [] } = useQuery({
    queryKey: ['regions'],
    queryFn: destinationsApi.getRegions
  });

  const { data, isLoading, isError, error } = useQuery({
    queryKey: ['destinations', { search, category, region, season, sort, page, pageSize }],
    queryFn: () =>
      destinationsApi.getDestinations({
        search,
        category,
        region,
        season,
        sort,
        page,
        pageSize
      })
  });

  function updateParam(key, value) {
    const next = new URLSearchParams(searchParams);
    if (value) {
      next.set(key, value);
    } else {
      next.delete(key);
    }
    if (key !== 'page') {
      next.set('page', '1');
    }
    setSearchParams(next);
  }

  function clearFilters() {
    setSearchParams({});
  }

  const totalCount = data?.totalCount || 0;
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
  const items = data?.items || [];

  return (
    <div className="mx-auto max-w-6xl px-4 py-10">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-3xl font-bold text-brand-green">Destinations</h1>
          <p className="mt-1 text-sm text-stone-600">
            Browse historical, cultural, natural, religious, and adventure destinations across Ethiopia.
          </p>
        </div>
        <button
          type="button"
          onClick={clearFilters}
          className="rounded-lg border border-stone-300 px-3 py-2 text-xs font-semibold text-stone-700 hover:bg-stone-100"
        >
          Reset Filters
        </button>
      </div>

      <section className="mt-6 grid gap-3 rounded-xl border border-stone-200 bg-white p-4 sm:grid-cols-2 lg:grid-cols-5">
        <input
          type="search"
          value={search}
          onChange={(e) => updateParam('search', e.target.value)}
          placeholder="Search name, city, keywords..."
          aria-label="Search destinations"
          className="rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        />

        <select
          value={category}
          onChange={(e) => updateParam('category', e.target.value)}
          aria-label="Filter by category"
          className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        >
          <option value="">All Categories</option>
          {categories.map((c) => (
            <option key={c.id} value={c.slug}>
              {c.name}
            </option>
          ))}
        </select>

        <select
          value={region}
          onChange={(e) => updateParam('region', e.target.value)}
          aria-label="Filter by region"
          className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        >
          <option value="">All Regions</option>
          {regions.map((r) => (
            <option key={r.id} value={r.slug}>
              {r.name}
            </option>
          ))}
        </select>

        <select
          value={season}
          onChange={(e) => updateParam('season', e.target.value)}
          aria-label="Filter by season"
          className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        >
          <option value="">All Seasons</option>
          {SEASONS.map((s) => (
            <option key={s} value={s}>
              {s}
            </option>
          ))}
        </select>

        <select
          value={sort}
          onChange={(e) => updateParam('sort', e.target.value)}
          aria-label="Sort destinations"
          className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        >
          <option value="name">Sort: Name (A-Z)</option>
          <option value="rating">Sort: Highest Rated</option>
          <option value="newest">Sort: Newest</option>
        </select>
      </section>

      {isLoading && (
        <div className="mt-8 rounded-xl border border-stone-200 bg-white p-8 text-center text-sm text-stone-600">
          Loading destinations...
        </div>
      )}

      {isError && (
        <div className="mt-8 rounded-xl border border-red-200 bg-red-50 p-6 text-sm text-red-700">
          Failed to load destinations: {error.message}
        </div>
      )}

      {!isLoading && !isError && items.length === 0 && (
        <div className="mt-8 rounded-xl border border-stone-200 bg-white p-8 text-center text-sm text-stone-600">
          No destinations matched your current search or filters.
        </div>
      )}

      {!isLoading && !isError && items.length > 0 && (
        <>
          <div className="mt-6 grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {items.map((destination) => (
              <DestinationCard key={destination.id} destination={destination} />
            ))}
          </div>

          <div className="mt-8 flex flex-wrap items-center justify-between gap-4 border-t border-stone-200 pt-4 text-sm">
            <p className="text-stone-600">
              Showing page <span className="font-semibold text-stone-900">{page}</span> of{' '}
              <span className="font-semibold text-stone-900">{totalPages}</span> ({totalCount} total)
            </p>
            <div className="flex items-center gap-2">
              <button
                type="button"
                disabled={page <= 1}
                onClick={() => updateParam('page', String(page - 1))}
                className="rounded-lg border border-stone-300 px-3 py-1.5 font-medium text-stone-700 hover:bg-stone-100 disabled:opacity-50"
              >
                Previous
              </button>
              <button
                type="button"
                disabled={page >= totalPages}
                onClick={() => updateParam('page', String(page + 1))}
                className="rounded-lg border border-stone-300 px-3 py-1.5 font-medium text-stone-700 hover:bg-stone-100 disabled:opacity-50"
              >
                Next
              </button>
            </div>
          </div>
        </>
      )}
    </div>
  );
}
