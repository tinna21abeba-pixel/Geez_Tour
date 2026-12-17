import { useQuery } from '@tanstack/react-query';
import { useSearchParams } from 'react-router-dom';
import AccommodationCard from './AccommodationCard';
import { accommodationsApi } from './accommodationsApi';
import { destinationsApi } from '../destinations/destinationsApi';

const ACCOMMODATION_TYPES = [
  { value: 'Luxury', label: 'Luxury Hotel' },
  { value: 'Standard', label: 'Standard Hotel' },
  { value: 'GuestHouse', label: 'Guest House' },
  { value: 'Resort', label: 'Resort' },
  { value: 'Traditional', label: 'Traditional' },
  { value: 'Budget', label: 'Budget' }
];

const RATING_OPTIONS = [
  { value: '', label: 'Any Rating' },
  { value: '3.5', label: '3.5+ Stars' },
  { value: '4.0', label: '4.0+ Stars' },
  { value: '4.5', label: '4.5+ Stars' }
];

export default function AccommodationsPage() {
  const [searchParams, setSearchParams] = useSearchParams();

  const search = searchParams.get('search') || '';
  const type = searchParams.get('type') || '';
  const destination = searchParams.get('destination') || '';
  const minPrice = searchParams.get('minPrice') || '';
  const maxPrice = searchParams.get('maxPrice') || '';
  const minRating = searchParams.get('minRating') || '';
  const facilitiesParam = searchParams.get('facilities') || '';
  const selectedFacilities = facilitiesParam ? facilitiesParam.split(',').filter(Boolean) : [];
  const sort = searchParams.get('sort') || 'name';
  const page = Math.max(1, Number(searchParams.get('page') || 1));
  const pageSize = 6;

  const { data: facilitiesList = [] } = useQuery({
    queryKey: ['facilities'],
    queryFn: accommodationsApi.getFacilities
  });

  const { data: destinationsPage } = useQuery({
    queryKey: ['destinations', 'filter-options'],
    queryFn: () => destinationsApi.getDestinations({ page: 1, pageSize: 50, sort: 'name' })
  });

  const destinationOptions = destinationsPage?.items || [];

  const { data, isLoading, isError, error } = useQuery({
    queryKey: [
      'accommodations',
      { search, type, destination, minPrice, maxPrice, minRating, facilitiesParam, sort, page, pageSize }
    ],
    queryFn: () =>
      accommodationsApi.getAccommodations({
        search,
        type,
        destination,
        minPrice,
        maxPrice,
        minRating,
        facilities: facilitiesParam,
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

  function toggleFacility(slug) {
    const nextFacilities = selectedFacilities.includes(slug)
      ? selectedFacilities.filter((item) => item !== slug)
      : [...selectedFacilities, slug];
    updateParam('facilities', nextFacilities.join(','));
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
          <h1 className="text-3xl font-bold text-brand-green">Accommodations</h1>
          <p className="mt-1 text-sm text-stone-600">
            Find hotels, guest houses, resorts, and traditional stays near Ethiopia's top destinations.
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

      <section className="mt-6 space-y-4 rounded-xl border border-stone-200 bg-white p-4">
        <div className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <input
            type="search"
            value={search}
            onChange={(e) => updateParam('search', e.target.value)}
            placeholder="Search hotel, city, area..."
            aria-label="Search accommodations"
            className="rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
          />

          <select
            value={type}
            onChange={(e) => updateParam('type', e.target.value)}
            aria-label="Filter by accommodation type"
            className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
          >
            <option value="">All Types</option>
            {ACCOMMODATION_TYPES.map((option) => (
              <option key={option.value} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>

          <select
            value={destination}
            onChange={(e) => updateParam('destination', e.target.value)}
            aria-label="Filter by destination"
            className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
          >
            <option value="">All Destinations</option>
            {destinationOptions.map((d) => (
              <option key={d.id} value={d.slug}>
                {d.name}
              </option>
            ))}
          </select>

          <select
            value={minRating}
            onChange={(e) => updateParam('minRating', e.target.value)}
            aria-label="Filter by minimum rating"
            className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
          >
            {RATING_OPTIONS.map((option) => (
              <option key={option.label} value={option.value}>
                {option.label}
              </option>
            ))}
          </select>

          <input
            type="number"
            min="0"
            value={minPrice}
            onChange={(e) => updateParam('minPrice', e.target.value)}
            placeholder="Min price (USD)"
            aria-label="Minimum price"
            className="rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
          />

          <input
            type="number"
            min="0"
            value={maxPrice}
            onChange={(e) => updateParam('maxPrice', e.target.value)}
            placeholder="Max price (USD)"
            aria-label="Maximum price"
            className="rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
          />

          <select
            value={sort}
            onChange={(e) => updateParam('sort', e.target.value)}
            aria-label="Sort accommodations"
            className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none sm:col-span-2"
          >
            <option value="name">Sort: Name (A-Z)</option>
            <option value="price_asc">Sort: Price (Low to High)</option>
            <option value="price_desc">Sort: Price (High to Low)</option>
            <option value="rating">Sort: Highest Rated</option>
            <option value="newest">Sort: Newest</option>
          </select>
        </div>

        {facilitiesList.length > 0 && (
          <div className="border-t border-stone-100 pt-3">
            <p className="text-xs font-semibold uppercase tracking-wide text-stone-500">Facilities</p>
            <div className="mt-2 flex flex-wrap gap-2">
              {facilitiesList.map((facility) => {
                const active = selectedFacilities.includes(facility.slug);
                return (
                  <button
                    key={facility.id}
                    type="button"
                    onClick={() => toggleFacility(facility.slug)}
                    className={`rounded-full px-3 py-1 text-xs font-medium transition ${
                      active
                        ? 'bg-brand-green text-white'
                        : 'border border-stone-300 bg-white text-stone-700 hover:bg-stone-50'
                    }`}
                  >
                    {facility.name}
                  </button>
                );
              })}
            </div>
          </div>
        )}
      </section>

      {isLoading && (
        <div className="mt-8 rounded-xl border border-stone-200 bg-white p-8 text-center text-sm text-stone-600">
          Loading accommodations...
        </div>
      )}

      {isError && (
        <div className="mt-8 rounded-xl border border-red-200 bg-red-50 p-6 text-sm text-red-700">
          Failed to load accommodations: {error.message}
        </div>
      )}

      {!isLoading && !isError && items.length === 0 && (
        <div className="mt-8 rounded-xl border border-stone-200 bg-white p-8 text-center text-sm text-stone-600">
          No accommodations matched your current filters.
        </div>
      )}

      {!isLoading && !isError && items.length > 0 && (
        <>
          <div className="mt-6 grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {items.map((item) => (
              <AccommodationCard key={item.id} accommodation={item} />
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
