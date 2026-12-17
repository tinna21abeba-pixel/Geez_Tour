import { useState } from 'react';
import { Link } from 'react-router-dom';
import { useFavorites } from './useFavorites';
import { resolveMediaUrl } from '../../services/apiClient';

const TYPE_TABS = [
  { value: '', label: 'All' },
  { value: 'Destination', label: 'Destinations' },
  { value: 'Accommodation', label: 'Accommodations' },
  { value: 'Restaurant', label: 'Restaurants' },
  { value: 'Food', label: 'Foods' }
];

function getItemPath(item) {
  switch (item.targetType) {
    case 'Accommodation':
      return `/accommodations/${item.slug}`;
    case 'Restaurant':
      return `/restaurants/${item.slug}`;
    case 'Food':
      return `/foods/${item.slug}`;
    default:
      return `/destinations/${item.slug}`;
  }
}

export default function FavoritesPage() {
  const [activeTab, setActiveTab] = useState('');
  const [failedImages, setFailedImages] = useState({});
  const { favorites, isLoading, isError, error, toggleFavorite, isPending } = useFavorites();

  const filtered = activeTab
    ? favorites.filter((item) => item.targetType === activeTab)
    : favorites;

  return (
    <div className="mx-auto max-w-6xl px-4 py-10">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-3xl font-bold text-brand-green">My Favorites</h1>
          <p className="mt-1 text-sm text-stone-600">
            Review and manage your saved destinations, accommodations, restaurants, and foods.
          </p>
        </div>
        <Link
          to="/destinations"
          className="rounded-lg bg-brand-green px-4 py-2 text-xs font-semibold text-white hover:opacity-90"
        >
          Explore More Places
        </Link>
      </div>

      <div className="mt-6 flex flex-wrap gap-2 border-b border-stone-200 pb-4">
        {TYPE_TABS.map((tab) => {
          const count = tab.value
            ? favorites.filter((f) => f.targetType === tab.value).length
            : favorites.length;
          const active = activeTab === tab.value;

          return (
            <button
              key={tab.label}
              type="button"
              onClick={() => setActiveTab(tab.value)}
              className={`rounded-lg px-3.5 py-2 text-sm font-medium ${
                active
                  ? 'bg-brand-green text-white'
                  : 'border border-stone-300 bg-white text-stone-700 hover:bg-stone-50'
              }`}
            >
              {tab.label} ({count})
            </button>
          );
        })}
      </div>

      {isLoading && (
        <div className="mt-8 rounded-xl border border-stone-200 bg-white p-8 text-center text-sm text-stone-600">
          Loading saved items...
        </div>
      )}

      {isError && (
        <div className="mt-8 rounded-xl border border-red-200 bg-red-50 p-6 text-sm text-red-700">
          Failed to load favorites: {error.message}
        </div>
      )}

      {!isLoading && !isError && filtered.length === 0 && (
        <div className="mt-8 rounded-xl border border-stone-200 bg-white p-8 text-center">
          <p className="text-sm text-stone-600">
            {activeTab
              ? `You have not saved any ${activeTab.toLowerCase()}s yet.`
              : 'You have not saved any favorites yet.'}
          </p>
          <Link
            to="/destinations"
            className="mt-4 inline-block rounded-lg bg-brand-green px-4 py-2 text-xs font-semibold text-white"
          >
            Browse Destinations
          </Link>
        </div>
      )}

      {!isLoading && !isError && filtered.length > 0 && (
        <div className="mt-6 grid gap-6 sm:grid-cols-2 lg:grid-cols-3">
          {filtered.map((item) => {
            const imgSrc = resolveMediaUrl(item.imageUrl);
            const detailPath = getItemPath(item);

            return (
              <div
                key={item.id}
                className="flex flex-col overflow-hidden rounded-xl border border-stone-200 bg-white"
              >
                <Link to={detailPath} className="block h-44 w-full bg-brand-green">
                  {imgSrc && !failedImages[item.id] ? (
                    <img
                      src={imgSrc}
                      alt={item.imageAlt || item.name}
                      loading="lazy"
                      onError={() => setFailedImages((prev) => ({ ...prev, [item.id]: true }))}
                      className="h-full w-full object-cover"
                    />
                  ) : (
                    <div className="flex h-full w-full flex-col justify-end bg-brand-green p-4 text-white">
                      <span className="text-xs font-semibold uppercase tracking-wider text-brand-gold">
                        {item.targetType}
                      </span>
                      <span className="text-lg font-bold">{item.name}</span>
                    </div>
                  )}
                </Link>

                <div className="flex flex-1 flex-col p-5">
                  <div className="flex items-center justify-between gap-2 text-xs font-semibold uppercase">
                    <span className="text-brand-earth">{item.targetType}</span>
                    <span className="text-stone-500">{item.subtitle}</span>
                  </div>

                  <Link
                    to={detailPath}
                    className="mt-2 text-lg font-bold text-stone-900 hover:text-brand-green hover:underline"
                  >
                    {item.name}
                  </Link>
                  <p className="mt-1.5 line-clamp-2 flex-1 text-sm text-stone-600">{item.summary}</p>

                  <div className="mt-4 flex items-center justify-between border-t border-stone-100 pt-3 text-xs font-semibold">
                    <Link to={detailPath} className="text-brand-green hover:underline">
                      View Details
                    </Link>
                    <button
                      type="button"
                      disabled={isPending}
                      onClick={() => toggleFavorite(item.targetType, item.targetId)}
                      className="text-red-700 hover:underline disabled:opacity-50"
                    >
                      Remove
                    </button>
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      )}
    </div>
  );
}
