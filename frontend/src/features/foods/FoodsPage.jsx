import { useQuery } from '@tanstack/react-query';
import { useSearchParams } from 'react-router-dom';
import FoodCard from './FoodCard';
import { foodsApi } from './foodsApi';
import { destinationsApi } from '../destinations/destinationsApi';

export default function FoodsPage() {
  const [searchParams, setSearchParams] = useSearchParams();

  const search = searchParams.get('search') || '';
  const dietaryTag = searchParams.get('dietaryTag') || '';
  const destination = searchParams.get('destination') || '';
  const isVegetarian = searchParams.get('isVegetarian') === 'true';
  const isFastingFriendly = searchParams.get('isFastingFriendly') === 'true';
  const page = Math.max(1, Number(searchParams.get('page') || 1));
  const pageSize = 6;

  const { data: tags = [] } = useQuery({
    queryKey: ['dietary-tags'],
    queryFn: foodsApi.getDietaryTags
  });

  const { data: destinationsPage } = useQuery({
    queryKey: ['destinations', 'food-filter'],
    queryFn: () => destinationsApi.getDestinations({ page: 1, pageSize: 50, sort: 'name' })
  });

  const destinationOptions = destinationsPage?.items || [];

  const { data, isLoading, isError, error } = useQuery({
    queryKey: ['foods', { search, dietaryTag, destination, isVegetarian, isFastingFriendly, page, pageSize }],
    queryFn: () =>
      foodsApi.getFoods({
        search,
        dietaryTag,
        destination,
        isVegetarian: isVegetarian ? 'true' : '',
        isFastingFriendly: isFastingFriendly ? 'true' : '',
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
          <h1 className="text-3xl font-bold text-brand-green">Traditional Foods and Culture</h1>
          <p className="mt-1 text-sm text-stone-600">
            Explore authentic Ethiopian dishes, cultural traditions, ingredients, and where to try them.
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
          placeholder="Search dish or tradition..."
          aria-label="Search foods"
          className="rounded-lg border border-stone-300 px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        />

        <select
          value={dietaryTag}
          onChange={(e) => updateParam('dietaryTag', e.target.value)}
          aria-label="Filter by dietary tag"
          className="rounded-lg border border-stone-300 bg-white px-3 py-2 text-sm focus:border-brand-green focus:outline-none"
        >
          <option value="">All Dietary Tags</option>
          {tags.map((t) => (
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

        <label className="flex items-center gap-2 rounded-lg border border-stone-200 px-3 py-2 text-sm text-stone-700">
          <input
            type="checkbox"
            checked={isVegetarian}
            onChange={(e) => updateParam('isVegetarian', e.target.checked ? 'true' : '')}
          />
          Vegetarian
        </label>

        <label className="flex items-center gap-2 rounded-lg border border-stone-200 px-3 py-2 text-sm text-stone-700">
          <input
            type="checkbox"
            checked={isFastingFriendly}
            onChange={(e) => updateParam('isFastingFriendly', e.target.checked ? 'true' : '')}
          />
          Fasting-friendly
        </label>
      </section>

      {isLoading && (
        <div className="mt-8 rounded-xl border border-stone-200 bg-white p-8 text-center text-sm text-stone-600">
          Loading foods...
        </div>
      )}

      {isError && (
        <div className="mt-8 rounded-xl border border-red-200 bg-red-50 p-6 text-sm text-red-700">
          Failed to load foods: {error.message}
        </div>
      )}

      {!isLoading && !isError && items.length === 0 && (
        <div className="mt-8 rounded-xl border border-stone-200 bg-white p-8 text-center text-sm text-stone-600">
          No foods matched your current filters.
        </div>
      )}

      {!isLoading && !isError && items.length > 0 && (
        <>
          <div className="mt-6 grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
            {items.map((item) => (
              <FoodCard key={item.id} food={item} />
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
