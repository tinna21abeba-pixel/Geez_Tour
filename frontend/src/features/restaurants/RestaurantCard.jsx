import { useState } from 'react';
import { Link } from 'react-router-dom';
import FavoriteButton from '../favorites/FavoriteButton';
import { resolveMediaUrl } from '../../services/apiClient';

export default function RestaurantCard({ restaurant }) {
  const [imageError, setImageError] = useState(false);
  const cover = restaurant.images?.[0];
  const coverSrc = resolveMediaUrl(cover?.url);
  const cuisines = restaurant.cuisines || [];

  return (
    <Link
      to={`/restaurants/${restaurant.slug}`}
      className="flex flex-col overflow-hidden rounded-xl border border-stone-200 bg-white transition hover:border-brand-gold"
    >
      <div className="relative h-44 w-full bg-brand-green">
        <div className="absolute right-3 top-3 z-10">
          <FavoriteButton targetType="Restaurant" targetId={restaurant.id} />
        </div>
        {coverSrc && !imageError ? (
          <img
            src={coverSrc}
            alt={cover.altText || restaurant.name}
            loading="lazy"
            onError={() => setImageError(true)}
            className="h-full w-full object-cover"
          />
        ) : (
          <div className="flex h-full w-full flex-col justify-end bg-brand-green p-4 text-white">
            <span className="text-xs font-semibold uppercase tracking-wider text-brand-gold">
              {restaurant.destinationName}
            </span>
            <span className="text-lg font-bold">{restaurant.name}</span>
          </div>
        )}
      </div>

      <div className="flex flex-1 flex-col p-5">
        <div className="flex items-center justify-between gap-2 text-xs font-semibold uppercase tracking-wide">
          <span className="text-brand-earth">{'$'.repeat(restaurant.priceLevel || 2)}</span>
          <span className="text-stone-500">{restaurant.destinationName}</span>
        </div>

        <h3 className="mt-2 text-lg font-bold text-stone-900">{restaurant.name}</h3>
        <p className="mt-1.5 line-clamp-2 flex-1 text-sm text-stone-600">{restaurant.description}</p>

        {cuisines.length > 0 && (
          <div className="mt-3 flex flex-wrap gap-1.5">
            {cuisines.map((cuisine) => (
              <span
                key={cuisine.id}
                className="rounded-md bg-brand-cream px-2 py-0.5 text-xs text-stone-700"
              >
                {cuisine.name}
              </span>
            ))}
          </div>
        )}

        <div className="mt-4 flex flex-wrap items-center justify-between gap-2 border-t border-stone-100 pt-3 text-xs">
          <span className="text-stone-500">{restaurant.address || restaurant.destinationName}</span>
          <span className="font-semibold text-brand-green">
            Rating: {Number(restaurant.averageRating).toFixed(1)} ({restaurant.reviewCount})
          </span>
        </div>
      </div>
    </Link>
  );
}
