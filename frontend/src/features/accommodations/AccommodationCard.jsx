import { useState } from 'react';
import { Link } from 'react-router-dom';
import FavoriteButton from '../favorites/FavoriteButton';
import { resolveMediaUrl } from '../../services/apiClient';

export default function AccommodationCard({ accommodation }) {
  const [imageError, setImageError] = useState(false);
  const cover = accommodation.images?.[0];
  const coverSrc = resolveMediaUrl(cover?.url);
  const facilities = accommodation.facilities || [];

  return (
    <Link
      to={`/accommodations/${accommodation.slug}`}
      className="flex flex-col overflow-hidden rounded-xl border border-stone-200 bg-white transition hover:border-brand-gold"
    >
      <div className="relative h-44 w-full bg-brand-green">
        <div className="absolute right-3 top-3 z-10">
          <FavoriteButton targetType="Accommodation" targetId={accommodation.id} />
        </div>
        {coverSrc && !imageError ? (
          <img
            src={coverSrc}
            alt={cover.altText || accommodation.name}
            loading="lazy"
            onError={() => setImageError(true)}
            className="h-full w-full object-cover"
          />
        ) : (
          <div className="flex h-full w-full flex-col justify-end bg-brand-green p-4 text-white">
            <span className="text-xs font-semibold uppercase tracking-wider text-brand-gold">
              {accommodation.type}
            </span>
            <span className="text-lg font-bold">{accommodation.name}</span>
          </div>
        )}
      </div>

      <div className="flex flex-1 flex-col p-5">
        <div className="flex items-center justify-between gap-2 text-xs font-semibold uppercase tracking-wide">
          <span className="text-brand-earth">{accommodation.type}</span>
          <span className="text-stone-500">{accommodation.destinationName}</span>
        </div>

        <h3 className="mt-2 text-lg font-bold text-stone-900">{accommodation.name}</h3>
        <p className="mt-1.5 line-clamp-2 flex-1 text-sm text-stone-600">{accommodation.description}</p>

        {facilities.length > 0 && (
          <div className="mt-3 flex flex-wrap gap-1.5">
            {facilities.slice(0, 3).map((facility) => (
              <span
                key={facility.id}
                className="rounded-md bg-brand-cream px-2 py-0.5 text-xs text-stone-700"
              >
                {facility.name}
              </span>
            ))}
            {facilities.length > 3 && (
              <span className="rounded-md bg-stone-100 px-2 py-0.5 text-xs text-stone-600">
                +{facilities.length - 3} more
              </span>
            )}
          </div>
        )}

        <div className="mt-4 flex flex-wrap items-center justify-between gap-2 border-t border-stone-100 pt-3 text-xs">
          <span className="font-semibold text-stone-900">
            {accommodation.priceMin} - {accommodation.priceMax} {accommodation.currency} / night
          </span>
          <span className="font-semibold text-brand-green">
            Rating: {Number(accommodation.averageRating).toFixed(1)} ({accommodation.reviewCount})
          </span>
        </div>
      </div>
    </Link>
  );
}
