import { useQuery } from '@tanstack/react-query';
import { useSearchParams } from 'react-router-dom';
import RestaurantCard from './RestaurantCard';
import { restaurantsApi } from './restaurantsApi';
import { foodsApi } from '../foods/foodsApi';
import { destinationsApi } from '../destinations/destinationsApi';

const PRICE_LEVELS = [
  { value: '1', label: '$ (Budget)' },
  { value: '2', label: '$$ (Moderate)' },
  { value: '3', label: '$$$ (Upscale)' },
  { value: '4', label: '$$$$ (Fine Dining)' }
];

export default function RestaurantsPage() {
  const [searchParams, setSearchParams] = useSearchParams();

  const search = searchParams.get('search') || '';
  const cuisine = searchParams.get('cuisine') || '';
  const priceLevel = searchParams.get('priceLevel') || '';
  const minRating = searchParams.get('minRating') || '';
  const dietaryTag = searchParams.get('dietaryTag') || '';
  const destination = searchParams.get('destination') || '';
  const sort = searchParams.get('sort') || 'name';
  const page = Math.max(1, Number(searchParams.get('page') || 1));
  const pageSize = 6;

  const { data: cuisines = [] } = useQuery({
    queryKey: ['cuisines'],
    queryFn: restaurantsApi.getCuisines
  });

  const { data: dietaryTags = [] } = useQuery({
    queryKey: ['dietary-tags'],
    queryFn: foodsApi.getDietaryTags
  });

  const { data: destinationsPage } = useQuery({
    queryKey: ['destinations', 'restaurant-filter'],
    queryFn: () => destinationsApi.getDestinations({ page: 1, pageSize: 50, sort: 'name' })
  });

  const destinationOptions = destinationsPage?.items || [];

  const { data, isLoading, isError, error } = useQuery({
    queryKey: [
      'restaurants',
      { search, cuisine, priceLevel, minRating, dietaryTag, destination, sort, page, pageSize }
    ],
    queryFn: () =>
      restaurantsApi.getRestaurants({
        search,
        cuisine,
        priceLevel,
        minRating,
        dietaryTag,
        destination,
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
          <h1 className="text-3xl font-bold text-brand-green">Restaurants</h1>
          <p className="mt-1 text-sm text-stone-600">
            Discover Ethiopian restaurants, cultural dining rooms, and where to enjoy traditional dishes.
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

      <section className="mt-6 grid gap-3 rounded-xl border border-stone-200 bg-white p-4 sm:grid-cols-2 lg:grid-cols-4">
        <input
          type="search"
          value={search}
          onChange={(e) => updateParam('search', e.target.value)}
          placeholder="Search restaurant, city..."
          aria-label="Search restaurants"
          className="rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        />

        <select
          value={cuisine}
          onChange={(e) => updateParam('cuisine', e.target.value)}
          aria-label="Filter by cuisine"
          className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        >
          <option value="">All Cuisines</option>
          {cuisines.map((c) => (
            <option key={c.id} value={c.slug}>
              {c.name}
            </option>
          ))}
        </select>

        <select
          value={priceLevel}
          onChange={(e) => updateParam('priceLevel', e.target.value)}
          aria-label="Filter by price level"
          className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        >
          <option value="">Any Price Level</option>
          {PRICE_LEVELS.map((p) => (
            <option key={p.value} value={p.value}>
              {p.label}
            </option>
          ))}
        </select>

        <select
          value={minRating}
          onChange={(e) => updateParam('minRating', e.target.value)}
          aria-label="Filter by rating"
          className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        >
          <option value="">Any Rating</option>
          <option value="3.5">3.5+ Stars</option>
          <option value="4.0">4.0+ Stars</option>
          <option value="4.5">4.5+ Stars</option>
        </select>

        <select
          value={dietaryTag}
          onChange={(e) => updateParam('dietaryTag', e.target.value)}
          aria-label="Filter by dietary tag"
          className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        >
          <option value="">All Dietary Options</option>
          {dietaryTags.map((t) => (
            <option key={t.id} value={t.slug}>
              {t.name}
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
          value={sort}
          onChange={(e) => updateParam('sort', e.target.value)}
          aria-label="Sort restaurants"
          className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none sm:col-span-2"
        >
          <option value="name">Sort: Name (A-Z)</option>
          <option value="rating">Sort: Highest Rated</option>
          <option value="price_asc">Sort: Price (Low to High)</option>
          <option value="price_desc">Sort: Price (High to Low)</option>
        </select>
      </section>

      {isLoading && (
        <div className="mt-8 rounded-xl border border-stone-200 bg-white p-8 text-center text-sm text-stone-600">
          Loading restaurants...
        </div>
      )}

      {isError && (
        <div className="mt-8 rounded-xl border border-red-200 bg-red-50 p-6 text-sm text-red-700">
          Failed to load restaurants: {error.message}
        </div>
      )}

      {!isLoading && !isError && items.length === 0 && (
        <div className="mt-8 rounded-xl border border-stone-200 bg-white p-8 text-center text-sm text-stone-600">
          No restaurants matched your current filters.
        </div>
      )}

      {!isLoading && !isError && items.length > 0 && (
        <>
          <div className="mt-6 grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {items.map((item) => (
              <RestaurantCard key={item.id} restaurant={item} />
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
